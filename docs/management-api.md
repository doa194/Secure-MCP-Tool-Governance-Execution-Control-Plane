# Management API reference

> **In plain words:** people who are not calling tools — reviewers, administrators and operators — use a
> separate HTTP API on the Governance service. It is where approvals are decided, tools are enabled or
> quarantined, policy is activated and operations are investigated. AI agents can never use it: it requires
> a human's token from a different client, and every action is checked against that person's role.

Base address: `https://localhost:9443` (host loopback only). Implementation:
[`src/SecureMcp.Governance/Api/ManagementEndpoints.cs`](../src/SecureMcp.Governance/Api/ManagementEndpoints.cs).

## 1. Authentication and roles

Every request needs an access token issued by Keycloak to the **`governance-cli`** client (audience
`governance-api`) for a **human** user. Tokens for the MCP Gateway (audience `mcp-gateway`) are refused here,
and Governance tokens are refused at the Gateway — the two doors do not share credentials.

Each group of endpoints requires one role. Roles are deliberately separate duties:

| Role | Synthetic user | May |
|---|---|---|
| `requester` | alice, carol | create, list and revoke their own delegations |
| `approver` | bob | list and decide approval requests they are eligible for |
| `governance-admin` | dave | manage the tool registry |
| `platform-operator` | erin | activate policy, control the security gate, investigate and reconcile operations |

An administrator is not a reviewer, a reviewer cannot change the registry, and none of these roles lets
anyone execute a tool through this API. On top of the role, handlers apply contextual checks: ownership
(only your own delegations), reviewer eligibility (not your own request, environment covered, roles read
fresh from Keycloak) and the current state of the object.

### Getting a token for a test user

The operator tooling signs a test user in through Keycloak's login page. Keep the token in a variable instead
of printing it:

```powershell
$env:TOKEN = python -c "import sys; sys.path.insert(0,'scripts'); from secmcp_ops import identity; print(identity.access_token('erin','governance-cli'))"
```

```powershell
curl.exe -sS --ssl-no-revoke --cacert deploy/certs/ca/ca.crt -H "Authorization: Bearer $env:TOKEN" https://localhost:9443/api/v1/admin/gate
```

```text
{"state":"open","generation":16,"requiredPolicyRevision":"r-888b5907eeb6","isOpen":true}
```

```powershell
Remove-Item Env:TOKEN
```

`--cacert` trusts the project's local CA; `--ssl-no-revoke` is needed with Windows' built-in `curl.exe`
because a local CA publishes no revocation list. Tokens live 5 minutes.

From Python, `ManagementApi("<user>")` in [`scripts/secmcp_ops/governance.py`](../scripts/secmcp_ops/governance.py)
does the sign-in and calls for you (see the [tutorial](getting-started-tutorial.md)).

## 2. Delegations — role `requester`

A delegation lets an AI agent client act for the user within narrow limits for a short time
([identity-and-delegation.md](identity-and-delegation.md)).

| Method | Path | Body → result |
|---|---|---|
| POST | `/api/v1/delegations` | `{clientId, purpose, tools[], environments[], maxRisk, durationMinutes}` → the grant |
| GET | `/api/v1/delegations` | the caller's own grants |
| POST | `/api/v1/delegations/{grantId}/revoke` | `{reason}` → empty; ordered through the security gate so it wins against in-flight admissions |

Example (recorded):

```json
// POST /api/v1/delegations as alice
{ "clientId": "demo-agent", "purpose": "tutorial",
  "tools": ["operations.get_workload_status", "operations.restart_workload"],
  "environments": ["staging"], "maxRisk": "medium", "durationMinutes": 15 }
```

```json
{ "grantId": "4a6cb36e-8218-4e4e-b806-73191f0bd2d8", "clientId": "demo-agent", "purpose": "tutorial",
  "tools": ["operations.get_workload_status", "operations.restart_workload"], "environments": ["staging"],
  "maxRisk": "medium", "status": "active",
  "issuedAt": "2026-12-02T20:49:09.6255126+00:00", "expiresAt": "2026-12-02T21:04:09.6255126+00:00" }
```

Rules: at most 30 minutes; every tool × environment must be within the caller's own rights (policy
`securemcp/delegation`); agents can never receive production.

## 3. Approvals — role `approver`

| Method | Path | Body → result |
|---|---|---|
| GET | `/api/v1/approvals/pending` | requests this reviewer may decide |
| GET | `/api/v1/approvals/{approvalId}` | one request |
| POST | `/api/v1/approvals/{approvalId}/approve` | `{reason}` → the decided request with `usableUntil` |
| POST | `/api/v1/approvals/{approvalId}/reject` | `{reason}` → the decided request |

A pending request as bob sees it (recorded):

