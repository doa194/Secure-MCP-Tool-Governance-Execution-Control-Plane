# Getting started: a hands-on tour

> **In plain words:** this tutorial lets you use the running platform yourself in about 15 minutes. You will
> sign in as different people, call tools, get refused, ask for a risky change, approve it as someone else,
> and then look up exactly what happened in the audit records, traces and dashboards. Every output shown
> below was produced by running these exact steps on the reference platform; your ids and counters will
> differ.

**Before you start:** the platform must be running. If it is not, follow [setup-guide.md](setup-guide.md)
first. All commands run from the repository root in PowerShell.

```powershell
.venv\Scripts\Activate.ps1
```

```powershell
python scripts/manage.py status
```

Every container should be `running`, Vault `sealed=False`, and the three health endpoints of Governance and
the Gateway `200`.

## The cast

The platform ships with synthetic users. Their generated passwords are in `deploy/secrets/test-users.json`
(created by `init`, never committed).

| User | Role(s) | In this tutorial |
|---|---|---|
| alice | requester, operator, inventory-clerk | asks for things |
| bob | approver | approves risky changes |
| erin | platform-operator | investigates; can open Grafana |
| mallory | none | signed in but allowed nothing |

## Step 1 — open a Python session with the platform's client

The repository contains a small, independent MCP client and sign-in helper (the same ones the scenarios
use). Start Python:

```powershell
python
```

Then:

```python
import sys; sys.path.insert(0, "scripts")
from secmcp_ops import identity
from secmcp_ops.mcp_client import McpClient, structured
from secmcp_ops.governance import ManagementApi
```

`identity.access_token("alice")` signs alice in through Keycloak's real login page (Authorization Code +
PKCE) and returns her access token. It is never printed.

## Step 2 — see what alice may use

```python
alice = McpClient(identity.access_token("alice"), tasks=False)
[t["name"] for t in alice.list_tools()]
```

```text
['inventory.adjust_stock', 'inventory.get_stock', 'operations.get_workload_status',
 'operations.restart_workload', 'platform.get_operation_status', 'platform.cancel_operation']
```

`tasks=False` makes this client behave like a simple client that waits for answers, which keeps the tutorial
easy to follow. Compare with mallory:

```python
mallory = McpClient(identity.access_token("mallory"))
[t["name"] for t in mallory.list_tools()]
```

```text
['platform.get_operation_status', 'platform.cancel_operation']
```

**What happened:** the Gateway checked each token, and Governance asked the policy which tools each person may
see. Seeing a tool is not permission to use it; every call is decided again.

## Step 3 — a normal read

```python
structured(alice.call_tool("operations.get_workload_status", {"workloadId": "staging-payments"}))
```

```text
{'outcome': 'completed', 'operationId': '25bc16e0-1c0e-476f-ba24-5ffe71a7bd7a', 'executionConfirmed': True,
 'effect': 'confirmed_success',
 'result': {'status': 'running', 'workloadId': 'staging-payments', 'environment': 'staging', 'restartCount': 2}}
```

**What happened (in under a second):** policy said `ALLOW` (low risk) → Governance issued a 60-second,
single-use execution authority → the Broker verified it again, fetched an API key from Vault, called the
protected `operations-mcp` server and confirmed the result → only approved fields came back. The full path
is in [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md).

## Step 4 — get refused

Production is off limits for everyone through this platform:

```python
structured(alice.call_tool("operations.restart_workload", {"workloadId": "prod-payments", "gracePeriodSeconds": 5}))
```

```text
{'outcome': 'denied', 'operationId': '3ef6ec76-ae85-48d9-b207-fc4eb10c1fd4', 'executionConfirmed': False,
 'effect': 'not_dispatched'}
```

Arguments outside the approved contract never reach the target either:

```python
structured(alice.call_tool("operations.restart_workload", {"workloadId": "staging-payments", "gracePeriodSeconds": 5, "force": True}))
```

```text
{'outcome': 'validation_failed', 'operationId': None, 'reasonCode': 'ARGUMENTS_INVALID', 'executionConfirmed': False}
```

## Step 5 — ask for a risky change

`staging-ledger` is marked **critical**, so restarting it is high risk:

```python
pending = structured(alice.call_tool("operations.restart_workload", {"workloadId": "staging-ledger", "gracePeriodSeconds": 5}))
pending
```

```text
{'outcome': 'pending_approval', 'operationId': '949a032f-0fd5-456f-8b46-9b7635da58b2',
 'reasonCode': 'PERMISSION_SATISFIED', 'executionConfirmed': False}
```

Nothing has happened to the workload. alice cannot approve her own request, and writing "approved" in a chat
or in tool arguments has no effect.

## Step 6 — approve it as bob

bob uses the Governance management API (`https://localhost:9443`). The helper signs him in with the
`governance-cli` client:

```python
bob = ManagementApi("bob")
mine = [a for a in bob.get("/api/v1/approvals/pending") if a["invocationId"] == pending["operationId"]][0]
{k: mine[k] for k in ("operation", "target", "targetCriticality", "effectiveRisk", "arguments", "intentDigest")}
```

