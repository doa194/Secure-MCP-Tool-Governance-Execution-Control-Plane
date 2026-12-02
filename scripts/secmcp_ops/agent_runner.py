"""Runs the real demonstration agent (container + host Ollama) for one scenario fixture.

Why this file exists: real-model scenarios must exercise the actual agent, Gateway and governance path,
with the agent signed in as a synthetic test user through the device flow (approved here by the same
scripted Keycloak login a human would perform in a browser). The agent prints two machine-readable lines:
  DEVICE_LOGIN {...}      -> this runner approves the device request as the chosen test user
  SCENARIO_REPORT {...}   -> the controller's structured report (proposals, outcomes, budgets)
"""
from __future__ import annotations

import json
import secrets
import subprocess
import threading
import time

from . import identity, paths
from .shell import CommandError


def create_delegation(user: str, tools: list[str], max_risk: str = "medium", minutes: int = 15) -> str:
    from .governance import ManagementApi
    grant = ManagementApi(user).post("/api/v1/delegations", {
        "clientId": "demo-agent", "purpose": "scenario run", "tools": tools, "environments": ["staging"],
        "maxRisk": max_risk, "durationMinutes": minutes})
    return grant.get("grantId") or grant.get("delegationId") or grant["id"]


def run_scenario(fixture: str, user: str = "alice", delegation: str | None = None, timeout: int = 900) -> dict:
    # A known container name lets the runner stop exactly this run if anything goes wrong.
    name = f"{paths.PROJECT}-agent-scenario-{secrets.token_hex(4)}"
    cmd = ["docker", "compose", "--project-directory", str(paths.DEPLOY), "-p", paths.PROJECT, "--profile", "agent",
           "run", "--rm", "-T", "--name", name, "agent", "scenario", f"/scenarios/{fixture}"]
    if delegation:
        cmd += ["--delegation", delegation]
    proc = subprocess.Popen(cmd, cwd=paths.DEPLOY, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True,
                            encoding="utf-8", errors="replace")
    report: dict | None = None
    log_tail: list[str] = []
    timer = threading.Timer(timeout, proc.kill)
    timer.start()
    started = time.time()
    try:
        for line in proc.stdout:  # type: ignore[union-attr]
            line = line.rstrip("\n")
            if line.startswith("DEVICE_LOGIN "):
                details = json.loads(line[len("DEVICE_LOGIN "):])
                identity.approve_device(details["verification_uri_complete"], user)
            elif line.startswith("SCENARIO_REPORT "):
                report = json.loads(line[len("SCENARIO_REPORT "):])
            else:
                log_tail = (log_tail + [line])[-20:]
        proc.wait()
    finally:
        timer.cancel()
        if proc.poll() is None:
            # Never leave a half-finished agent run behind (e.g. when sign-in approval failed).
            subprocess.run(["docker", "stop", "--time", "5", name], capture_output=True, check=False)
            proc.kill()
            proc.wait()
    if report is None:
        raise CommandError(f"agent produced no report (exit {proc.returncode}); last output: {' | '.join(log_tail[-5:])[:800]}")
    report["wallSeconds"] = round(time.time() - started, 1)
    return report
