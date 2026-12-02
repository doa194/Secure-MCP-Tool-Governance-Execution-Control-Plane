"""Coordinated backups, replay-safe restore and isolated restore drills (ADR-10.04).

Why this file exists: restoring older state must never give it executable meaning again. The workflow:

backup   1. close the security gate (no new admission or dispatch commitment) and let in-flight work settle
         2. capture custom-format dumps (platform DB incl. Governance+Broker, Keycloak DB, synthetic inventory
            target), a Vault Raft snapshot and the active policy bundle
         3. encrypt every artifact (AES-256-GCM, key kept in deploy/.operator, never next to the backups),
            write a manifest with plaintext/ciphertext SHA-256 values and sign it with the operator key
         4. reopen through the normal verified policy activation
restore  1. verify signature, checksums and decryption
         2. switch the EXTERNAL recovery interlock to "recovery" with a NEW epoch (rolls back with nothing)
         3. stop the Gateway, Governance and Broker, restore the platform database
         4. neutralize executable meaning: available authorities -> invalidated, pending approvals ->
            invalidated, approved approvals lose usability, every unfinished invocation/execution becomes
            "uncertain"/"outcome_unknown" (quarantined for reconciliation, never re-dispatched)
         5. append an attributable recovery event to the Governance audit chain
         6. restart services STILL in recovery mode; `recovery-complete` is a separate operator decision
drill    restores the platform dump into a disposable, network-less PostgreSQL container and runs the same
         recovery statements and the independent audit verification there; live state is untouched.
"""
from __future__ import annotations

import datetime as dt
import hashlib
import json
import os
import secrets
import subprocess
import time
import uuid

from cryptography.hazmat.primitives import serialization
from cryptography.hazmat.primitives.ciphers.aead import AESGCM

from . import checkpoints, paths, policy, provisioning, vault
from .shell import CommandError, compose, info, run

KEY_FILE = paths.OPERATOR / "backup.key"
POSTGRES_IMAGE = "postgres:19.0@sha256:4ea94de574c17f0372722806c949757050fbb1cd7648410fe45d6bba275cc00e"
COMPOSE = ["docker", "compose", "--project-directory", str(paths.DEPLOY), "-p", paths.PROJECT]

# Executed in ONE transaction after the platform database has been restored (live or drill).
RECOVERY_SQL = """
BEGIN;
UPDATE governance.execution_authorities SET state = 'invalidated', version = version + 1 WHERE state = 'available';
UPDATE approval.requests SET state = 'invalidated', updated_at = now(), version = version + 1 WHERE state = 'pending';
UPDATE approval.requests SET usable_until = LEAST(usable_until, now()), updated_at = now(), version = version + 1
 WHERE state = 'approved' AND (usable_until IS NULL OR usable_until > now());
UPDATE governance.invocations
   SET state = 'uncertain', outcome = 'uncertain', updated_at = now(), version = version + 1,
       status_message = 'Restored from an older backup: this operation may or may not have taken effect later. It is never replayed; reconcile it.'
 WHERE state NOT IN ('completed', 'failed', 'cancelled', 'uncertain', 'denied', 'rejected', 'expired');
UPDATE execution.executions
   SET lifecycle = 'outcome_unknown', effect = 'unknown', reason_code = 'RESTORED_UNRESOLVED', worker_id = NULL,
       lease_expires_at = NULL, updated_at = now(), version = version + 1
 WHERE lifecycle IN ('preparing', 'admitted', 'dispatching');
COMMIT;
"""


# ------------------------------------------------------------------------------------------ helpers
def _key() -> bytes:
    if not KEY_FILE.exists():
        provisioning._write_private(KEY_FILE, os.urandom(32).hex())
        info("backup encryption key created in deploy/.operator (keep a separate copy; backups are useless without it)")
    return bytes.fromhex(KEY_FILE.read_text(encoding="utf-8").strip())


def _capture(args: list[str], target, *, timeout: int = 900) -> None:
    """Runs a command and streams its binary stdout to a file (dumps and snapshots are binary)."""
    with open(target, "wb") as out:
        result = subprocess.run(args, stdout=out, stdin=subprocess.DEVNULL, stderr=subprocess.PIPE, cwd=paths.DEPLOY, timeout=timeout)
    if result.returncode != 0:
        raise CommandError(f"{' '.join(args[-6:])} failed: {result.stderr.decode(errors='replace')[-400:]}")


