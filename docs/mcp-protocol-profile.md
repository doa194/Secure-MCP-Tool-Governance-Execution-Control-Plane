# MCP protocol profile

The Gateway is an MCP server implemented with the official C# SDK (`ModelContextProtocol.AspNetCore`
2.4.0). This page defines exactly which protocol features it supports and how they behave. The Broker uses
the same SDK as an MCP *client* toward the protected servers.

## Transport and revisions

| Item | Behavior |
|---|---|
| Endpoint | `https://localhost:7443/mcp` (container `https://gateway:8443/mcp`) |
| Transport | Streamable HTTP, **stateless** (no session id; every request stands alone) |
| Primary revision | **2026-07-28**: per-request `_meta` carries `io.modelcontextprotocol/protocolVersion`, `clientInfo` and `clientCapabilities`; `server/discover` describes the server |
| Compatibility revision | **2025-11-25**: `initialize` handshake; requests for any other version are negotiated down to 2025-11-25; Tasks are not advertised |
| Unsupported revision header | rejected before processing: HTTP 400 with JSON-RPC error `-32022` |
| Browser origins | any `Origin` header not on the allowlist → HTTP 403 (DNS-rebinding defense) |
| Hosts | `localhost`, `127.0.0.1`, `gateway`, `mcp-gateway.localhost` |
| Rate limit | token bucket per authenticated subject: 60 requests burst, 30 per 10 seconds; excess → HTTP 429 |
| Trace context | incoming `traceparent` is ignored (clients cannot choose trace ids); outgoing calls propagate normally |

## Authorization discovery

Unauthenticated requests receive:

```http
HTTP/1.1 401 Unauthorized
WWW-Authenticate: Bearer resource_metadata="https://localhost:7443/.well-known/oauth-protected-resource/mcp"
```

The protected resource metadata names the resource `https://localhost:7443/mcp` and the authorization server
`https://keycloak.localhost:8443/realms/secure-mcp`. Tokens must have audience `mcp-gateway` and belong to a
human principal.

## Capabilities

| Capability | Support |
|---|---|
| `tools` | `tools/list` (personalized, `cacheScope: private`, 30 s TTL) and `tools/call` |
| `resources` | `resources/list`, `resources/read` for `governance://docs/tool-usage` and `governance://docs/execution-outcomes` (no subscriptions, no templates) |
| Tasks extension `io.modelcontextprotocol/tasks` | 2026-07-28 only, for clients that declare it |
| Elicitation (form mode) | used for requester clarification (MRTR) when the client declares it |
| Prompts, sampling, logging, completions, subscriptions | not offered |

### Governed tools

| Tool | Read-only | Notes |
|---|---|---|
| `operations.get_workload_status` | yes | clarification when `workloadId` is missing |
| `operations.restart_workload` | no | Task for declaring clients |
| `inventory.get_stock` | yes | clarification when `item` is missing |
| `inventory.adjust_stock` | no | Task for declaring clients; bound idempotency key |
| `platform.get_operation_status` | yes | status of the caller's own operation |
| `platform.cancel_operation` | no | cancel the caller's own operation |

### Results

Every `tools/call` result has `structuredContent` with `outcome`, `operationId`, `executionConfirmed`
and, when established, `effect` and the projected `result`. `isError` is true for every outcome except
`completed`, `pending_approval` and `accepted`. Model-facing text never claims success without
`executionConfirmed: true`.

A client may pass `params._meta["io.securemcp/submissionKey"]`; repeating a call with the same key returns
the same operation instead of creating a new one (scenario EX-01).

## Tasks

* Created only when the client declared the extension **and** the tool is not read-only. The result is a
  `CreateTaskResult` (`resultType: "task"`, `taskId`, `status`, `ttlMs: 3600000`, `pollIntervalMs: 2000`).
* `tasks/get` returns the current status; when finished, the final `CallToolResult` is in `result`.
* `tasks/cancel` cancels the operation if it has not been dispatched.
* `tasks/update` delivers input responses for a task waiting for input.
* A task is visible only to its creator; other users get "not found". Unknown task → `-32602`;
  a client that did not declare the extension → `-32021`.

## Requester clarification (MRTR)

When a tool's target argument is missing and the client supports form elicitation, the result is:

```json
{ "resultType": "input_required",
  "inputRequests": { "governed_clarification": { "method": "elicitation/create", "params": { "mode": "form",
      "message": "Select the item for this request.", "requestedSchema": { "...": "oneOf the caller's permitted targets" } } } },
  "requestState": "<opaque reference>" }
```

The client repeats `tools/call` with `inputResponses` and the same `requestState`. The reference is a random
256-bit interaction id stored by Governance: single use, bound to the caller and tool, valid 5 minutes. A
forged or reused reference executes nothing (scenarios FN-07 and MCP-04). The model never fills in the
answer; in the demonstration agent the human does.

## SDK features marked experimental

The Gateway uses `CallToolWithAlternateHandler` (to return a `CreateTaskResult` from `tools/call`) and
custom request handlers (`tasks/*`), which SDK 2.4.0 marks with diagnostic `MCPEXP002`. The warning is
suppressed in [`SecureMcp.Gateway.csproj`](../src/SecureMcp.Gateway/SecureMcp.Gateway.csproj) with a
justification. Behavior is covered by scenarios FN-03, FN-06, FN-07 and MCP-02; API changes in later SDK
versions may require adaptation.
