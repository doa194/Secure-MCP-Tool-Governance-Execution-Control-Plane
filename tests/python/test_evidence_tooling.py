"""Unit tests for the trusted operator tooling's own security logic (ADR-13.05 #25: test the runner).

They run without Docker: the audit-chain verifier, signed checkpoints and backup encryption are pure
functions over in-memory data and temporary directories.
Run:  python -m unittest discover -s tests/python -v
"""
from __future__ import annotations

import json
import pathlib
import sys
import tempfile
import unittest
from unittest import mock

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[2] / "scripts"))

from cryptography.hazmat.primitives import serialization  # noqa: E402
from cryptography.hazmat.primitives.asymmetric import ed25519  # noqa: E402

from secmcp_ops import backup, checkpoints, perf  # noqa: E402
from secmcp_ops.shell import CommandError  # noqa: E402

STREAM = "governance-audit"


def make_chain(bodies: list[dict]) -> list[dict]:
    rows, previous = [], checkpoints.GENESIS
    for seq, body in enumerate(bodies, start=1):
        digest = checkpoints.event_hash(STREAM, seq, previous, body)
        rows.append({"sequence": seq, "body": body, "previous_hash": previous, "event_hash": digest})
        previous = digest
    return rows


def fake_query(rows: list[dict], head_override: dict | None = None):
    def query(sql: str):
        if "audit_heads" in sql:
            return [head_override] if head_override else [{"sequence": len(rows), "head_hash": rows[-1]["event_hash"] if rows else checkpoints.GENESIS}]
        return rows if f"'{STREAM}'" in sql else []
    return query


class ChainVerificationTests(unittest.TestCase):
    def test_vectors_match_the_dotnet_implementation(self):
        # Same vector as tests/SecureMcp.UnitTests/Contracts/CanonicalEncodingTests.cs
        body = {"eventType": "policy.release.registered", "outcome": "registered", "details": {"artifactDigest": "sha256:abc"}, "sequence": 1}
        self.assertEqual("sha256:19ce04d365a26c5d48ae786fca058281bc7fd041aa7ed8bb38bcf2786e489b1f",
                         checkpoints.event_hash(STREAM, 1, checkpoints.GENESIS, body))

    def test_intact_chain_verifies(self):
        rows = make_chain([{"n": i} for i in range(5)])
        result = checkpoints.verify_chain(STREAM, query=fake_query(rows))
        self.assertTrue(result["valid"], result["problems"])

    def test_edited_body_is_detected(self):
        rows = make_chain([{"amount": 1}, {"amount": 2}])
        rows[0]["body"] = {"amount": 1000}
        result = checkpoints.verify_chain(STREAM, query=fake_query(rows))
        self.assertIn("hash mismatch at 1", result["problems"])

    def test_removed_event_is_detected(self):
        rows = make_chain([{"n": i} for i in range(3)])
        del rows[1]
        result = checkpoints.verify_chain(STREAM, query=fake_query(rows, {"sequence": 3, "head_hash": rows[-1]["event_hash"]}))
        self.assertFalse(result["valid"])

    def test_head_that_does_not_match_the_last_event_is_detected(self):
        rows = make_chain([{"n": 1}])
        result = checkpoints.verify_chain(STREAM, query=fake_query(rows, {"sequence": 1, "head_hash": "sha256:other"}))
        self.assertFalse(result["valid"])


class CheckpointTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        root = pathlib.Path(self.tmp.name)
        key = ed25519.Ed25519PrivateKey.generate()
        (root / "checkpoint-signing.key").write_bytes(key.private_bytes(serialization.Encoding.PEM, serialization.PrivateFormat.PKCS8, serialization.NoEncryption()))
        (root / "checkpoint-signing.pub").write_bytes(key.public_key().public_bytes(serialization.Encoding.PEM, serialization.PublicFormat.SubjectPublicKeyInfo))
        self.patches = [mock.patch.object(checkpoints.paths, "OPERATOR", root), mock.patch.object(checkpoints, "CHECKPOINT_DIR", root / "checkpoints")]
        for p in self.patches:
            p.start()
        self.rows = make_chain([{"n": i} for i in range(4)])
        chains = {STREAM: checkpoints.verify_chain(STREAM, query=fake_query(self.rows)),
                  "broker-audit": checkpoints.verify_chain("broker-audit", query=fake_query([]))}
        with mock.patch.object(checkpoints, "verify_chain", side_effect=lambda s, query=None: chains[s]):
            checkpoints.create()

    def tearDown(self):
        for p in self.patches:
            p.stop()
        self.tmp.cleanup()

    def _verify(self, rows):
        chains = {STREAM: checkpoints.verify_chain(STREAM, query=fake_query(rows)),
                  "broker-audit": checkpoints.verify_chain("broker-audit", query=fake_query([]))}
        return checkpoints.verify(chains=chains)

    def test_unchanged_chain_matches_signed_checkpoint(self):
        self.assertTrue(self._verify(self.rows)["valid"])

    def test_consistently_recomputed_history_is_caught_by_the_checkpoint(self):
        # An attacker with database access rewrites event 2 and recomputes every later hash consistently.
        bodies = [r["body"] for r in self.rows]
        bodies[1] = {"n": "rewritten"}
        report = self._verify(make_chain(bodies))
        self.assertFalse(report["valid"])
        self.assertTrue(any("rewritten" in f for f in report["findings"]))

    def test_truncation_or_rollback_is_caught_by_the_checkpoint(self):
        report = self._verify(self.rows[:2])
        self.assertTrue(any("shorter" in f for f in report["findings"]))

    def test_forged_checkpoint_signature_is_rejected(self):
        path = next((checkpoints.CHECKPOINT_DIR).glob(f"{STREAM}-*.json"))
        document = json.loads(path.read_text(encoding="utf-8"))
        document["statement"]["sequence"] = 2
        path.write_text(json.dumps(document), encoding="utf-8")
        self.assertTrue(any("signature invalid" in f for f in self._verify(self.rows)["findings"]))


class BackupEncryptionTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.dir = pathlib.Path(self.tmp.name)
        self.patch = mock.patch.object(backup, "KEY_FILE", self.dir / "backup.key")
        self.patch.start()

    def tearDown(self):
        self.patch.stop()
        self.tmp.cleanup()

    def test_round_trip_restores_identical_bytes(self):
        (self.dir / "a.dump").write_bytes(b"payload" * 100)
        entry = backup._encrypt(self.dir / "a.dump", "a.dump")
        self.assertFalse((self.dir / "a.dump").exists())  # plaintext is not kept
        backup._decrypt(self.dir, entry, self.dir / "out")
        self.assertEqual(b"payload" * 100, (self.dir / "out").read_bytes())

    def test_modified_ciphertext_is_refused(self):
        (self.dir / "a.dump").write_bytes(b"payload")
        entry = backup._encrypt(self.dir / "a.dump", "a.dump")
        enc = self.dir / entry["file"]
        data = bytearray(enc.read_bytes())
        data[-1] ^= 0x01
        enc.write_bytes(bytes(data))
        with self.assertRaises(CommandError):
            backup._decrypt(self.dir, entry, self.dir / "out")

    def test_artifact_cannot_be_swapped_under_another_name(self):
        (self.dir / "a.dump").write_bytes(b"payload")
        entry = backup._encrypt(self.dir / "a.dump", "a.dump")
        swapped = dict(entry, name="platform.dump")  # associated data binds the artifact name
        with self.assertRaises(Exception):
            backup._decrypt(self.dir, swapped, self.dir / "out")


class StatisticsTests(unittest.TestCase):
    def test_percentiles_interpolate(self):
        values = [1.0, 2.0, 3.0, 4.0]
        self.assertEqual(1.0, perf._percentile(values, 0.0))
        self.assertEqual(2.5, perf._percentile(values, 0.5))
        self.assertEqual(4.0, perf._percentile(values, 1.0))


if __name__ == "__main__":
    unittest.main()
