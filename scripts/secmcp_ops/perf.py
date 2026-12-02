"""Bounded local performance profile (ADR-13.05 #11-#16).

Why this file exists: latency of the governed path must be measured on the real deployment, separately
for each path (discovery, governed read, Task-based mutation), with warmup and cooldown, and reported with
honest statistics. The workload deliberately stays below the Gateway's per-user rate limit (a security
control, not a capacity limit) and uses only synthetic targets. Results describe THIS host only.
"""
from __future__ import annotations

import concurrent.futures
import datetime as dt
import json
import statistics
import time

from . import identity, paths
from .mcp_client import McpClient, McpError, structured
from .shell import run


def _percentile(values: list[float], pct: float) -> float:
    ordered = sorted(values)
    if not ordered:
        return float("nan")
    k = (len(ordered) - 1) * pct
    lo, hi = int(k), min(int(k) + 1, len(ordered) - 1)
    return ordered[lo] + (ordered[hi] - ordered[lo]) * (k - lo)


def _summarize(samples: list[float], errors: int, wall: float) -> dict:
    ms = [s * 1000 for s in samples]
    return {"requests": len(samples) + errors, "errors": errors, "throughputPerSecond": round(len(samples) / wall, 2) if wall else None,
            "p50Ms": round(_percentile(ms, 0.50), 1), "p95Ms": round(_percentile(ms, 0.95), 1), "p99Ms": round(_percentile(ms, 0.99), 1),
            "meanMs": round(statistics.fmean(ms), 1) if ms else None, "maxMs": round(max(ms), 1) if ms else None}


def _timed(fn) -> tuple[float | None, bool]:
    start = time.perf_counter()
    try:
        ok = fn()
    except (McpError, OSError):
        return None, False
    return time.perf_counter() - start, bool(ok)


def _level(fn, total: int, concurrency: int) -> dict:
    samples, errors = [], 0
    started = time.perf_counter()
    with concurrent.futures.ThreadPoolExecutor(max_workers=concurrency) as pool:
        for duration, ok in pool.map(lambda _: _timed(fn), range(total)):
            if duration is not None and ok:
                samples.append(duration)
            else:
                errors += 1
    return _summarize(samples, errors, time.perf_counter() - started)


def _resources() -> list[dict]:
    out = run(["docker", "stats", "--no-stream", "--format", "{{json .}}"], check=False).stdout
    rows = []
    for line in out.splitlines():
        data = json.loads(line)
        if data.get("Name", "").startswith(paths.PROJECT):
            rows.append({"container": data["Name"].replace(paths.PROJECT + "-", ""), "cpu": data.get("CPUPerc"), "memory": data.get("MemUsage")})
    return rows


def measure(per_level: int = 24, levels: tuple[int, ...] = (1, 2, 4), task_samples: int = 6) -> dict:
    token = identity.access_token("alice")

    def discovery():
        return len(McpClient(token).list_tools()) > 0

    def governed_read():
        return structured(McpClient(token).call_tool("operations.get_workload_status", {"workloadId": "staging-payments"})).get("outcome") == "completed"

    report: dict = {"createdAt": dt.datetime.now(dt.timezone.utc).isoformat(), "host": "single local Docker Desktop host; numbers are not capacity claims",
                    "rateLimit": "60 burst / 30 per 10 s per user (security control)", "resourcesBefore": _resources(), "paths": {}}
    # Warmup: JIT, connection pools, token caches and the policy bundle are exercised before measuring.
    for _ in range(5):
        _timed(discovery)
        _timed(governed_read)
    time.sleep(10)
    for name, fn in (("discovery tools/list", discovery), ("governed read (policy + Broker + Vault + target)", governed_read)):
        report["paths"][name] = {}
        for concurrency in levels:
            report["paths"][name][f"concurrency {concurrency}"] = _level(fn, per_level, concurrency)
            time.sleep(10)  # cooldown: lets the per-user token bucket refill between levels

    accepted, completed, errors = [], [], 0
    for _ in range(task_samples):
        client = McpClient(token)
        start = time.perf_counter()
        try:
            # Policy requires a grace period of at least 5 seconds (the synthetic target does not actually wait).
            created = client.call_tool("operations.restart_workload", {"workloadId": "staging-inventory", "gracePeriodSeconds": 5})
            if created.get("resultType") != "task":
                errors += 1
                continue
            accepted.append(time.perf_counter() - start)
            while True:
                task = client.tasks_get(created["taskId"])
                if task.get("status") in ("completed", "failed", "cancelled"):
                    break
                time.sleep(0.5)  # stays below the per-user rate limit (3 requests/s sustained)
            if (task.get("result") or {}).get("structuredContent", {}).get("outcome") == "completed":
                completed.append(time.perf_counter() - start)
            else:
                errors += 1
        except McpError:
            errors += 1
        time.sleep(2)
    report["paths"]["medium-risk Task: submit -> accepted"] = _summarize(accepted, 0, sum(accepted) or 1)
    report["paths"]["medium-risk Task: submit -> confirmed completion (incl. 0.5 s polling)"] = _summarize(completed, errors, sum(completed) or 1)
    report["resourcesAfter"] = _resources()
    return report


def register(sub) -> None:
    def do_measure(args):
        report = measure(per_level=args.requests)
        stamp = dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%SZ")
        target = paths.EVIDENCE / f"{stamp}-performance"
        target.mkdir(parents=True, exist_ok=True)
        (target / "results.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
        lines = [f"# Performance profile {stamp}", "", report["host"], "", "| Path | Level | Requests | Errors | p50 ms | p95 ms | p99 ms | Throughput/s |", "|---|---|---|---|---|---|---|---|"]
        for path, levels in report["paths"].items():
            items = levels.items() if "requests" not in levels else [("-", levels)]
            for level, m in items:
                lines.append(f"| {path} | {level} | {m['requests']} | {m['errors']} | {m['p50Ms']} | {m['p95Ms']} | {m['p99Ms']} | {m['throughputPerSecond']} |")
        (target / "summary.md").write_text("\n".join(lines) + "\n", encoding="utf-8")
        print("\n".join(lines))
        print("evidence:", target)

    p = sub.add_parser("measure", help="bounded latency profile of the governed paths (writes an evidence package)")
    p.add_argument("--requests", type=int, default=24, help="requests per concurrency level")
    p.set_defaults(fn=do_measure)
