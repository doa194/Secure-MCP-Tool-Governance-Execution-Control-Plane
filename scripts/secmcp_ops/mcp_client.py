"""Independent MCP wire client (Streamable HTTP, JSON-RPC) for protocol and security scenarios.

Why this file exists: scenarios must exercise the Gateway WITHOUT the cooperation of the demonstration
agent or the official SDK, so protocol and authorization behavior is checked from an independent
implementation (ADR-13.03/13.04). It speaks both accepted revisions:
  * 2026-07-28 (primary): stateless, every request carries the revision and client capabilities in
    params._meta; Tasks are requested by declaring the tasks extension.
  * 2025-11-25 (compatibility): initialize handshake, then requests with the negotiated version header.
"""
from __future__ import annotations

import itertools
import json

from . import paths
from .http import Client

PRIMARY = "2026-07-28"
LEGACY = "2025-11-25"
TASKS_EXTENSION = "io.modelcontextprotocol/tasks"
_ids = itertools.count(1)


class McpError(Exception):
    def __init__(self, status: int, error: dict | None, raw: str):
        self.status = status
        self.error = error or {}
        self.code = self.error.get("code")
        super().__init__(f"HTTP {status} {self.error or raw[:200]}")


def _parse(resp) -> dict:
    content_type = (resp.headers.get("Content-Type") or "").lower()
    text = resp.text
    if "text/event-stream" in content_type:
        # The response stream may carry several events; the JSON-RPC response is the one with an id.
        message = None
        for block in text.split("\n\n"):
            data = "\n".join(line[5:].lstrip() for line in block.splitlines() if line.startswith("data:"))
            if data:
                candidate = json.loads(data)
                if "id" in candidate and ("result" in candidate or "error" in candidate):
                    message = candidate
        return message or {}
    return json.loads(text) if text.strip() else {}


class McpClient:
    def __init__(self, token: str | None, *, protocol: str = PRIMARY, tasks: bool = True, elicitation: bool = True,
                 url: str = paths.GATEWAY_URL, extra_headers: dict | None = None):
        self.token = token
        self.protocol = protocol
        self.tasks = tasks
        self.elicitation = elicitation
        self.url = url
        self.extra_headers = extra_headers or {}
        self.http = Client()
        self.initialized = False

    # ----------------------------------------------------------------------------------------- plumbing
    def _capabilities(self) -> dict:
        caps: dict = {}
        if self.elicitation:
            caps["elicitation"] = {"form": {}}
        if self.tasks and self.protocol == PRIMARY:
            caps["extensions"] = {TASKS_EXTENSION: {}}
        return caps

    def _headers(self, method: str, name: str | None) -> dict:
        headers = {"Content-Type": "application/json", "Accept": "application/json, text/event-stream",
                   "MCP-Protocol-Version": self.protocol, "Mcp-Method": method}
        if name:
            headers["Mcp-Name"] = name
        if self.token:
            headers["Authorization"] = f"Bearer {self.token}"
        headers.update(self.extra_headers)
        return headers

    def raw(self, method: str, params: dict | None = None, *, name: str | None = None, notify: bool = False):
        params = dict(params or {})
        if self.protocol == PRIMARY:
            meta = dict(params.get("_meta") or {})
            meta.setdefault("io.modelcontextprotocol/protocolVersion", PRIMARY)
            meta.setdefault("io.modelcontextprotocol/clientInfo", {"name": "secmcp-scenario-client", "version": "1.0.0"})
            meta.setdefault("io.modelcontextprotocol/clientCapabilities", self._capabilities())
            params["_meta"] = meta
        message = {"jsonrpc": "2.0", "method": method, "params": params}
        if not notify:
            message["id"] = next(_ids)
        resp = self.http.post(self.url, json_body=message, headers=self._headers(method, name), timeout=90)
        return resp

    def request(self, method: str, params: dict | None = None, *, name: str | None = None) -> dict:
        if self.protocol == LEGACY and not self.initialized and method != "initialize":
            self.initialize()
        resp = self.raw(method, params, name=name)
        if resp.status >= 400 and not resp.body:
            raise McpError(resp.status, None, "")
        try:
            message = _parse(resp)
        except json.JSONDecodeError as exc:
            raise McpError(resp.status, None, resp.text) from exc
        if resp.status >= 400 or "error" in message:
            raise McpError(resp.status, message.get("error"), resp.text)
        return message.get("result", {})

    # ---------------------------------------------------------------------------------------- operations
    def initialize(self) -> dict:
        result = self.request("initialize", {"protocolVersion": LEGACY, "capabilities": self._capabilities(),
                                             "clientInfo": {"name": "secmcp-scenario-client", "version": "1.0.0"}})
        self.initialized = True
        self.raw("notifications/initialized", {}, notify=True)
        return result

    def discover(self) -> dict:
        return self.request("server/discover", {})

    def list_tools(self) -> list[dict]:
        return self.request("tools/list", {}).get("tools", [])

    def call_tool(self, name: str, arguments: dict, *, input_responses: dict | None = None, request_state: str | None = None,
                  meta: dict | None = None) -> dict:
        params: dict = {"name": name, "arguments": arguments}
        if meta:
            params["_meta"] = dict(meta)
        if input_responses is not None:
            params["inputResponses"] = input_responses
        if request_state is not None:
            params["requestState"] = request_state
        return self.request("tools/call", params, name=name)

    def tasks_get(self, task_id: str) -> dict:
        return self.request("tasks/get", {"taskId": task_id}, name=task_id)

    def tasks_cancel(self, task_id: str) -> dict:
        return self.request("tasks/cancel", {"taskId": task_id}, name=task_id)

    def list_resources(self) -> list[dict]:
        return self.request("resources/list", {}).get("resources", [])

    def read_resource(self, uri: str) -> dict:
        return self.request("resources/read", {"uri": uri}, name=uri)


def structured(result: dict) -> dict:
    """Returns the governed structured outcome of a tools/call result (or task result)."""
    if result.get("resultType") == "task":
        return {"outcome": "accepted", "taskId": result.get("taskId"), "status": result.get("status")}
    payload = result.get("structuredContent")
    if payload is None:
        for item in result.get("content", []):
            if item.get("type") == "text":
                try:
                    payload = json.loads(item["text"])
                except (ValueError, KeyError):
                    payload = {"text": item.get("text")}
                break
    return payload or {}