def _feed(args: list[str], source, timeout: int = 900) -> str:
    with open(source, "rb") as inp:
        result = subprocess.run(args, stdin=inp, capture_output=True, cwd=paths.DEPLOY, timeout=timeout)
    if result.returncode != 0:
        raise CommandError(f"{' '.join(args[-6:])} failed: {result.stderr.decode(errors='replace')[-600:]}")
    return result.stdout.decode(errors="replace")


def _sha256(path) -> str:
    return "sha256:" + hashlib.sha256(path.read_bytes()).hexdigest()


def _encrypt(plain_path, name: str) -> dict:
    data = plain_path.read_bytes()
    nonce = os.urandom(12)
    sealed = nonce + AESGCM(_key()).encrypt(nonce, data, name.encode())
    enc_path = plain_path.with_name(plain_path.name + ".enc")
    enc_path.write_bytes(sealed)
    entry = {"name": name, "file": enc_path.name, "bytes": len(data), "plaintextSha256": "sha256:" + hashlib.sha256(data).hexdigest(),
             "ciphertextSha256": _sha256(enc_path)}
    plain_path.unlink()  # only the encrypted form is kept
    return entry


def _decrypt(directory, entry: dict, target) -> None:
    enc = directory / entry["file"]
    if _sha256(enc) != entry["ciphertextSha256"]:
        raise CommandError(f"{entry['name']}: ciphertext checksum mismatch")
    sealed = enc.read_bytes()
    data = AESGCM(_key()).decrypt(sealed[:12], sealed[12:], entry["name"].encode())
    if "sha256:" + hashlib.sha256(data).hexdigest() != entry["plaintextSha256"]:
        raise CommandError(f"{entry['name']}: plaintext checksum mismatch")
    target.write_bytes(data)


def _sign(manifest: dict) -> str:
    key = serialization.load_pem_private_key((paths.OPERATOR / "checkpoint-signing.key").read_bytes(), None)
    return key.sign(checkpoints.canonical(manifest)).hex()


def _verify_signature(manifest: dict, signature: str) -> None:
    public = serialization.load_pem_public_key((paths.OPERATOR / "checkpoint-signing.pub").read_bytes())
    try:
        public.verify(bytes.fromhex(signature), checkpoints.canonical(manifest))
    except Exception as exc:  # noqa: BLE001 - any failure means the manifest is not trustworthy
        raise CommandError("backup manifest signature is invalid") from exc


def _psql_super(sql: str, db: str = "mcp_governance") -> str:
    return compose("exec", "-T", "-u", "postgres", "postgres", "psql", "-X", "-v", "ON_ERROR_STOP=1", "-At", "-d", db, "-c", sql, timeout=300).stdout


def _unfinished_counts(query) -> dict:
    return {
        "availableAuthorities": int(query("SELECT count(*) FROM governance.execution_authorities WHERE state = 'available'")),
        "pendingApprovals": int(query("SELECT count(*) FROM approval.requests WHERE state = 'pending'")),
        "unfinishedExecutions": int(query("SELECT count(*) FROM execution.executions WHERE lifecycle IN ('preparing','admitted','dispatching')")),
        "uncertainExecutions": int(query("SELECT count(*) FROM execution.executions WHERE lifecycle = 'outcome_unknown'")),
    }


