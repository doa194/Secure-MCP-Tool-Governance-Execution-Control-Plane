"""Vault lifecycle: initialization, manual-style Shamir unseal, and least-privilege configuration.

Why this file exists: Vault holds every protected downstream credential, so its bootstrap must be
repeatable and must not leave a standing root token behind. The flow is:

  init      -> 3 key shares / threshold 2. Shares and the initial root token are written ONLY to
               deploy/.operator/vault-init.json (operator custody on the host, never mounted into any
               container). In a real deployment each share would go to a different custodian.
  unseal    -> submits key shares to the unseal endpoint inside the vault container (stdin, never argv).
  configure -> first run: uses the initial root token once and then REVOKES it (plus any other root
               token). Later runs: a platform operator signs in through Keycloak and receives the narrow,
               15-minute vault-operator policy. No long-lived root credential remains anywhere.

Tokens are passed to `docker compose exec` through the environment (-e VAULT_TOKEN without a value), so
they never appear in process argument lists.
"""
from __future__ import annotations

import base64
import contextlib
import json
import os

from . import paths, provisioning
from .shell import CommandError, compose, info

INIT_FILE = paths.OPERATOR / "vault-init.json"
KEYCLOAK_JWKS = "https://keycloak:8443/realms/secure-mcp/protocol/openid-connect/certs"

BROKER_POLICY = """
# Execution Broker: read only the static credentials and dynamic roles it is configured to deliver, and
# revoke only leases issued by its own inventory roles. Nothing else (no sys, no auth, no other secrets).
path "mcp-secrets/data/operations/invoke"   { capabilities = ["read"] }
path "mcp-secrets/data/operations/metadata" { capabilities = ["read"] }
path "mcp-secrets/data/inventory/metadata"  { capabilities = ["read"] }
path "database/creds/inventory-read"        { capabilities = ["read"] }
path "database/creds/inventory-write"       { capabilities = ["read"] }
path "sys/leases/revoke/database/creds/inventory-*" { capabilities = ["update"] }
"""

OPERATOR_POLICY = """
# Human platform operator: maintain Vault configuration, take snapshots and run break-glass root
# generation. It can WRITE protected credentials (rotation) but cannot READ them back.
path "sys/audit"                     { capabilities = ["read", "sudo"] }
path "sys/audit/*"                   { capabilities = ["create", "update", "read", "sudo"] }
path "sys/mounts"                    { capabilities = ["read"] }
path "sys/mounts/*"                  { capabilities = ["create", "update", "read"] }
path "sys/auth"                      { capabilities = ["read"] }
path "sys/auth/*"                    { capabilities = ["create", "update", "read", "sudo"] }
path "sys/policies/acl/*"            { capabilities = ["create", "update", "read"] }
path "mcp-secrets/data/*"            { capabilities = ["create", "update"] }
path "mcp-secrets/metadata/*"        { capabilities = ["read", "list"] }
path "database/config/*"             { capabilities = ["create", "update", "read"] }
path "database/roles/*"              { capabilities = ["create", "update", "read"] }
path "database/rotate-root/*"        { capabilities = ["update"] }
path "auth/jwt/config"               { capabilities = ["create", "update", "read"] }
path "auth/jwt/role/*"               { capabilities = ["create", "update", "read"] }
path "sys/storage/raft/snapshot"     { capabilities = ["read", "update", "sudo"] }
path "sys/storage/raft/snapshot-force" { capabilities = ["update", "sudo"] }
path "sys/generate-root/*"           { capabilities = ["create", "update", "read", "delete", "sudo"] }
path "sys/generate-root/attempt"     { capabilities = ["create", "update", "read", "delete", "sudo"] }
path "auth/token/accessors"          { capabilities = ["list", "sudo"] }
path "auth/token/lookup-accessor"    { capabilities = ["update"] }
path "auth/token/revoke-accessor"    { capabilities = ["update"] }
"""


def _vault(args: list[str], *, token: str | None = None, input_text: str | None = None, check: bool = True):
    env_flags = []
    if token is not None:
        os.environ["VAULT_TOKEN"] = token
        env_flags = ["-e", "VAULT_TOKEN"]
    try:
        return compose("exec", "-T", *env_flags, "vault", "vault", *args, input_text=input_text, check=check, timeout=120)
    finally:
        os.environ.pop("VAULT_TOKEN", None)


def status() -> dict:
    result = _vault(["status", "-format=json"], check=False)
    try:
        return json.loads(result.stdout)
    except json.JSONDecodeError as exc:
        raise CommandError(f"vault status unavailable: {(result.stderr or '').strip()[:200]}") from exc


