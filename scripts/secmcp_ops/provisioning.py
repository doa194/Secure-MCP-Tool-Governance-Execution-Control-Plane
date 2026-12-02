"""Generation of local secrets, the local CA and service certificates, the rendered Keycloak realm,
the OPA token-hash environment, the recovery interlock and the operator checkpoint signing key.

Idempotent: existing secrets and signing keys are never overwritten (re-running cannot silently rotate
or duplicate credentials). TLS certificates are reissued only by an explicit rotation, or automatically
when existing ones lack the key-identifier extensions that strict X.509 verification requires. Every generated file lives under deploy/secrets, deploy/certs, deploy/.operator
or deploy/.runtime, all excluded from version control.
"""
from __future__ import annotations

import datetime as dt
import hashlib
import ipaddress
import json
import os
import secrets
from pathlib import Path

from cryptography import x509
from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import ec, ed25519
from cryptography.x509.oid import ExtendedKeyUsageOID, NameOID

from . import paths
from .shell import info

SECRET_NAMES = [
    "postgres_superuser_password", "governance_db_password", "governance_migrator_password", "broker_db_password",
    "broker_migrator_password", "keycloak_db_password", "evidence_reader_password", "inventory_superuser_password",
    "inventory_vault_admin_password", "keycloak_admin_password", "gateway_client_secret", "governance_client_secret",
    "broker_client_secret", "agent_client_secret", "grafana_client_secret", "grafana_admin_password",
    "opa_governance_token", "opa_broker_token", "opa_metrics_token", "operations_invoke_key", "operations_metadata_key",
    "inventory_metadata_key",
]

TEST_USERS = ["alice", "bob", "carol", "dave", "erin", "mallory"]

SERVICE_CERTS = {
    "keycloak": ["keycloak", "keycloak.localhost", "localhost", "127.0.0.1"],
    "gateway": ["gateway", "localhost", "127.0.0.1", "mcp-gateway.localhost"],
    "governance": ["governance", "localhost", "127.0.0.1"],
    "broker": ["broker"],
    "operations-mcp": ["operations-mcp"],
    "inventory-mcp": ["inventory-mcp"],
    "vault": ["vault", "localhost", "127.0.0.1"],
    "postgres": ["postgres"],
    "inventory-db": ["inventory-db"],
    "opa": ["opa"],
    "grafana": ["grafana", "localhost", "127.0.0.1"],
}


def _write_private(path: Path, content: str | bytes) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.with_suffix(path.suffix + ".tmp")
    mode = "wb" if isinstance(content, bytes) else "w"
    with open(tmp, mode, **({} if isinstance(content, bytes) else {"newline": "\n", "encoding": "utf-8"})) as handle:
        handle.write(content)
    os.replace(tmp, path)
    try:
        os.chmod(path, 0o600)
    except OSError:
        pass


def secret(name: str) -> str:
    return (paths.SECRETS / name).read_text(encoding="utf-8").strip()


def test_password(user: str) -> str:
    return json.loads((paths.SECRETS / "test-users.json").read_text(encoding="utf-8"))[user]


def init_secrets() -> None:
    paths.SECRETS.mkdir(parents=True, exist_ok=True)
    created = 0
    for name in SECRET_NAMES:
        target = paths.SECRETS / name
        if not target.exists():
            _write_private(target, secrets.token_urlsafe(32))
            created += 1
    users_file = paths.SECRETS / "test-users.json"
    if not users_file.exists():
        # Synthetic test identities for the local demonstration realm only.
        _write_private(users_file, json.dumps({u: secrets.token_urlsafe(18) for u in TEST_USERS}, indent=2))
        created += 1
    info(f"secrets: {created} created, {len(SECRET_NAMES) + 1 - created} kept")


def _new_key():
    return ec.generate_private_key(ec.SECP256R1())


def _pem_key(key) -> bytes:
    return key.private_bytes(serialization.Encoding.PEM, serialization.PrivateFormat.PKCS8, serialization.NoEncryption())


