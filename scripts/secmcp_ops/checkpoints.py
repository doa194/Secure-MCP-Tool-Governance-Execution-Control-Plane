"""Independent audit-chain verification and signed audit checkpoints.

Why this file exists: the services append audit events through database functions that link every event
to the previous one by hash. Anyone with database superuser access could still rewrite a whole chain
consistently, so the operator periodically signs the current head of each chain with an Ed25519 key that
lives OUTSIDE the database (deploy/.operator). Later verification recomputes every hash with this
independent Python implementation and checks each signed checkpoint still matches; a rewritten,
truncated or rolled-back chain is detected.

Hash formula (same as src/SecureMcp.Contracts/Audit/AuditChain.cs, implemented independently here):
    H(i) = SHA-256("secure-mcp-audit-v1" 0x00 stream 0x00 seq 0x00 H(i-1) 0x00 canonical(body))
"""
from __future__ import annotations

import datetime as dt
import hashlib
import json
import os

from cryptography.exceptions import InvalidSignature
from cryptography.hazmat.primitives import serialization

from . import paths, provisioning
from .shell import CommandError, compose, info

GENESIS = "sha256:" + "0" * 64
STREAMS = {"governance-audit": "governance", "broker-audit": "execution"}
CHECKPOINT_DIR = paths.OPERATOR / "checkpoints"


def canonical(value) -> bytes:
    """RFC 8785 for the subset used by audit bodies (objects, arrays, strings, integers, booleans, null)."""
    return json.dumps(value, sort_keys=True, separators=(",", ":"), ensure_ascii=False, allow_nan=False).encode("utf-8")


def event_hash(stream: str, sequence: int, previous: str, body) -> str:
    material = b"\0".join([b"secure-mcp-audit-v1", stream.encode(), str(sequence).encode(), previous.encode(), canonical(body)])
    return "sha256:" + hashlib.sha256(material).hexdigest()


def _query(sql: str) -> list[dict]:
    os.environ["PGPASSWORD"] = provisioning.secret("evidence_reader_password")
    try:
        # Read-only evidence role over the container-local socket; the password travels via environment.
        result = compose("exec", "-T", "-e", "PGPASSWORD", "postgres", "psql", "-X", "-q", "-At", "-v", "ON_ERROR_STOP=1",
                         "-U", "evidence_reader", "-d", "mcp_governance", "-c", sql, timeout=300)
    finally:
        os.environ.pop("PGPASSWORD", None)
    return [json.loads(line) for line in result.stdout.splitlines() if line.strip()]


def load_chain(stream: str, query=None) -> tuple[list[dict], dict | None]:
    query = query or _query
    schema = STREAMS[stream]
    rows = query(f"SELECT row_to_json(t) FROM (SELECT sequence, body, previous_hash, event_hash FROM {schema}.audit_events "
                  f"WHERE stream_id = '{stream}' ORDER BY sequence) t")
    heads = query(f"SELECT row_to_json(h) FROM (SELECT sequence, head_hash FROM {schema}.audit_heads WHERE stream_id = '{stream}') h")
    return rows, (heads[0] if heads else None)


def verify_chain(stream: str, query=None) -> dict:
    """Recomputes one chain. `query` lets a restore drill read from an isolated database instead of live."""
    rows, head = load_chain(stream, query)
    previous, expected_seq, problems = GENESIS, 1, []
    hashes = {0: GENESIS}
    for row in rows:
        if row["sequence"] != expected_seq:
            problems.append(f"sequence gap at {expected_seq} (found {row['sequence']})")
        if row["previous_hash"] != previous:
            problems.append(f"broken link at {row['sequence']}")
        recomputed = event_hash(stream, row["sequence"], row["previous_hash"], row["body"])
        if recomputed != row["event_hash"]:
            problems.append(f"hash mismatch at {row['sequence']}")
        previous = row["event_hash"]
        hashes[row["sequence"]] = row["event_hash"]
        expected_seq = row["sequence"] + 1
    if head is None or head["sequence"] != len(rows) or head["head_hash"] != previous:
        problems.append("stream head does not match the last event")
    return {"stream": stream, "events": len(rows), "head": previous, "valid": not problems, "problems": problems[:20], "_hashes": hashes}


def _signing_key():
    return serialization.load_pem_private_key((paths.OPERATOR / "checkpoint-signing.key").read_bytes(), None)


def _public_key():
    return serialization.load_pem_public_key((paths.OPERATOR / "checkpoint-signing.pub").read_bytes())


def create() -> list[dict]:
    CHECKPOINT_DIR.mkdir(parents=True, exist_ok=True)
    created = []
    for stream in STREAMS:
        result = verify_chain(stream)
        if not result["valid"]:
            raise CommandError(f"refusing to checkpoint an invalid chain {stream}: {result['problems']}")
        statement = {"version": 1, "stream": stream, "sequence": result["events"], "headHash": result["head"],
                     "createdAt": dt.datetime.now(dt.timezone.utc).replace(microsecond=0).isoformat()}
        signature = _signing_key().sign(canonical(statement))
        document = {"statement": statement, "signature": signature.hex(), "algorithm": "Ed25519"}
        name = f"{stream}-{result['events']:08d}-{statement['createdAt'].replace(':', '')}.json"
        (CHECKPOINT_DIR / name).write_text(json.dumps(document, indent=2), encoding="utf-8")
        created.append(statement)
    return created


def verify(chains: dict | None = None) -> dict:
    public = _public_key()
    chains = chains or {s: verify_chain(s) for s in STREAMS}
    findings, checked = [], 0
    for path in sorted(CHECKPOINT_DIR.glob("*.json")) if CHECKPOINT_DIR.exists() else []:
        document = json.loads(path.read_text(encoding="utf-8"))
        statement = document["statement"]
        checked += 1
        try:
            public.verify(bytes.fromhex(document["signature"]), canonical(statement))
        except (InvalidSignature, ValueError):
            findings.append(f"{path.name}: signature invalid")
            continue
        chain = chains[statement["stream"]]
        observed = chain["_hashes"].get(statement["sequence"])
        if observed is None:
            findings.append(f"{path.name}: chain is shorter than the signed checkpoint (truncation or rollback)")
        elif observed != statement["headHash"]:
            findings.append(f"{path.name}: chain rewritten before sequence {statement['sequence']}")
    latest = max((json.loads(p.read_text(encoding="utf-8"))["statement"]["createdAt"] for p in CHECKPOINT_DIR.glob("*.json")), default=None) if CHECKPOINT_DIR.exists() else None
    return {
        "chains": {s: {k: v for k, v in c.items() if k != "_hashes"} for s, c in chains.items()},
        "checkpointsChecked": checked, "latestCheckpoint": latest, "findings": findings,
        "valid": all(c["valid"] for c in chains.values()) and not findings,
    }


def register(sub) -> None:
    def do_create(_args):
        for statement in create():
            print(f"  signed checkpoint {statement['stream']} @ {statement['sequence']} {statement['headHash'][:23]}...")

    def do_verify(_args):
        report = verify()
        print(json.dumps(report, indent=2))
        info("audit verification " + ("PASSED" if report["valid"] else "FAILED"))
        return report["valid"]

    sub.add_parser("checkpoint", help="verify audit chains and sign their current heads").set_defaults(fn=do_create)
    sub.add_parser("audit-verify", help="recompute audit chains and verify all signed checkpoints").set_defaults(fn=do_verify)
