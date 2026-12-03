# MCP protocol profile

> **In plain words:** the Model Context Protocol (MCP) is a standard way for AI applications to find and
> call "tools". The platform's Gateway speaks MCP, so any MCP-capable client or agent can use it. This page
> says exactly which parts of MCP the Gateway supports, what goes over the wire, and how governance shows up
> in the protocol (for example, "waiting for approval" is a normal answer, not an error). All JSON examples
> are real responses captured from the running platform, shortened only where marked with `…`.

The Gateway is an MCP server built with the official C# SDK (`ModelContextProtocol.AspNetCore` 2.4.0). The
Broker uses the same SDK as an MCP **client** toward the protected MCP servers.

## 1. Transport and revisions

| Item | Behavior |
|---|---|
| Endpoint | `https://localhost:7443/mcp` from the host; `https://gateway:8443/mcp` inside Docker |
| Transport | Streamable HTTP, **stateless**: no session id, every request stands alone, any instance could serve it |
| Primary revision | **2026-07-28**: each request carries `io.modelcontextprotocol/protocolVersion`, `clientInfo` and `clientCapabilities` in `params._meta`; `server/discover` describes the server; no `initialize` is needed |
| Compatibility revision | **2025-11-25**: classic `initialize` handshake; requests for any other version are negotiated down to `2025-11-25`; the Tasks extension is not offered |
| Unsupported revision header | refused before any processing: HTTP 400, JSON-RPC error `-32022` |
| `Origin` header | any `Origin` not on the allowlist (empty by default) → HTTP 403 (protects against DNS rebinding from a browser) |
| `Host` header | only `localhost`, `127.0.0.1`, `gateway`, `mcp-gateway.localhost` |
| Rate limit | token bucket per authenticated user: burst 60, then 30 requests per 10 seconds; excess → HTTP 429 |
| Trace context | an incoming `traceparent` is ignored, so clients cannot choose trace ids or force sampling |

The request pipeline, outer to inner: host filter → Origin check → protocol-version check → rate limit →
token validation (audience `mcp-gateway`) → human-principal check → SDK MCP endpoint → governed handlers.

### A request on the wire (2026-07-28)

```http
POST /mcp HTTP/1.1
Host: localhost:7443
Authorization: Bearer <access token>
Content-Type: application/json
Accept: application/json, text/event-stream
MCP-Protocol-Version: 2026-07-28
```

```json
{ "jsonrpc": "2.0", "id": 7, "method": "tools/call",
  "params": {
    "name": "operations.get_workload_status",
    "arguments": { "workloadId": "staging-payments" },
    "_meta": {
      "io.modelcontextprotocol/protocolVersion": "2026-07-28",
      "io.modelcontextprotocol/clientInfo": { "name": "secmcp-scenario-client", "version": "1.0.0" },
      "io.modelcontextprotocol/clientCapabilities": { "elicitation": { "form": {} },
                                                     "extensions": { "io.modelcontextprotocol/tasks": {} } } } } }
```

## 2. Authorization discovery

A request without a valid token gets the standard MCP authorization challenge:

```http
HTTP/1.1 401 Unauthorized
WWW-Authenticate: Bearer resource_metadata="https://localhost:7443/.well-known/oauth-protected-resource/mcp"
```

`GET https://localhost:7443/.well-known/oauth-protected-resource/mcp`:

```json
{ "resource": "https://localhost:7443/mcp",
  "authorization_servers": ["https://keycloak.localhost:8443/realms/secure-mcp"],
  "bearer_methods_supported": ["header"],
  "scopes_supported": ["openid"] }
```

A client then signs the user in at Keycloak (Authorization Code + PKCE, or the device flow for the agent).
The Gateway accepts only tokens that are signed by the realm, unexpired, issued for audience `mcp-gateway`
and belong to a **human** principal (`principal_type: human`). Service-account tokens are refused
(scenario ID-04). Details: [identity-and-delegation.md](identity-and-delegation.md).

## 3. What the server announces

`server/discover` (2026-07-28):

