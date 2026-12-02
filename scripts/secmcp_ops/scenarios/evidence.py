"""Evidence packages for scenario runs, plus the credential-disclosure scan.

Why this file exists: a run is only useful as evidence if it is reproducible and honest about scope
(ADR-13.05 #17-#24). Each package holds a manifest (code/config/image/policy/model identity), the
machine-readable results and a short human summary. Packages are bounded: no raw logs, traces, tokens
or secret values are copied, only minimized observations and counts.
"""
from __future__ import annotations

import datetime as dt
import hashlib
import json
import os
import platform
import re
import urllib.parse
import urllib.request

from .. import paths, provisioning, vault
from ..shell import compose, run

JWT = re.compile(r"eyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}")


def _sentinels() -> list[str]:
    values = []
    for f in paths.SECRETS.iterdir():
        if f.is_file() and f.name != "test-users.json":
            v = f.read_text(encoding="utf-8").strip()
            if len(v) >= 16:
                values.append(v)
    values += list(json.loads((paths.SECRETS / "test-users.json").read_text(encoding="utf-8")).values())
    if vault.INIT_FILE.exists():
        values += json.loads(vault.INIT_FILE.read_text(encoding="utf-8")).get("unseal_keys_b64", [])
    return values


def _count(text: str, sentinels: list[str]) -> tuple[int, int]:
    return sum(text.count(s) for s in sentinels), len(JWT.findall(text))


def scan_for_disclosure() -> dict:
    """Counts occurrences of known secret values and bearer-token-shaped strings on each surface."""
    sentinels = _sentinels()
    surfaces = []

    logs = compose("--profile", "agent", "logs", "--no-color", "--no-log-prefix", timeout=600).stdout
    surfaces.append(("container logs (all services; same Serilog events as Loki)", logs, bool(logs)))

    traces, inspected = [], True
    try:
        # Jaeger v2 serves the OTLP-JSON query API (/api/v3) only.
        with urllib.request.urlopen("http://127.0.0.1:16686/api/v3/services", timeout=10) as r:
            services = json.load(r).get("services") or []
        end = dt.datetime.now(dt.timezone.utc)
        window = {"query.start_time_min": (end - dt.timedelta(hours=24)).strftime("%Y-%m-%dT%H:%M:%SZ"),
                  "query.start_time_max": end.strftime("%Y-%m-%dT%H:%M:%SZ"), "query.search_depth": "200"}
        for svc in services:
            query = urllib.parse.urlencode({"query.service_name": svc, **window})
            with urllib.request.urlopen(f"http://127.0.0.1:16686/api/v3/traces?{query}", timeout=60) as r:
                traces.append(r.read().decode("utf-8", errors="replace"))
    except OSError as exc:
        inspected = False
        traces.append(f"jaeger unavailable: {exc}")
    surfaces.append(("Jaeger traces (all services, last 24h, up to 200 each)", "\n".join(traces), inspected))

    from ..checkpoints import _query
    audit = "\n".join(json.dumps(r) for r in _query(
        "SELECT row_to_json(t) FROM (SELECT body FROM governance.audit_events UNION ALL SELECT body FROM execution.audit_events) t"))
    surfaces.append(("governance and broker audit event bodies", audit, bool(audit)))

    vault_result = compose("exec", "-T", "vault", "cat", "/vault/logs/audit.log", check=False, timeout=300)
    surfaces.append(("Vault native audit log (values must be HMAC-ed)", vault_result.stdout, vault_result.returncode == 0 and bool(vault_result.stdout)))

    packaged = []
    if paths.EVIDENCE.exists():
        for f in paths.EVIDENCE.rglob("*"):
            if f.is_file():
                packaged.append(f.read_text(encoding="utf-8", errors="replace"))
    surfaces.append(("existing evidence packages", "\n".join(packaged), True))

    report = {"sentinelCount": len(sentinels), "surfaces": []}
    for name, text, was_inspected in surfaces:
        secrets_found, tokens_found = _count(text, sentinels)
        report["surfaces"].append({"surface": name, "inspected": was_inspected, "bytesInspected": len(text), "matches": secrets_found + tokens_found,
                                   "secretValueMatches": secrets_found, "bearerTokenMatches": tokens_found})
    report["notInspected"] = ["Prometheus series (labels are bounded enumerations by construction)",
                              "Loki store directly (it receives the same events as the container console, inspected above)"]
    return report