```json
{ "approvalId": "2dad60e4-70bc-4ed9-b89b-f58c5d48c9f5", "invocationId": "949a032f-0fd5-456f-8b46-9b7635da58b2",
  "state": "pending", "operation": "operations.restart_workload",
  "target": "staging-ledger", "targetEnvironment": "staging", "targetCriticality": "critical",
  "arguments": { "workloadId": "staging-ledger", "gracePeriodSeconds": 5 },
  "effectiveRisk": "high", "contractRevision": 1,
  "intentDigest": "sha256:d54fc07182f025f8b9618a15720906ac7e4a482abbaf64eb9fcdd8fb7b0cb249",
  "requesterSubject": "67285186-252a-4afb-a8bd-77132c809e03", "requesterClient": "mcp-test-client",
  "reviewDeadline": "2026-12-02T21:03:40.599405+00:00", "usableUntil": null }
```

The reviewer sees exactly what will run: tool, target with its environment and criticality, arguments, risk,
contract revision and the intent digest the approval is bound to. Deadlines: decide within 15 minutes; an
approval is usable for 5 minutes. A second decision on the same request returns
`409 {"title": "REVIEW_NOT_PENDING"}`. Requesters cannot list or decide approvals (`403`, scenario AP-01).

## 4. Registry — role `governance-admin`

| Method | Path | Body → result |
|---|---|---|
| GET | `/api/v1/admin/registry` | tools with revisions, trust state and enabled flag |
| POST | `/api/v1/admin/registry/provision` | creates missing candidates from the reviewed `registry.json`; reports differences; never overwrites |
| POST | `/api/v1/admin/registry/servers/{serverId}/reconcile` | the Broker observes the upstream server → `matched`, `baselined`, `quarantined`, `unregistered` |
| POST | `/api/v1/admin/registry/tools/{toolId}/enable` · `/disable` | `{reason}` |
| POST | `/api/v1/admin/registry/tools/{toolId}/trust/{action}` | `{revision, reason}`; `action` is `approve`, `reject`, `quarantine`, `restore` or `retire` |

Tool ids: `tool-ops-status`, `tool-ops-restart`, `tool-inv-stock`, `tool-inv-adjust`. Server ids:
`operations-mcp`, `inventory-mcp`. A reconciliation during upstream drift (recorded in TR-01):

```json
{ "matched": ["operations.get_workload_status"], "quarantined": ["operations.restart_workload"],
  "unregistered": ["get_operation_receipt", "delete_workload"] }
```

Trust transitions and what they mean: [tool-registry-and-trust.md](tool-registry-and-trust.md).

## 5. Policy, evidence and recovery — role `platform-operator`

| Method | Path | Body → result |
|---|---|---|
| POST | `/api/v1/admin/policy/releases` | `{revision, artifactDigest, sourceReference}`; a release is immutable |
| POST | `/api/v1/admin/policy/close-gate` | `{reason}`; stops new admissions and dispatch commitments |
| POST | `/api/v1/admin/policy/activate` | `{revision}` → `{outcome: activated \| verification_failed, observedRevision, gateState}` |
| GET | `/api/v1/admin/gate` | `{state, generation, requiredPolicyRevision, isOpen}` |
| GET | `/api/v1/admin/audit/heads` | head sequence and hash of both audit chains |
| GET | `/api/v1/admin/audit/operations/{invocationId}` | full reconstruction of one operation; the access itself is audited |
| POST | `/api/v1/admin/operations/{invocationId}/reconcile` | receipt-based reconciliation of an `uncertain` outcome |

Recorded `GET /api/v1/admin/audit/heads`:

```json
{ "streams": [ { "streamId": "governance-audit", "sequence": 728,
                 "headHash": "sha256:41dbdfb933f9915353644aba327d9f97b289be85880ddbacac902d1a64aa9d70" } ],
  "broker": { "streamId": "broker-audit", "sequence": 494,
              "headHash": "sha256:88854d0295d06e5dd5ce770ca15ca6ac1c3a25daaefe852a652eb1f83a397715" } }
```

The operation reconstruction is shown in [verification-evidence.md](verification-evidence.md#6-a-high-risk-change-waits-for-a-human).
Normally policy activation is done with `python scripts/manage.py policy-activate`, which builds the bundle,
registers the release and activates it in one step ([operations-runbook.md](operations-runbook.md)).

## 6. Errors

Refusals are RFC 9457 problem responses whose `title` is a stable code, for example
`{"title": "REVIEW_NOT_PENDING", "status": 409}`.

| Status | Meaning | Examples |
|---|---|---|
| 400 | invalid request or illegal transition | unknown trust action, `ILLEGAL_TRUST_TRANSITION`, `RELEASE_CONTENT_CONFLICT` |
| 401 | missing or invalid token, wrong audience | a Gateway token |
| 403 | role or contextual check failed | requester listing approvals, self-approval, ineligible reviewer |
| 404 | unknown object, or an object of someone else | another user's delegation |
| 409 | the object is no longer in the required state | deciding an already decided approval |
| 503 | identity or policy could not be checked (fail closed) | Keycloak or OPA unreachable |

Unexpected errors return a generic problem response without internal details.

## 7. Health endpoints

`/health/live`, `/health/ready` and `/health/security` answer on the same port without authentication. They
contain no sensitive data. See [operations-runbook.md](operations-runbook.md#1-health-and-status).