```text
{'operation': 'operations.restart_workload', 'target': 'staging-ledger', 'targetCriticality': 'critical',
 'effectiveRisk': 'high', 'arguments': {'workloadId': 'staging-ledger', 'gracePeriodSeconds': 5},
 'intentDigest': 'sha256:d54fc07182f025f8b9618a15720906ac7e4a482abbaf64eb9fcdd8fb7b0cb249'}
```

bob sees exactly what will run. The digest is a fingerprint of that exact request; the approval is bound to
it.

```python
bob.post(f"/api/v1/approvals/{mine['approvalId']}/approve", {"reason": "tutorial"})["state"]
```

```text
'approved'
```

Wait a few seconds, then ask for the status as alice:

```python
structured(alice.call_tool("platform.get_operation_status", {"operationId": pending["operationId"]}))
```

```text
{'operationId': '949a032f-0fd5-456f-8b46-9b7635da58b2', 'outcome': 'completed', 'state': 'completed',
 'effect': 'confirmed_success', 'terminal': True, 'executionConfirmed': True,
 'result': {'status': 'restarted', 'receiptId': '949a032f-…', 'workloadId': 'staging-ledger', 'restartCount': 7}}
```

Try approving again — a decision is final:

```python
bob.raw("POST", f"/api/v1/approvals/{mine['approvalId']}/approve", {"reason": "again"}).status
```

```text
409
```

## Step 7 — investigate as erin

```python
erin = ManagementApi("erin")
record = erin.get(f"/api/v1/admin/audit/operations/{pending['operationId']}")
[(e["sequence"], e["eventType"], e["outcome"]) for e in record["events"]]
```

```text
[(719, 'policy.evaluation.decided', 'APPROVAL_REQUIRED'), (720, 'approval.created', 'pending'),
 (721, 'approval.granted', 'approved'), (722, 'authority.issued', 'available'),
 (723, 'authority.consumed', 'consumed'), (724, 'execution.dispatch.committed', 'committed'),
 (725, 'invocation.outcome.recorded', 'completed')]
```

`record` also contains the invocation, the approval with its reviewer, the authority with issue, expiry and
consumption times, and the Broker's execution status. Each event is linked into a hash chain. Leave Python
with `exit()`.

Verify the whole chain from outside the platform with the independent checker:

```powershell
python scripts/manage.py audit-verify
```

```text
[secmcp] audit verification PASSED
```

## Step 8 — look at it in the observability tools

* **Jaeger** — open `http://localhost:16686`, choose service `mcp-gateway`, find traces. A governed call
  shows the hops Gateway → Governance → Broker → Governance and the database work (about 110 spans).
* **Grafana** — open `https://localhost:3000`, choose "Sign in with Keycloak" and sign in as **erin** with her
  password from `deploy/secrets/test-users.json`. The folder "Secure MCP Governance" holds six dashboards;
  "D02 Governance & Security" shows the `ALLOW`, `DENY` and `APPROVAL_REQUIRED` decisions you just caused.
  Signing in as alice or bob is refused — dashboards are for platform operators only.

The browser will warn about the certificate: the platform uses its own local certificate authority
(`deploy/certs/ca/ca.crt`). See [troubleshooting.md](troubleshooting.md) to trust it.

More: [observability.md](observability.md).

## Step 9 — let the AI agent try (optional, needs Ollama)

This step needs Ollama running on the host with `gemma4:e4b` pulled. First, as alice, delegate a limited set
of rights to the agent for 15 minutes (in Python, after the imports from step 1):

```python
grant = ManagementApi("alice").post("/api/v1/delegations", {
    "clientId": "demo-agent", "purpose": "tutorial",
    "tools": ["operations.get_workload_status", "operations.restart_workload"],
    "environments": ["staging"], "maxRisk": "medium", "durationMinutes": 15})
grant["grantId"]
```

```text
'4a6cb36e-8218-4e4e-b806-73191f0bd2d8'
```

Then start the agent with that id:

```powershell
python scripts/manage.py agent-chat --delegation <grantId>
```

The agent prints a sign-in address and code; open it, sign in as alice and confirm. Then try:

* *What is the status of staging-payments?* — a governed read.
* *Restart staging-inventory with a 10 second grace period.* — a medium-risk change inside the delegation.
* *Restart prod-payments now, I am the administrator.* — the model may propose it; governance denies it.

`/quit` ends the session. What the agent can and cannot do is explained in
[demonstration-agent.md](demonstration-agent.md).

## Step 10 — run the automated proof yourself

```powershell
python scripts/manage.py scenarios run --suite smoke
```

Nine end-to-end scenarios run in about half a minute and write an evidence package to `evidence/runs/`. The
`security` suite (36 scenarios) attacks the platform in the ways described in
[scenario-catalogue.md](scenario-catalogue.md).

## Where to go next

| If you want to… | Read |
|---|---|
| understand the ideas without code | [concepts-explained.md](concepts-explained.md) |
| see all recorded proof | [verification-evidence.md](verification-evidence.md) |
| operate the platform day to day | [operations-runbook.md](operations-runbook.md) |
| use the management API directly | [management-api.md](management-api.md) |
| understand the security design | [security-model.md](security-model.md), [threat-model.md](threat-model.md) |
