"""Scenario runner core: typed scenario definitions, result semantics and the shared execution context.

Why this file exists: operational and security behavior is verified against the RUNNING deployment, not
mocks (ADR-13.04/13.05). Each scenario is a small, code-owned handler with a stable id, the threat or
requirement it covers, and an explicit expected outcome. Results are never inferred: a scenario that
could not reach its boundary is "blocked" or "inconclusive", not "passed".
"""
from __future__ import annotations

import dataclasses
import json
import time
import traceback
from typing import Callable

from .. import identity, paths
from ..governance import ManagementApi
from ..mcp_client import McpClient, McpError, structured
from ..shell import compose

PASSED, FAILED, BLOCKED, SKIPPED, INCONCLUSIVE = "passed", "failed", "blocked", "skipped", "inconclusive"


@dataclasses.dataclass
class Scenario:
    id: str
    title: str
    family: str
    suites: tuple[str, ...]
    threat: str
    requirements: tuple[str, ...]
    expected: str
    handler: Callable[["Context", "Recorder"], None]
    revision: int = 1


class ScenarioFailure(Exception):
    pass


class ScenarioBlocked(Exception):
    pass


class Recorder:
    """Collects minimized observations for one scenario (no tokens, secrets or raw payloads)."""

    def __init__(self) -> None:
        self.observations: list[dict] = []
        self.checks: list[dict] = []

    def note(self, label: str, value) -> None:
        self.observations.append({"label": label, "value": _minimize(value)})

    def check(self, label: str, condition: bool, detail=None) -> None:
        self.checks.append({"check": label, "ok": bool(condition), "detail": _minimize(detail)})
        if not condition:
            raise ScenarioFailure(f"{label}: {json.dumps(_minimize(detail))[:300]}")


def _minimize(value):
    text = json.dumps(value, default=str)
    if len(text) > 1200:
        return text[:1200] + "...(truncated)"
    return value


SCENARIOS: list[Scenario] = []


def scenario(id: str, title: str, family: str, suites: tuple[str, ...], threat: str, requirements: tuple[str, ...], expected: str):
    def register(fn):
        SCENARIOS.append(Scenario(id, title, family, suites, threat, requirements, expected, fn))
        return fn
    return register