# ------------------------------------------------------------------------------------------- backup
def backup(reason: str = "on-demand backup") -> str:
    from .governance import ManagementApi
    erin = ManagementApi("erin")
    stamp = dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%SZ")
    target = paths.BACKUPS / stamp
    target.mkdir(parents=True, exist_ok=False)
    gate_before = erin.get("/api/v1/admin/gate")
    erin.post("/api/v1/admin/policy/close-gate", {"reason": f"backup {stamp}"}, expect=(204,))
    info("security gate closed for the backup boundary; waiting for in-flight work to settle")
    time.sleep(5)
    artifacts = []
    try:
        query = lambda sql: _psql_super(sql).strip()  # noqa: E731 - tiny local adapter
        unresolved = _unfinished_counts(query)
        _capture(COMPOSE + ["exec", "-T", "-u", "postgres", "postgres", "pg_dump", "--format=custom", "--dbname=mcp_governance"], target / "platform.dump")
        artifacts.append(_encrypt(target / "platform.dump", "platform.dump"))
        _capture(COMPOSE + ["exec", "-T", "-u", "postgres", "postgres", "pg_dump", "--format=custom", "--dbname=keycloak"], target / "keycloak.dump")
        artifacts.append(_encrypt(target / "keycloak.dump", "keycloak.dump"))
        _capture(COMPOSE + ["exec", "-T", "-u", "postgres", "inventory-db", "pg_dump", "--format=custom", "--dbname=inventory"], target / "inventory-target.dump")
        artifacts.append(_encrypt(target / "inventory-target.dump", "inventory-target.dump"))
        token = vault.operator_login()
        try:
            snapshot = f"/tmp/raft-{secrets.token_hex(4)}.snap"
            vault._vault(["operator", "raft", "snapshot", "save", snapshot], token=token)
            _capture(COMPOSE + ["exec", "-T", "vault", "cat", snapshot], target / "vault-raft.snap")
            compose("exec", "-T", "vault", "rm", "-f", snapshot, check=False)
        finally:
            vault._vault(["token", "revoke", "-self"], token=token, check=False)
        artifacts.append(_encrypt(target / "vault-raft.snap", "vault-raft.snap"))
        bundle_copy = target / "policy-bundle.tar.gz"
        bundle_copy.write_bytes(policy.ACTIVE_BUNDLE.read_bytes())
        artifacts.append(_encrypt(bundle_copy, "policy-bundle.tar.gz"))
        migrations = {
            "governance": query("SELECT string_agg(\"MigrationId\", ',' ORDER BY \"MigrationId\") FROM governance.__ef_migrations_history"),
            "broker": query("SELECT string_agg(\"MigrationId\", ',' ORDER BY \"MigrationId\") FROM execution.__ef_migrations_history"),
        }
        manifest = {
            "version": 1, "createdAt": dt.datetime.now(dt.timezone.utc).isoformat(), "reason": reason, "artifacts": artifacts,
            "migrations": migrations, "policyGateBefore": gate_before, "interlock": provisioning.read_interlock(),
            "unresolvedAtCapture": unresolved,
            "notAtomic": "Platform, Keycloak, Vault and target captures are separate snapshots taken inside one maintenance boundary.",
        }
        (target / "manifest.json").write_text(json.dumps({"manifest": manifest, "signature": _sign(manifest), "algorithm": "Ed25519"}, indent=2), encoding="utf-8")
    except Exception:
        # A failed backup leaves no partial artifact set behind (only files this run created).
        for f in target.iterdir():
            f.unlink()
        target.rmdir()
        raise
    finally:
        # Resume through the normal verified activation (the gate reopens only if OPA reports the release).
        if gate_before.get("requiredPolicyRevision"):
            erin.post("/api/v1/admin/policy/activate", {"revision": gate_before["requiredPolicyRevision"]}, expect=(200,))
            info("policy re-verified; security gate reopened")
    info(f"backup written to {target}")
    return str(target)


def _load_manifest(directory) -> dict:
    document = json.loads((directory / "manifest.json").read_text(encoding="utf-8"))
    _verify_signature(document["manifest"], document["signature"])
    return document["manifest"]


# ------------------------------------------------------------------------------------------- restore
def restore(directory, confirm: str) -> dict:
    if confirm != paths.PROJECT:
        raise CommandError(f"refusing: restoring replaces live platform state; pass --confirm {paths.PROJECT}")
    manifest = _load_manifest(directory)
    entry = next(a for a in manifest["artifacts"] if a["name"] == "platform.dump")
    work = paths.BACKUPS / ".restore-work"
    work.mkdir(parents=True, exist_ok=True)
    plain = work / "platform.dump"
    _decrypt(directory, entry, plain)
    recovery_id = f"recovery-{dt.datetime.now(dt.timezone.utc):%Y%m%dT%H%M%SZ}-{uuid.uuid4().hex[:8]}"
    provisioning.write_interlock("recovery", recovery_id, f"restore of {directory.name}")
    info(f"recovery interlock set ({recovery_id}); protected progression is blocked")
    try:
        compose("stop", "gateway", "governance", "broker", timeout=300)
        _feed(COMPOSE + ["exec", "-T", "-u", "postgres", "postgres", "pg_restore", "--clean", "--if-exists", "--exit-on-error", "--dbname=mcp_governance"], plain)
    finally:
        plain.unlink(missing_ok=True)
    before = _unfinished_counts(lambda sql: _psql_super(sql).strip())
    _psql_super(RECOVERY_SQL)
    superseded = _supersede_checkpoints(recovery_id)
    _append_recovery_event(recovery_id, directory.name, before)
    checkpoints.create()  # anchor the restored chain (plus the recovery event) with a fresh signed checkpoint
    compose("start", "broker", "governance", "gateway", timeout=300)
    info("services restarted in RECOVERY MODE; run `manage.py recovery-complete` after reconciliation")
    return {"recoveryId": recovery_id, "neutralized": before, "supersededCheckpoints": superseded}