def _has_key_identifiers(cert_path: Path) -> bool:
    cert = x509.load_pem_x509_certificate(cert_path.read_bytes())
    try:
        cert.extensions.get_extension_for_class(x509.SubjectKeyIdentifier)
        return True
    except x509.ExtensionNotFound:
        return False


def init_certificates(rotate: bool = False) -> None:
    """Creates the local CA and per-service certificates. With rotate=True (or when existing certificates
    lack the key-identifier extensions that strict X.509 verifiers require) everything is reissued; the
    services must then be restarted to load the new files."""
    ca_dir = paths.CERTS / "ca"
    ca_key_path = paths.OPERATOR / "ca.key"
    ca_cert_path = ca_dir / "ca.crt"
    now = dt.datetime.now(dt.timezone.utc)
    if ca_cert_path.exists() and not _has_key_identifiers(ca_cert_path):
        info("existing certificates lack key identifiers; reissuing CA and service certificates")
        rotate = True
    if ca_cert_path.exists() and ca_key_path.exists() and not rotate:
        ca_key = serialization.load_pem_private_key(ca_key_path.read_bytes(), None)
        ca_cert = x509.load_pem_x509_certificate(ca_cert_path.read_bytes())
    else:
        ca_key = _new_key()
        name = x509.Name([x509.NameAttribute(NameOID.COMMON_NAME, "Secure MCP Governance Local CA")])
        ca_cert = (x509.CertificateBuilder().subject_name(name).issuer_name(name).public_key(ca_key.public_key())
                   .serial_number(x509.random_serial_number()).not_valid_before(now - dt.timedelta(minutes=5))
                   .not_valid_after(now + dt.timedelta(days=825))
                   .add_extension(x509.BasicConstraints(ca=True, path_length=0), critical=True)
                   .add_extension(x509.SubjectKeyIdentifier.from_public_key(ca_key.public_key()), critical=False)
                   .add_extension(x509.KeyUsage(digital_signature=True, key_cert_sign=True, crl_sign=True, content_commitment=False,
                                                key_encipherment=False, data_encipherment=False, key_agreement=False,
                                                encipher_only=False, decipher_only=False), critical=True)
                   .sign(ca_key, hashes.SHA256()))
        _write_private(ca_key_path, _pem_key(ca_key))
        ca_dir.mkdir(parents=True, exist_ok=True)
        ca_cert_path.write_bytes(ca_cert.public_bytes(serialization.Encoding.PEM))
        info("local CA created (private key kept in deploy/.operator)")
    ca_pem = ca_cert.public_bytes(serialization.Encoding.PEM)
    for service, names in SERVICE_CERTS.items():
        target = paths.CERTS / service
        if (target / "tls.crt").exists() and not rotate:
            continue
        key = _new_key()
        alt = [x509.IPAddress(ipaddress.ip_address(n)) if n.replace(".", "").isdigit() else x509.DNSName(n) for n in names]
        cert = (x509.CertificateBuilder().subject_name(x509.Name([x509.NameAttribute(NameOID.COMMON_NAME, names[0])]))
                .issuer_name(ca_cert.subject).public_key(key.public_key()).serial_number(x509.random_serial_number())
                .not_valid_before(now - dt.timedelta(minutes=5)).not_valid_after(now + dt.timedelta(days=397))
                .add_extension(x509.SubjectAlternativeName(alt), critical=False)
                .add_extension(x509.BasicConstraints(ca=False, path_length=None), critical=True)
                .add_extension(x509.ExtendedKeyUsage([ExtendedKeyUsageOID.SERVER_AUTH, ExtendedKeyUsageOID.CLIENT_AUTH]), critical=False)
                .add_extension(x509.KeyUsage(digital_signature=True, key_encipherment=False, content_commitment=False, data_encipherment=False,
                                             key_agreement=True, key_cert_sign=False, crl_sign=False, encipher_only=False,
                                             decipher_only=False), critical=True)
                .add_extension(x509.SubjectKeyIdentifier.from_public_key(key.public_key()), critical=False)
                .add_extension(x509.AuthorityKeyIdentifier.from_issuer_public_key(ca_cert.public_key()), critical=False)
                .sign(ca_key, hashes.SHA256()))
        target.mkdir(parents=True, exist_ok=True)
        (target / "tls.crt").write_bytes(cert.public_bytes(serialization.Encoding.PEM))
        _write_private(target / "tls.key", _pem_key(key))
        (target / "ca.crt").write_bytes(ca_pem)
    info("service certificates ready")


