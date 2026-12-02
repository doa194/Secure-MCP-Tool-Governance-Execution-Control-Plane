"""Policy bundle build, test and controlled activation.

Why this file exists: OPA decisions are only trustworthy when the loaded bundle is a known, immutable
release. The activation flow therefore is:
  1. build an immutable bundle whose revision is derived from the source digest (r-<sha256 prefix>);
  2. register the release (revision + artifact digest) with Governance;
  3. close the security gate (no new admissions while the policy changes);
  4. atomically replace the active bundle file and restart OPA;
  5. ask Governance to verify the revision OPA ACTUALLY reports; only a match reopens the gate.
OPA runs from its pinned image with no network; nothing is downloaded.
"""
from __future__ import annotations

import hashlib
import os
import shutil
import time

from . import paths
from .shell import CommandError, compose, info, run

OPA_IMAGE = "openpolicyagent/opa:1.23.0-static@sha256:5eda3af02ff7b2c5f12bbf893a5bdebfde3adb8d6338e7fcf1f37d90b819e88d"
ACTIVE_BUNDLE = paths.RUNTIME / "opa" / "active" / "securemcp.tar.gz"


def _opa(*args: str, writable_dist: bool = False):
    mounts = ["-v", f"{paths.POLICY}:/policy:ro"]
    if writable_dist:
        paths.POLICY_DIST.mkdir(parents=True, exist_ok=True)
        mounts += ["-v", f"{paths.POLICY_DIST}:/dist"]
    return run(["docker", "run", "--rm", "--network", "none", "--read-only", "--cap-drop", "ALL", *mounts, OPA_IMAGE, *args], timeout=300)


def source_digest() -> str:
    """SHA-256 over every policy source file (path + content), in a stable order."""
    digest = hashlib.sha256()
    root = paths.POLICY / "securemcp"
    files = sorted(p for p in root.rglob("*") if p.is_file())
    files.append(paths.POLICY / ".manifest")
    for path in files:
        digest.update(path.relative_to(paths.POLICY).as_posix().encode() + b"\0")
        digest.update(path.read_bytes().replace(b"\r\n", b"\n") + b"\0")
    return digest.hexdigest()


def test() -> str:
    # policy/dist holds built bundles; loading them too would duplicate every rule.
    result = _opa("test", "/policy", "--ignore", "dist", "-v")
    summary = [line for line in result.stdout.splitlines() if line.startswith(("PASS:", "FAIL:", "ERROR:"))]
    info(summary[-1] if summary else "opa test completed")
    return result.stdout


def build() -> tuple[str, str, os.PathLike]:
    revision = f"r-{source_digest()[:12]}"
    target = paths.POLICY_DIST / f"securemcp-{revision}.tar.gz"
    if not target.exists():
        # Test files are excluded from the deployable artifact.
        _opa("build", "-b", "/policy", "--ignore", "*_test.rego", "--ignore", "dist", "--revision", revision, "-o", f"/dist/{target.name}", writable_dist=True)
    artifact_digest = "sha256:" + hashlib.sha256(target.read_bytes()).hexdigest()
    info(f"policy bundle {revision} ({artifact_digest[:19]}...)")
    return revision, artifact_digest, target


def ensure_initial_bundle() -> None:
    """OPA needs a bundle file to start. The first one is loaded with the gate still CLOSED; protected
    progression only begins after the verified activation step."""
    if ACTIVE_BUNDLE.exists():
        return
    _, _, artifact = build()
    install(artifact)


def install(artifact) -> None:
    ACTIVE_BUNDLE.parent.mkdir(parents=True, exist_ok=True)
    tmp = ACTIVE_BUNDLE.with_name("securemcp.tar.gz.next")
    shutil.copyfile(artifact, tmp)
    os.replace(tmp, ACTIVE_BUNDLE)


def activate(api, reason: str = "policy activation") -> dict:
    """Full controlled activation using a platform-operator session (api: governance.ManagementApi)."""
    revision, artifact_digest, artifact = build()
    api.post("/api/v1/admin/policy/releases", {"revision": revision, "artifactDigest": artifact_digest,
                                               "sourceReference": f"policy-source-sha256:{source_digest()}"}, expect=(204,))
    api.post("/api/v1/admin/policy/close-gate", {"reason": reason}, expect=(204,))
    install(artifact)
    compose("restart", "opa")
    deadline = time.time() + 60
    last = None
    while time.time() < deadline:
        last = api.post("/api/v1/admin/policy/activate", {"revision": revision}, expect=(200,))
        if last.get("outcome") == "activated":
            info(f"policy {revision} activated and verified; security gate open")
            return last
        time.sleep(2)
    raise CommandError(f"policy activation verification failed: {last}")