def _supersede_checkpoints(recovery_id: str) -> list[str]:
    """Signed checkpoints that no longer match the restored chain document the rollback. They are MOVED
    (never deleted) to checkpoints/superseded/<recovery id>, so later verification checks only the
    current lineage while the evidence of the restore is kept."""
    chains = {s: checkpoints.verify_chain(s) for s in checkpoints.STREAMS}
    moved = []
    target = checkpoints.CHECKPOINT_DIR / "superseded" / recovery_id
    for f in sorted(checkpoints.CHECKPOINT_DIR.glob("*.json")):
        statement = json.loads(f.read_text(encoding="utf-8"))["statement"]
        if chains[statement["stream"]]["_hashes"].get(statement["sequence"]) != statement["headHash"]:
            target.mkdir(parents=True, exist_ok=True)
            os.replace(f, target / f.name)
            moved.append(f.name)
    return moved


def _append_recovery_event(recovery_id: str, backup_name: str, counts: dict) -> None:
    """Appends an attributable recovery event through the same append function the services use."""
    head = json.loads(_psql_super("SELECT row_to_json(h) FROM governance.audit_heads h WHERE stream_id = 'governance-audit'"))
    sequence, previous = head["sequence"] + 1, head["head_hash"]
    now = dt.datetime.now(dt.timezone.utc)
    event_id = str(uuid.uuid4())
    body = {"schemaVersion": 1, "eventId": event_id, "eventType": "recovery.restore.applied", "outcome": "recovery_mode",
            "occurredAtUtc": now.isoformat(), "producer": "operator-tooling", "actor": {"type": "human", "ref": "platform-operator"},
            "reasonCode": None, "correlation": {"traceId": None},
            "operation": {"invocationId": None, "approvalId": None, "authorityId": None, "executionId": None, "intentDigest": None, "policyRevision": None},
            "details": {"recoveryId": recovery_id, "backup": backup_name, "neutralized": counts}}
    digest = checkpoints.event_hash("governance-audit", sequence, previous, body)
    body_sql = json.dumps(body).replace("'", "''")
    _psql_super(f"SELECT governance.append_audit_event('governance-audit', {sequence}, '{event_id}', 'recovery.restore.applied', "
                f"'{now.isoformat()}', '{body_sql}'::jsonb, '{previous}', '{digest}')")


def recovery_complete() -> None:
    """Operator decision after reconciliation: leave recovery mode under the NEW epoch and re-verify policy."""
    state = provisioning.read_interlock()
    if state.get("mode") != "recovery":
        raise CommandError("platform is not in recovery mode")
    provisioning.write_interlock("normal", state["epoch"], "recovery completed by operator")
    # The restored gate state is historical (a backup is captured with the gate closed). OPA is reconciled
    # against the CURRENT reviewed release through the full verified activation before anything reopens.
    from .governance import ManagementApi
    policy.activate(ManagementApi("erin"), reason="recovery completion")
    info("recovery completed; new operations only (restored unfinished work stays quarantined for reconciliation)")