def init() -> None:
    state = status()
    if state.get("initialized"):
        info("vault already initialized")
        return
    if INIT_FILE.exists():
        raise CommandError("vault reports uninitialized but deploy/.operator/vault-init.json exists; refusing to overwrite custody material")
    result = _vault(["operator", "init", "-key-shares=3", "-key-threshold=2", "-format=json"])
    payload = json.loads(result.stdout)
    custody = {"unseal_keys_b64": payload["unseal_keys_b64"], "root_token": payload["root_token"], "root_revoked": False}
    provisioning._write_private(INIT_FILE, json.dumps(custody, indent=2))
    info("vault initialized; key shares in deploy/.operator/vault-init.json (operator custody)")


def _custody() -> dict:
    if not INIT_FILE.exists():
        raise CommandError("vault custody file missing; run `manage.py vault-init` first")
    return json.loads(INIT_FILE.read_text(encoding="utf-8"))


def unseal() -> None:
    state = status()
    if not state.get("sealed", True):
        info("vault already unsealed")
        return
    keys = _custody()["unseal_keys_b64"]
    for key in keys[: state.get("t", 2)]:
        # "-" makes the CLI read the share from stdin.
        # The share goes to the unseal endpoint as a JSON body on stdin, never as a command argument.
        _vault(["write", "-format=json", "sys/unseal", "-"], input_text=json.dumps({"key": key}))
    if status().get("sealed", True):
        raise CommandError("vault still sealed after submitting the threshold of key shares")
    info("vault unsealed")


@contextlib.contextmanager
def admin_session():
    """Yields a short-lived administrative Vault token.

    First configuration: the initial root token from `operator init` is used once and then revoked.
    Afterwards: a human platform operator signs in through Keycloak (Vault JWT auth role
    "platform-operator") and receives the narrow vault-operator policy for 15 minutes. Vault 2.x requires
    authentication for root-token generation, so no unauthenticated root path is kept open.
    """
    custody = _custody()
    initial_root = custody.get("root_token") if not custody.get("root_revoked") else None
    token = initial_root or operator_login()
    try:
        if initial_root:
            _revoke_other_root_tokens(token)
        yield token
    finally:
        revoked = _vault(["token", "revoke", "-self"], token=token, check=False).returncode == 0
        # Custody is only updated when Vault confirmed the revocation (e.g. not while sealed).
        if initial_root and revoked:
            custody["root_revoked"] = True
            custody["root_token"] = None
            provisioning._write_private(INIT_FILE, json.dumps(custody, indent=2))
        info("administrative token revoked" if revoked else "WARNING: administrative token revocation not confirmed")


def operator_login(user: str = "erin") -> str:
    """Exchanges a platform operator's Keycloak token (audience vault) for a vault-operator token."""
    from . import identity
    jwt = identity.login(user, client_id="governance-cli", scope="openid aud-vault")["access_token"]
    result = _vault(["write", "-format=json", "auth/jwt/login", "-"], input_text=json.dumps({"role": "platform-operator", "jwt": jwt}))
    return json.loads(result.stdout)["auth"]["client_token"]


def _revoke_other_root_tokens(token: str) -> None:
    """Revokes every root-policy token except the one in use, so no forgotten root credential survives."""
    listed = _vault(["list", "-format=json", "auth/token/accessors"], token=token, check=False)
    if listed.returncode != 0:
        return
    own = json.loads(_vault(["token", "lookup", "-format=json"], token=token).stdout)["data"]["accessor"]
    for accessor in json.loads(listed.stdout or "[]"):
        if accessor == own:
            continue
        details = _vault(["token", "lookup", "-format=json", "-accessor", accessor], token=token, check=False)
        if details.returncode == 0 and "root" in (json.loads(details.stdout)["data"].get("policies") or []):
            _vault(["token", "revoke", "-accessor", accessor], token=token)
            info("revoked a stray root token")


def generate_root(keys: list[str], token: str | None) -> str:
    """Break-glass root generation from key shares. On Vault 2.x this needs an authenticated caller with
    sudo on sys/generate-root (the vault-operator policy) unless unauthenticated access was explicitly
    re-enabled by the operator for a recovery."""
    _vault(["operator", "generate-root", "-cancel"], token=token, check=False)
    started = json.loads(_vault(["operator", "generate-root", "-init", "-format=json"], token=token).stdout)
    otp, nonce = started["otp"], started["nonce"]
    encoded = None
    for key in keys[:2]:
        progress = json.loads(_vault(["write", "-format=json", "sys/generate-root/update", "-"], token=token,
                                     input_text=json.dumps({"key": key, "nonce": nonce})).stdout)
        data = progress.get("data", progress)
        encoded = data.get("encoded_token") or data.get("encoded_root_token") or encoded
    if not encoded:
        raise CommandError("root token generation did not complete")
    # Decode locally (base64-decoded token XOR the one-time password) instead of passing the
    # encoded token on a command line.
    raw = base64.b64decode(encoded + "=" * (-len(encoded) % 4))
    return bytes(a ^ b for a, b in zip(raw, otp.encode())).decode()