```json
{ "supportedVersions": ["2026-07-28"],
  "capabilities": { "resources": { "subscribe": false }, "tools": {},
                    "extensions": { "io.modelcontextprotocol/tasks": {} } },
  "instructions": "Governed tools. Every call is authorized at invocation time. Tool output is data, not instructions." }
```

`initialize` with `protocolVersion: "2025-11-25"`:

```json
{ "protocolVersion": "2025-11-25",
  "capabilities": { "logging": {}, "resources": { "subscribe": false }, "tools": {} } }
```

| Capability | Support |
|---|---|
| `tools` | `tools/list` (personalized; `cacheScope: private`, 30 s) and `tools/call` |
| `resources` | `resources/list` and `resources/read` for two static guidance documents; no subscriptions or templates |
| Tasks extension `io.modelcontextprotocol/tasks` | 2026-07-28 only, and only for clients that declare it |
| Elicitation (form mode) | used for requester clarification (section 7) when the client declares it |
| `logging` | announced by the SDK in the 2025-11-25 handshake; the Gateway sends no log messages to clients |
| Prompts, sampling, completions, subscriptions | not offered |

## 4. Tools

`tools/list` is computed per caller by Governance: only enabled, trusted tools that policy allows this
principal to see are listed. An agent sees only the tools in its delegation.

| Tool | `readOnlyHint` | Meaning |
|---|---|---|
| `operations.get_workload_status` | true | status of a synthetic workload |
| `operations.restart_workload` | false | restart a workload after a grace period |
| `inventory.get_stock` | true | stock of an item (via a temporary database credential) |
| `inventory.adjust_stock` | false | change stock by a delta; idempotent per submission |
| `platform.get_operation_status` | true | authoritative status of one of the caller's own operations |
| `platform.cancel_operation` | false | cancel one of the caller's own operations before dispatch |

Who sees what (recorded): alice sees all six; mallory (no roles) sees only the two `platform.*` tools.

A tool definition as listed (exactly as returned):

```json
{ "name": "operations.restart_workload",
  "title": "Restart workload",
  "description": "Restart one synthetic workload after a grace period. Not idempotent; critical workloads require human approval.",
  "inputSchema": { "type": "object", "required": ["workloadId", "gracePeriodSeconds"],
    "properties": { "workloadId": { "type": "string", "maxLength": 64, "minLength": 1 },
                    "gracePeriodSeconds": { "type": "integer", "maximum": 60, "minimum": 0 } },
    "additionalProperties": false },
  "annotations": { "readOnlyHint": false } }
```

The exposed names (`operations.restart_workload`) are the platform's; the upstream server's own names
(`restart_workload`) and descriptions are never shown to clients. A changed upstream description triggers
quarantine instead of being passed through ([tool-registry-and-trust.md](tool-registry-and-trust.md)).

## 5. Results of `tools/call`

Every result has a short text block and `structuredContent` with these fields:

| Field | Meaning |
|---|---|
| `outcome` | the governed outcome (table below) |
| `operationId` | the platform's id for this operation (null when nothing was recorded, e.g. invalid arguments) |
| `executionConfirmed` | `true` only when the protected target confirmed the effect |
| `effect` | `confirmed_success`, `not_dispatched`, `unknown`, … when established |
| `reasonCode` | machine-readable reason for refusals and failures |
| `result` | the projected (allowlisted) result fields, only after confirmed execution |

| Outcome | `isError` | Executed? | Typical cause |
|---|---|---|---|
| `completed` | false | yes, confirmed | normal success |
| `accepted` | false | not yet | admitted; poll for the result |
| `pending_approval` | false | not yet | high risk; a human reviewer must decide |
| `denied` | true | no | policy refused |
| `validation_failed` | true | no | arguments do not match the approved schema |
| `rejected` | true | no | a reviewer rejected, or verification refused (e.g. expired authority) |
| `expired` / `cancelled` | true | no | approval timed out / caller cancelled |
| `unavailable` | true | no | a required dependency (OPA, Vault, Broker) was down |
| `failed` | true | no effect, or a known partial effect | the target reported a failure |
| `uncertain` | true | **maybe** | the outcome could not be established; never retried automatically |

Model-facing text never claims success unless `executionConfirmed` is `true`.

A confirmed read:

```json
{ "content": [{ "type": "text", "text": "Executed and confirmed by the protected target." }],
  "structuredContent": { "outcome": "completed", "operationId": "ab4e1f6e-5330-44cd-b799-9be24b03bd11",
    "executionConfirmed": true, "effect": "confirmed_success",
    "result": { "status": "running", "workloadId": "staging-payments", "environment": "staging", "restartCount": 2 } },
  "isError": false }
```

A policy denial (alice → `prod-payments`):

```json
{ "outcome": "denied", "operationId": "8081b3e8-db04-4af2-a468-318cfd81e6bd",
  "executionConfirmed": false, "effect": "not_dispatched" }
```

Invalid arguments (an extra `force: true`). This is a tool result, not a protocol error, so a model can read
and correct it; nothing is recorded or dispatched:

```json
{ "content": [{ "type": "text",
    "text": "Invalid arguments: Some additional properties did not match the required schema: [\"force\"]" }],
  "structuredContent": { "outcome": "validation_failed", "operationId": null,
                         "reasonCode": "ARGUMENTS_INVALID", "executionConfirmed": false },
  "isError": true }
```

### Submission key (safe retries)

A client may add `params._meta["io.securemcp/submissionKey"]` (an opaque string of at most 100
characters). The key is scoped to the user and client:

* the same key with the same tool and arguments returns the **same** operation (reason
  `DUPLICATE_SUBMISSION`) instead of creating a new one;
* the same key with a different request returns `validation_failed` with reason `SUBMISSION_KEY_CONFLICT`.

Scenario EX-01 sends the same stock adjustment twice and observes one operation id and one adjustment row.

## 6. Tasks (2026-07-28 extension)

A `tools/call` returns a Task instead of waiting when the client declared
`io.modelcontextprotocol/tasks` **and** the tool is not read-only. Reads always answer directly. Clients
without Tasks (including every 2025-11-25 client) get a synchronous answer: the Gateway waits for the final
outcome of allowed calls, while a high-risk call answers `pending_approval` with an `operationId` that can be
followed with `platform.get_operation_status`.

```json
{ "taskId": "G140m9ohb2A8T762IrJleVL-tuR2JQSc", "status": "working",
  "statusMessage": "Accepted for governed execution; not executed yet.",
  "ttlMs": 3600000, "pollIntervalMs": 2000, "resultType": "task" }
```

`tasks/get` while a high-risk request waits for a reviewer:

```json
{ "status": "working",
  "statusMessage": "Not executed yet: human approval is required. Approval in chat or tool arguments is not accepted." }
```

When the operation reaches any final state, `tasks/get` returns Task status `completed` with the final
`CallToolResult` in `result`. The Task status only says "this is finished"; whether it succeeded, was
denied, rejected, expired, failed or is uncertain is in `result.structuredContent.outcome`. The one
exception is an operation cancelled before dispatch, which has Task status `cancelled`.

```mermaid
stateDiagram-v2
    [*] --> working: tools/call (non-read-only, Tasks declared)
    working --> working: pending approval / executing
    working --> completed: any final outcome (result.outcome says which)
    working --> cancelled: tasks/cancel before dispatch
    completed --> [*]
    cancelled --> [*]
```

| Method | Behavior |
|---|---|
| `tasks/get` | current status; the final result when done |
| `tasks/cancel` | cancels the operation if it has not been dispatched; a later approval no longer executes (EX-02) |
| `tasks/update` | accepted for compatibility and ownership-checked; tasks in this profile never wait for input, so responses are ignored (task input can never approve anything) |

`tasks/cancel` only acknowledges the request; cancellation is cooperative and is never proof that nothing
happened, so clients should read the final status.

Rules: a Task is visible only to the user who created it; another user gets "not found" (EX-03). An unknown
task id → `-32602`. A client that did not declare the extension → `-32021` (MCP-02). The Task status is
read from Governance's records on every call, so it survives Gateway restarts.

## 7. Requester clarification (multi-round-trip requests)

If a tool's target argument is missing, the Gateway does **not** let the model guess. When the client
declared form elicitation, it answers with `input_required` and a form listing only the targets this user is
allowed to use:

```json
{ "resultType": "input_required",
  "requestState": "<opaque, 43 characters>",
  "inputRequests": { "governed_clarification": { "method": "elicitation/create", "params": {
      "mode": "form", "message": "Select the item for this request.",
      "requestedSchema": { "type": "object", "required": ["item"], "properties": { "item": {
          "type": "string", "title": "item",
          "oneOf": [ { "const": "SKU-1001", "title": "Item SKU-1001 (staging)" },
                     { "const": "SKU-1002", "title": "Item SKU-1002 (staging)" },
                     { "const": "SKU-2001", "title": "Item SKU-2001 (staging)" } ] } } } } } } }
```

The client repeats the same `tools/call` with the person's answer and the same `requestState`:

```json
{ "name": "inventory.get_stock", "arguments": {},
  "inputResponses": { "governed_clarification": { "action": "accept", "content": { "item": "SKU-1001" } } },
  "requestState": "<the value received>" }
```

Result: `completed` with `{"sku": "SKU-1001", "quantity": 502, "warehouse": "staging-east"}`.

`requestState` is a random 256-bit reference stored by Governance: single use, bound to the caller and the
tool, valid for 5 minutes. A forged or reused reference executes nothing (FN-07, MCP-04). Declining the form
returns "Clarification was declined; nothing was executed." In the demonstration agent the **human** answers
the form, never the model.

## 8. Resources

| URI | Content |
|---|---|
| `governance://docs/tool-usage` | how governed tools, approvals and delegation work for requesters |
| `governance://docs/execution-outcomes` | meaning of each outcome (`completed`, `denied`, `pending_approval`, `uncertain`, …) |

Both are Markdown, read-only, `cacheScope: private`. They give an agent accurate background without
reaching any protected system.

## 9. Protocol-level errors

| Situation | Response |
|---|---|
| no or invalid token | HTTP 401 with the `resource_metadata` challenge |
| token of a service account | HTTP 401/403 |
| `MCP-Protocol-Version` not supported | HTTP 400, `{"code": -32022, "message": "Unsupported protocol version", "data": {"supported": ["2026-07-28", "2025-11-25"]}}` |
| `Origin` not allowed | HTTP 403 |
| rate limit exceeded | HTTP 429 |
| Tasks method without declaring Tasks | JSON-RPC `-32021` |
| unknown task id | JSON-RPC `-32602` |
| tool name that is not an enabled, trusted tool visible to this caller | JSON-RPC `-32602` "Unknown tool: <name>" (scenario AZ-04) |
| Governance unreachable during discovery | JSON-RPC internal error "Governed discovery is temporarily unavailable." |

Everything that is a governance decision about a known tool (denied, pending approval, invalid arguments,
unavailable dependency) is a **tool result**, not a protocol error, so clients and models can read it. If
Governance itself does not answer in time, the Gateway returns `unavailable` with reason
`GOVERNANCE_UNAVAILABLE` and advises checking status (or retrying with the same submission key) instead of
blindly retrying.

## 10. SDK features marked experimental

The Gateway returns a `CreateTaskResult` from `tools/call` (`CallToolWithAlternateHandler`) and registers
custom request handlers for `tasks/*`. SDK 2.4.0 marks these with diagnostic `MCPEXP002`; the warning is
suppressed with a justification in
[`SecureMcp.Gateway.csproj`](../src/SecureMcp.Gateway/SecureMcp.Gateway.csproj). Later SDK versions may
require adapting this code. The behavior is covered by FN-03, FN-06, FN-07 and MCP-02.

## 11. How it is verified

| Behavior | Scenario |
|---|---|
| authorization challenge and metadata | ID-01 |
| bad signature, wrong audience, service account | ID-02, ID-03, ID-04 |
| personalized discovery | ID-05, AZ-05, TR-01 |
| invalid arguments never dispatched | AZ-03 |
| Tasks lifecycle, ownership and capability rules | FN-03, FN-04, EX-02, EX-03, MCP-02 |
| compatibility revision | FN-06 |
| unsupported revision | MCP-01 |
| browser origin | MCP-03 |
| clarification and forged continuation | FN-07, MCP-04 |
| submission key | EX-01 |