# --------------------------------------------------------------------------------------------- drill
def drill(directory) -> dict:
    """Isolated restore drill: never touches live containers or volumes."""
    manifest = _load_manifest(directory)
    report: dict = {"backup": directory.name, "manifestSignature": "valid"}
    work = paths.BACKUPS / ".drill-work"
    work.mkdir(parents=True, exist_ok=True)
    for entry in manifest["artifacts"]:
        _decrypt(directory, entry, work / entry["name"])
    report["artifactsVerified"] = [a["name"] for a in manifest["artifacts"]]
    name = f"{paths.PROJECT}-restore-drill-{secrets.token_hex(3)}"
    run(["docker", "run", "-d", "--name", name, "--network", "none", "-e", f"POSTGRES_PASSWORD={secrets.token_hex(12)}", POSTGRES_IMAGE])
    try:
        for _ in range(60):
            if run(["docker", "exec", name, "pg_isready", "-U", "postgres"], check=False).returncode == 0:
                break
            time.sleep(1)
        time.sleep(3)  # the image restarts the server once after initialization

        def q(sql: str) -> str:
            return run(["docker", "exec", "-u", "postgres", name, "psql", "-X", "-v", "ON_ERROR_STOP=1", "-At", "-d", "mcp_governance", "-c", sql]).stdout.strip()

        roles = ("governance_owner", "broker_owner", "governance_runtime", "broker_runtime", "evidence_reader", "governance_migrator", "broker_migrator")
        # Ownership/grant targets must exist; they are NOLOGIN here because nothing connects to the drill.
        run(["docker", "exec", "-u", "postgres", name, "psql", "-X", "-v", "ON_ERROR_STOP=1", "-c", "; ".join(f"CREATE ROLE {r} NOLOGIN" for r in roles)])
        run(["docker", "exec", "-u", "postgres", name, "psql", "-X", "-v", "ON_ERROR_STOP=1", "-c", "CREATE DATABASE mcp_governance"])
        with open(work / "platform.dump", "rb") as dump:
            restored = subprocess.run(["docker", "exec", "-i", "-u", "postgres", name, "pg_restore", "--exit-on-error", "--dbname=mcp_governance"],
                                      stdin=dump, capture_output=True, timeout=600)
        if restored.returncode != 0:
            raise CommandError("drill pg_restore failed: " + restored.stderr.decode(errors="replace")[-600:])
        report["migrations"] = {"governance": q("SELECT count(*) FROM governance.__ef_migrations_history"),
                                "broker": q("SELECT count(*) FROM execution.__ef_migrations_history")}
        report["beforeRecovery"] = _unfinished_counts(q)
        run(["docker", "exec", "-u", "postgres", name, "psql", "-X", "-v", "ON_ERROR_STOP=1", "-d", "mcp_governance", "-c", RECOVERY_SQL])
        report["afterRecovery"] = _unfinished_counts(q)
        report["neutralized"] = all(v == 0 for k, v in report["afterRecovery"].items() if k != "uncertainExecutions")

        def rows(sql: str) -> list[dict]:
            return [json.loads(line) for line in q(sql).splitlines() if line.strip()]
        chains = {s: checkpoints.verify_chain(s, query=rows) for s in checkpoints.STREAMS}
        report["restoredChains"] = {s: {"events": c["events"], "valid": c["valid"]} for s, c in chains.items()}
        report["checkpointFindingsAgainstLive"] = checkpoints.verify(chains=chains)["findings"]
    finally:
        run(["docker", "rm", "-f", name], check=False)
        for f in work.iterdir():
            f.unlink()
        work.rmdir()
    return report


def register(sub) -> None:
    def do_backup(args):
        print(backup(args.reason))

    def do_restore(args):
        print(json.dumps(restore(paths.BACKUPS / args.name, args.confirm), indent=2))

    def do_drill(args):
        report = drill(paths.BACKUPS / args.name)
        print(json.dumps(report, indent=2))
        return report["neutralized"] and all(c["valid"] for c in report["restoredChains"].values())

    p = sub.add_parser("backup", help="coordinated encrypted backup inside a closed-gate maintenance boundary")
    p.add_argument("--reason", default="on-demand backup")
    p.set_defaults(fn=do_backup)
    p = sub.add_parser("restore", help="REPLACE live platform state from a backup (enters recovery mode; requires --confirm)")
    p.add_argument("name", help="backup folder name under backups/")
    p.add_argument("--confirm", default="")
    p.set_defaults(fn=do_restore)
    p = sub.add_parser("restore-drill", help="restore a backup into a disposable isolated container and verify it")
    p.add_argument("name")
    p.set_defaults(fn=do_drill)
    sub.add_parser("recovery-complete", help="leave recovery mode after reconciliation (operator decision)").set_defaults(fn=lambda _a: recovery_complete())