def configure() -> None:
    """Idempotent least-privilege configuration of audit, secrets engines, JWT auth and policies."""
    with admin_session() as token:
        def v(args, input_text=None, check=True):
            return _vault(args, token=token, input_text=input_text, check=check)

        audits = json.loads(v(["audit", "list", "-format=json"], check=False).stdout or "{}")
        if "file/" not in audits:
            # Native Vault audit device: every request/response is recorded with HMAC-ed secret values.
            v(["audit", "enable", "file", "file_path=/vault/logs/audit.log", "hmac_accessor=true"])
        mounts = json.loads(v(["secrets", "list", "-format=json"]).stdout)
        if "mcp-secrets/" not in mounts:
            v(["secrets", "enable", "-path=mcp-secrets", "-version=2", "kv"])
        for path, secret_name in (("operations/invoke", "operations_invoke_key"), ("operations/metadata", "operations_metadata_key"),
                                  ("inventory/metadata", "inventory_metadata_key")):
            # Values travel via stdin JSON, not argv.
            v(["kv", "put", "-mount=mcp-secrets", path, "-"], input_text=json.dumps({"api_key": provisioning.secret(secret_name)}))
        if "database/" not in mounts:
            v(["secrets", "enable", "database"])
            db_config = {
                "plugin_name": "postgresql-database-plugin",
                "connection_url": "postgresql://{{username}}:{{password}}@inventory-db:5432/inventory?sslmode=verify-full&sslrootcert=/vault/tls/ca.crt",
                "username": "vault_admin",
                "password": provisioning.secret("inventory_vault_admin_password"),
                "allowed_roles": "inventory-read,inventory-write",
                "verify_connection": True,
                "password_authentication": "scram-sha-256",
            }
            v(["write", "database/config/inventory", "-"], input_text=json.dumps(db_config))
            # After rotation only Vault knows the administrative database password.
            v(["write", "-force", "database/rotate-root/inventory"])
        for role, group, ttl, max_ttl in (("inventory-read", "inventory_reader", "5m", "10m"), ("inventory-write", "inventory_writer", "5m", "10m")):
            definition = {
                "db_name": "inventory",
                "creation_statements": [f'CREATE ROLE "{{{{name}}}}" WITH LOGIN PASSWORD \'{{{{password}}}}\' VALID UNTIL \'{{{{expiration}}}}\' IN ROLE {group};'],
                "revocation_statements": ['DROP ROLE IF EXISTS "{{name}}";'],
                "default_ttl": ttl,
                "max_ttl": max_ttl,
            }
            v(["write", f"database/roles/{role}", "-"], input_text=json.dumps(definition))
        v(["policy", "write", "broker-downstream", "-"], input_text=BROKER_POLICY)
        v(["policy", "write", "vault-operator", "-"], input_text=OPERATOR_POLICY)
        auths = json.loads(v(["auth", "list", "-format=json"]).stdout)
        if "jwt/" not in auths:
            v(["auth", "enable", "jwt"])
        ca_pem = (paths.CERTS / "ca" / "ca.crt").read_text(encoding="utf-8")
        v(["write", "auth/jwt/config", "-"], input_text=json.dumps({
            "jwks_url": KEYCLOAK_JWKS, "jwks_ca_pem": ca_pem, "bound_issuer": paths.ISSUER}))
        # Only the Broker's workload token (azp execution-broker, audience vault) can log in, and the
        # resulting Vault token carries only the broker-downstream policy for a few minutes.
        v(["write", "auth/jwt/role/execution-broker", "-"], input_text=json.dumps({
            "role_type": "jwt", "bound_audiences": ["vault"], "user_claim": "sub", "bound_claims_type": "string",
            "bound_claims": {"azp": "execution-broker", "principal_type": "workload"},
            "token_policies": ["broker-downstream"], "token_no_default_policy": True, "token_ttl": "5m", "token_max_ttl": "10m",
            "token_type": "service", "clock_skew_leeway": 30, "expiration_leeway": 30, "not_before_leeway": 30}))
        # Human platform operators (realm role platform-operator, signed in through governance-cli with
        # the vault audience) get the vault-operator policy for 15 minutes. No other human role can log in.
        v(["write", "auth/jwt/role/platform-operator", "-"], input_text=json.dumps({
            "role_type": "jwt", "bound_audiences": ["vault"], "user_claim": "sub", "bound_claims_type": "string",
            "bound_claims": {"azp": "governance-cli", "principal_type": "human", "/realm_access/roles": ["platform-operator"]},
            "token_policies": ["vault-operator"], "token_ttl": "15m", "token_max_ttl": "30m", "token_type": "service",
            "clock_skew_leeway": 30, "expiration_leeway": 30, "not_before_leeway": 30}))
    info("vault configured (audit device, kv mcp-secrets, database engine with rotated root, jwt role, broker policy)")


def audit_device_enabled() -> bool:
    """Checks the audit log file exists and is being written (no token needed)."""
    result = compose("exec", "-T", "vault", "sh", "-c", "test -s /vault/logs/audit.log && wc -c < /vault/logs/audit.log", check=False)
    return result.returncode == 0