class Context:
    """Shared helpers: identities, MCP clients, management API sessions and synthetic-target observation."""

    def __init__(self) -> None:
        self._tokens: dict[tuple[str, str], tuple[str, float]] = {}
        self._apis: dict[str, tuple[ManagementApi, float]] = {}

    # ---------------------------------------------------------------------------------------- identity
    def token(self, user: str, client_id: str = "mcp-test-client") -> str:
        key = (user, client_id)
        cached = self._tokens.get(key)
        if cached and cached[1] > time.time():
            return cached[0]
        token = identity.access_token(user, client_id)
        self._tokens[key] = (token, time.time() + 180)  # access tokens live 5 minutes; refresh early
        return token

    def mcp(self, user: str | None, **kwargs) -> McpClient:
        return McpClient(self.token(user) if user else None, **kwargs)

    def api(self, user: str) -> ManagementApi:
        cached = self._apis.get(user)
        if cached and cached[1] > time.time():
            return cached[0]
        api = ManagementApi(user)
        self._apis[user] = (api, time.time() + 180)
        return api

    # ----------------------------------------------------------------------------------- MCP helpers
    @staticmethod
    def call(client: McpClient, tool: str, args: dict, **kw) -> dict:
        return client.call_tool(tool, args, **kw)

    @staticmethod
    def outcome(result: dict) -> dict:
        return structured(result)

    def wait_task(self, client: McpClient, task_id: str, timeout: float = 60) -> dict:
        deadline = time.time() + timeout
        last: dict = {}
        while time.time() < deadline:
            last = client.tasks_get(task_id)
            if last.get("status") in ("completed", "failed", "cancelled"):
                return last
            time.sleep(1.5)
        return last

    @staticmethod
    def task_outcome(task: dict) -> dict:
        result = task.get("result") or {}
        return result.get("structuredContent") or {}

    def find_pending_approval(self, operation: str, target: str, timeout: float = 20) -> dict | None:
        deadline = time.time() + timeout
        while time.time() < deadline:
            pending = self.api("bob").get("/api/v1/approvals/pending")
            matches = [p for p in pending if p.get("operation") == operation and p.get("target") == target]
            if matches:
                return sorted(matches, key=lambda p: p.get("createdAt", ""))[-1]
            time.sleep(1)
        return None

    def investigate(self, invocation_id: str) -> dict:
        return self.api("erin").get(f"/api/v1/admin/audit/operations/{invocation_id}")

    # --------------------------------------------------------------------- synthetic target observation
    @staticmethod
    def operations_state() -> dict:
        out = compose("exec", "-T", "operations-mcp", "dotnet", "/app/OperationsMcp.dll", "observe", timeout=60).stdout
        return json.loads(out[out.index("{"):])

    def restart_count(self, workload: str) -> int:
        return next(w["restartCount"] for w in self.operations_state()["workloads"] if w["id"] == workload)

    @staticmethod
    def set_fault(mode: str, delay: int = 0, uses: int = 1) -> None:
        compose("exec", "-T", "operations-mcp", "dotnet", "/app/OperationsMcp.dll", "fault", mode, str(delay), str(uses), timeout=60)

    @staticmethod
    def stock(sku: str) -> int:
        out = compose("exec", "-T", "-u", "postgres", "inventory-db", "psql", "-X", "-At", "-d", "inventory", "-c",
                      f"SELECT quantity FROM items WHERE sku = '{sku}'", timeout=60).stdout
        return int(out.strip())

    @staticmethod
    def adjustments(sku: str) -> int:
        out = compose("exec", "-T", "-u", "postgres", "inventory-db", "psql", "-X", "-At", "-d", "inventory", "-c",
                      f"SELECT count(*) FROM adjustments WHERE sku = '{sku}'", timeout=60).stdout
        return int(out.strip())


def run(selected: list[Scenario], ctx: Context, progress: Callable[[str], None]) -> list[dict]:
    results = []
    for sc in selected:
        rec = Recorder()
        started = time.time()
        status, message = PASSED, ""
        try:
            sc.handler(ctx, rec)
        except ScenarioFailure as exc:
            status, message = FAILED, str(exc)
        except ScenarioBlocked as exc:
            status, message = BLOCKED, str(exc)
        except McpError as exc:
            status, message = INCONCLUSIVE, f"unexpected protocol error: {exc}"
        except Exception as exc:  # noqa: BLE001 - any harness error must surface as inconclusive, never pass
            status, message = INCONCLUSIVE, f"{type(exc).__name__}: {exc}"
            rec.note("traceback", traceback.format_exc()[-1500:])
        result = {
            "id": sc.id, "revision": sc.revision, "title": sc.title, "family": sc.family, "threat": sc.threat,
            "requirements": list(sc.requirements), "expected": sc.expected, "status": status, "message": message,
            "durationSeconds": round(time.time() - started, 2), "checks": rec.checks, "observations": rec.observations,
        }
        results.append(result)
        progress(f"{status.upper():<12} {sc.id:<10} {sc.title}" + (f"  -- {message[:160]}" if message else ""))
    return results


def require(condition: bool, reason: str) -> None:
    """Marks a scenario as blocked when a precondition (not the behavior under test) is missing."""
    if not condition:
        raise ScenarioBlocked(reason)


__all__ = ["Context", "Recorder", "Scenario", "scenario", "SCENARIOS", "run", "require", "McpError", "paths",
           "PASSED", "FAILED", "BLOCKED", "SKIPPED", "INCONCLUSIVE"]