def render_realm() -> None:
    template = (paths.DEPLOY / "config" / "keycloak" / "realm.template.json").read_text(encoding="utf-8")
    values = {
        "GOVERNANCE_CLIENT_SECRET": secret("governance_client_secret"),
        "BROKER_CLIENT_SECRET": secret("broker_client_secret"),
        "GATEWAY_CLIENT_SECRET": secret("gateway_client_secret"),
        "AGENT_CLIENT_SECRET": secret("agent_client_secret"),
        "GRAFANA_CLIENT_SECRET": secret("grafana_client_secret"),
    }
    users = json.loads((paths.SECRETS / "test-users.json").read_text(encoding="utf-8"))
    for user, password in users.items():
        values[f"PASSWORD_{user.upper()}"] = password
    for key, value in values.items():
        template = template.replace("{{" + key + "}}", value)
    json.loads(template)  # validate before writing
    _write_private(paths.RUNTIME / "keycloak" / "secure-mcp-realm.json", template)
    info("keycloak realm rendered (deploy/.runtime/keycloak, not committed)")


def render_opa_env() -> None:
    def h(name: str) -> str:
        return hashlib.sha256(secret(name).encode()).hexdigest()
    content = (f"OPA_GOVERNANCE_TOKEN_SHA256={h('opa_governance_token')}\n"
               f"OPA_BROKER_TOKEN_SHA256={h('opa_broker_token')}\n"
               f"OPA_METRICS_TOKEN_SHA256={h('opa_metrics_token')}\n")
    _write_private(paths.RUNTIME / "opa.env", content)


def init_interlock() -> None:
    if paths.INTERLOCK.exists():
        return
    write_interlock("normal", f"epoch-{dt.datetime.now(dt.timezone.utc):%Y%m%dT%H%M%SZ}", "initial provisioning")


def write_interlock(mode: str, epoch: str, reason: str) -> None:
    payload = {"mode": mode, "epoch": epoch, "reason": reason, "updatedAt": dt.datetime.now(dt.timezone.utc).isoformat()}
    # Atomic replace so services never read a half-written file; the directory is mounted read-only.
    _write_private(paths.INTERLOCK, json.dumps(payload, indent=2))


def read_interlock() -> dict:
    return json.loads(paths.INTERLOCK.read_text(encoding="utf-8"))


def init_checkpoint_key() -> None:
    key_path = paths.OPERATOR / "checkpoint-signing.key"
    if key_path.exists():
        return
    key = ed25519.Ed25519PrivateKey.generate()
    _write_private(key_path, key.private_bytes(serialization.Encoding.PEM, serialization.PrivateFormat.PKCS8, serialization.NoEncryption()))
    pub = key.public_key().public_bytes(serialization.Encoding.PEM, serialization.PublicFormat.SubjectPublicKeyInfo)
    (paths.OPERATOR / "checkpoint-signing.pub").write_bytes(pub)
    info("audit checkpoint signing key created (operator custody, outside database volumes)")


def init_all(rotate_certificates: bool = False) -> None:
    for d in (paths.OPERATOR, paths.RUNTIME / "opa" / "active", paths.RUNTIME / "keycloak", paths.POLICY_DIST, paths.OPERATOR / "checkpoints"):
        d.mkdir(parents=True, exist_ok=True)
    init_secrets()
    init_certificates(rotate=rotate_certificates)
    render_realm()
    render_opa_env()
    init_interlock()
    init_checkpoint_key()