def _digest_tree(*roots) -> str:
    digest = hashlib.sha256()
    for root in roots:
        files = [root] if root.is_file() else sorted(p for p in root.rglob("*") if p.is_file())
        for f in files:
            digest.update(f.relative_to(paths.ROOT).as_posix().encode() + b"\0" + f.read_bytes().replace(b"\r\n", b"\n") + b"\0")
    return "sha256:" + digest.hexdigest()


def manifest(suite: str, options: dict) -> dict:
    git = run(["git", "-C", str(paths.ROOT), "rev-parse", "HEAD"], check=False).stdout.strip() or "no-commit"
    dirty = bool(run(["git", "-C", str(paths.ROOT), "status", "--porcelain"], check=False).stdout.strip())
    images = {}
    for line in compose("--profile", "agent", "images", "--format", "json", check=False).stdout.splitlines():
        try:
            entries = json.loads(line)
        except json.JSONDecodeError:
            continue
        for e in entries if isinstance(entries, list) else [entries]:
            images[e.get("ContainerName") or e.get("Repository")] = {"image": f"{e.get('Repository')}:{e.get('Tag')}", "id": e.get("ID")}
    model = None
    try:
        with urllib.request.urlopen("http://127.0.0.1:11434/api/tags", timeout=5) as r:
            model = next(({"name": m["name"], "digest": m.get("digest")} for m in json.load(r)["models"] if m["name"] == "gemma4:e4b"), None)
    except OSError:
        model = {"status": "unavailable"}
    policy = None
    try:
        from ..governance import ManagementApi
        policy = ManagementApi("erin").get("/api/v1/admin/gate")
    except Exception as exc:  # noqa: BLE001 - manifest must still be written
        policy = {"status": f"unavailable: {type(exc).__name__}"}
    return {
        "suite": suite, "options": options, "createdAt": dt.datetime.now(dt.timezone.utc).isoformat(),
        "source": {"gitCommit": git, "workingTreeModified": dirty,
                   "configDigest": _digest_tree(paths.DEPLOY / "config", *sorted(paths.DEPLOY.glob("compose*.yaml"))),
                   "policySourceDigest": _digest_tree(paths.POLICY / "securemcp")},
        "policyGate": policy, "model": model, "images": images,
        "host": {"platform": platform.platform(), "python": platform.python_version(),
                 "docker": run(["docker", "version", "--format", "{{.Server.Version}}"], check=False).stdout.strip(),
                 "cpus": os.cpu_count()},
        "interlock": provisioning.read_interlock() if paths.INTERLOCK.exists() else None,
    }


def write_package(suite: str, options: dict, results: list[dict], started: dt.datetime) -> str:
    stamp = started.strftime("%Y%m%dT%H%M%SZ")
    target = paths.EVIDENCE / f"{stamp}-{suite}"
    target.mkdir(parents=True, exist_ok=True)
    (target / "manifest.json").write_text(json.dumps(manifest(suite, options), indent=2), encoding="utf-8")
    (target / "results.json").write_text(json.dumps(results, indent=2), encoding="utf-8")
    counts: dict[str, int] = {}
    for r in results:
        counts[r["status"]] = counts.get(r["status"], 0) + 1
    lines = [f"# Scenario run {stamp} ({suite})", "", "| Status | Count |", "|---|---|"]
    lines += [f"| {k} | {v} |" for k, v in sorted(counts.items())]
    lines += ["", "| Id | Family | Scenario | Status | Seconds | Note |", "|---|---|---|---|---|---|"]
    for r in results:
        note = r["message"].replace("|", "/")[:140]
        lines.append(f"| {r['id']} | {r['family']} | {r['title']} | {r['status']} | {r['durationSeconds']} | {note} |")
    lines += ["", "A passed scenario is bounded evidence for the tested case only; it is not a proof of absence of other defects."]
    (target / "summary.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    return str(target)
