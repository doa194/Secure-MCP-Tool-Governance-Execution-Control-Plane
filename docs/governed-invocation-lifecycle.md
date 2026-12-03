# Governed invocation lifecycle

> **In plain words:** this page follows one tool call from the moment a client asks for it until the
> protected system has done it (or refused). At every step it says what is checked, what is written down and
> what can stop the call. The running example is a real high-risk restart recorded on the platform: alice asks
> to restart the critical workload `staging-ledger`, bob approves, and the restart happens exactly once.

Component responsibilities are in [architecture.md](architecture.md); wire formats are in
[mcp-protocol-profile.md](mcp-protocol-profile.md).

## 1. The whole path at a glance

```mermaid
sequenceDiagram
    autonumber
    participant C as MCP client (alice)
    participant G as Gateway
    participant GV as Governance
    participant O as OPA
    participant R as Reviewer (bob)
    participant B as Broker
    participant K as Keycloak
    participant V as Vault
    participant T as operations-mcp
    C->>G: tools/call restart_workload(staging-ledger, 5)
    G->>G: token, audience, human principal, rate limit
    G->>GV: POST /internal/v1/invocations (service token + caller evidence)
    GV->>GV: exact argument check, resolve target, bind intent digest
    GV->>O: decision (purpose: invocation)
    O-->>GV: APPROVAL_REQUIRED, risk high, obligation human_approval
    GV-->>G: pending_approval
    G-->>C: Task "working" — not executed yet
    R->>GV: POST /api/v1/approvals/{id}/approve
    GV->>GV: lifecycle worker issues authority (60 s, single use)
    GV->>B: submit execution (authority id)
    B->>GV: resolve authority → bound intent
    B->>K: is alice still enabled and still an operator?
    B->>O: decision (purpose: dispatch)
    B->>V: just-in-time credential
    B->>GV: consume authority (exactly one admission)
    B->>GV: dispatch commitment
    B->>T: restart_workload with scoped credential
    T-->>B: restarted, receipt id, restartCount 6
    B-->>GV: effect confirmed_success, projected result
    C->>G: tasks/get
    G->>GV: operation status
    GV-->>C: completed, executionConfirmed true
```

The recorded timeline of this exact operation (`fdb2c593-002c-4475-9708-509d9de10300`), from the
Governance audit chain:

| Seq | Time (UTC) | Event | Outcome |
|---|---|---|---|
| 696 | 20:33:48.838 | `policy.evaluation.decided` | `APPROVAL_REQUIRED` |
| 697 | 20:33:48.839 | `approval.created` | `pending` |
| 698 | 20:33:49.705 | `approval.granted` | `approved` |
| 699 | 20:33:51.643 | `authority.issued` | `available` (expires 20:34:51.640) |
| 700 | 20:33:52.924 | `authority.consumed` | `consumed` |
| 701 | 20:33:53.008 | `execution.dispatch.committed` | `committed` |
| 702 | 20:33:53.581 | `invocation.outcome.recorded` | `completed` |

The restart counter of `staging-ledger`, read directly inside the protected server, went from **5 to 6**.
The Broker's own steps for the same execution are in the separate `broker-audit` chain.

## 2. Step by step

### Step 1 — the Gateway admits the request

The Gateway is the only door for clients. Before anything else it checks the `Host` and `Origin`
headers, the protocol revision, the per-user rate limit, the token signature, issuer, expiry and audience
(`mcp-gateway`), and that the caller is a human (`principal_type: human`). It then calls Governance with its
**own** service token and passes the caller's verified claims as evidence. The Gateway makes no
authorization decision itself.

*Stops here:* missing or bad token (401), service-account token, wrong revision (400), browser origin (403),
too many requests (429).

### Step 2 — Governance validates and binds the intent

Governance:

1. resolves the exposed tool to its **approved contract revision** (schema, argument mapping, result
   projection, baseline risk, retry safety, credential profile) — only enabled, trusted tools resolve;
2. validates the arguments **exactly**: no extra properties, no type conversion, strict JSON without
   duplicate keys;
3. resolves the target from the **registry** — environment (`staging`) and criticality (`critical`) come
   from reviewed data, never from the caller;
4. if the target argument is missing, asks the person to choose with a form listing only permitted targets
   (requester clarification, see [mcp-protocol-profile.md](mcp-protocol-profile.md#7-requester-clarification-multi-round-trip-requests));
5. builds the **operation intent** — tool, contract digest, route, target, exposed and upstream arguments,
   initiator — and computes its SHA-256 digest over canonical JSON. For this operation:
   `sha256:c45089dbaaf2ece32d9eac5ecb4f35d63a5acc83c4999fa2d4ff70c6570e6ac6`.

Everything that follows is bound to this digest. Changing any security-relevant part of the request changes
the digest (unit test `Any_security_relevant_change_produces_a_different_digest`).

*Stops here:* an unknown or disabled tool (JSON-RPC error `-32602`), `validation_failed` (nothing recorded,
nothing dispatched).

### Step 3 — the policy decides

Governance sends OPA a decision input (purpose `invocation`) with the principal, roles, client, delegation,
tool, target and arguments. OPA answers with decision contract v1: `outcome`, `effective_risk`,
`reason_codes`, `obligations`. Risk can only go **up** from the tool's baseline: a critical target makes a
restart `high`.

| Effective risk | Decision | Next |
|---|---|---|
| low | `ALLOW` | authority issued immediately |
| medium | `ALLOW` + `current_identity_revalidation` | Governance re-checks in Keycloak that the user still exists and is enabled, then issues the authority |
| high | `APPROVAL_REQUIRED` + `human_approval` | approval request created; nothing runs until an eligible reviewer approves |
| prohibited or not entitled | `DENY` | terminal: `denied`, `not_dispatched` |

Anything that does not follow the contract (unknown outcome, unsupported obligation, `high` together with
`ALLOW`) is a technical failure, never an allow. Details:
[authorization-and-policy.md](authorization-and-policy.md).

*Stops here:* `denied`; `unavailable` if OPA cannot be reached (fail closed, scenario FT-03).

### Step 4 — a human approves (high risk only)

The approval request stores the exact intent and digest. bob, listing pending approvals, sees the tool, the
target, its environment and criticality, the arguments, the risk, the digest, the requester and the deadline
(the full recorded view is in [verification-evidence.md](verification-evidence.md#6-a-high-risk-change-waits-for-a-human)).

* Eligible reviewers: role `approver`, **not** the requester, roles read fresh from Keycloak, confirmed by the
  policy's review rule.
* Review deadline: 15 minutes. After approval the decision is usable for 5 minutes.
* A decision is final: approving twice returns HTTP 409 `REVIEW_NOT_PENDING`.
* Saying "approved" in chat or in tool arguments does nothing; the only way is the management API.

Details: [approvals-and-execution-authority.md](approvals-and-execution-authority.md).

*Stops here:* `rejected` (reviewer rejects), `expired` (nobody decides in time), `cancelled` (requester
cancels first).

### Step 5 — Governance issues a single-use execution authority

Governance's lifecycle worker issues an **execution authority**: intended recipient `execution-broker`, the
bound intent digest, policy revision (`r-888b5907eeb6`), decision id, approval id, and a **60-second**
lifetime. At most one authority per invocation can be available. Issuance takes the security gate in shared
mode and re-checks that the delegation is still active, the tool still enabled and trusted, the contract
revision unchanged and the approval still valid.

In the example the authority was issued at 20:33:51.640 and consumed 1.3 seconds later.

### Step 6 — the Broker verifies everything again

The Broker trusts nothing it is handed. It fetches the bound intent from Governance
(`authorities/resolve`) and checks:

| Check | Why |
|---|---|
| intended recipient is the Broker; digest matches | an authority for one intent cannot carry another |
| not expired; recovery interlock is `normal` | stale or restored state never executes |
| the initiator is still enabled and still holds the role (Keycloak admin API) | a user disabled after the decision cannot execute |
| a fresh policy decision with purpose `dispatch` | a policy change since the decision is honored |
| approval binding (high risk) | the approval is for exactly this intent |

Then it obtains a **just-in-time credential** from Vault (a static API key for the operations server, or a
temporary database user for inventory reads), records any cleanup obligation, **consumes** the authority
(a database operation that admits exactly one execution even under concurrency) and records a **dispatch
commitment** for this exact attempt. Only after the commitment is durable does it call the protected
server. Details: [execution-broker.md](execution-broker.md).

*Stops here:* `rejected` (verification failed, e.g. `VERIFY_AUTHORITY_EXPIRED`), `unavailable` (Vault
sealed, Keycloak or OPA unreachable), `cancelled`.

### Step 7 — the protected server acts and the effect is classified

The protected server validates the Broker's credential and performs the action. The Broker classifies the
effect from what it observed:

| Observation | Effect | Governed outcome |
|---|---|---|
| target reports the action applied | `confirmed_success` | `completed`, `executionConfirmed: true` |
| target reports an error before acting | `confirmed_no_effect` / `confirmed_failure` | `failed` |
| refused before anything was sent | `not_dispatched` | `rejected`, `unavailable` or `cancelled` |
| sent, but the answer was lost | `unknown` | `uncertain` — never retried automatically |

Only allowlisted scalar result fields are passed back (`status`, `workloadId`, `restartCount`, `receiptId`
here); any other field the server returns (such as `internalEndpoint`) is dropped. Temporary database
credentials are revoked right after use.

### Step 8 — the client learns the outcome

Governance records the final outcome together with its audit event in one transaction. A Task-capable
client polls `tasks/get`; the Gateway reads the status from Governance each time, so the answer is
authoritative and survives Gateway restarts. The final result is:

```json
{ "outcome": "completed", "operationId": "fdb2c593-002c-4475-9708-509d9de10300", "executionConfirmed": true,
  "effect": "confirmed_success",
  "result": { "status": "restarted", "receiptId": "fdb2c593-…", "workloadId": "staging-ledger", "restartCount": 6 } }
```

## 3. States of an invocation

```mermaid
stateDiagram-v2
    [*] --> denied: DENY
    [*] --> pending_approval: APPROVAL_REQUIRED
    [*] --> authorized: ALLOW
    pending_approval --> authorized: approved
    pending_approval --> rejected: reviewer rejects
    pending_approval --> expired: no decision in time
    pending_approval --> cancelled: requester cancels
    authorized --> dispatched: Broker admitted (authority consumed)
    authorized --> rejected: verification failed / authority expired
    authorized --> cancelled: cancelled before dispatch
    dispatched --> completed: effect confirmed
    dispatched --> failed: target reported failure
    dispatched --> uncertain: response lost
    uncertain --> completed: reconciled from receipt
    uncertain --> failed: reconciled from receipt
    denied --> [*]
    completed --> [*]
    failed --> [*]
```

| State | Meaning |
|---|---|
| `pending_approval` | waiting for an eligible reviewer |
| `authorized` | authority issued, not yet admitted by the Broker |
| `dispatched` | admitted by the Broker; outcome not yet known |
| `completed` | effect confirmed by the target |
| `failed`, `cancelled`, `denied`, `rejected`, `expired` | final, without a confirmed effect |
| `uncertain` | the effect may or may not have happened; waits for reconciliation |

Established outcomes are never overwritten. `uncertain` is the only state that can still change, and only
through **reconciliation**: a platform operator (`erin`) asks the Broker to read the target's receipt for this
operation (`POST /api/v1/admin/operations/{id}/reconcile`). The operation is never re-executed (scenario
FT-01, integration test `An_uncertain_outcome_can_be_established_by_reconciliation`).

## 4. What is recorded where

| Record | Owner | Contains |
|---|---|---|
| invocation | Governance | tool, contract revision, target, intent and digest, initiator, client, delegation, state, outcome, effect |
| policy decision | Governance (audit) | outcome, risk, reason codes, obligations, policy revision |
| approval | Governance | bound intent and digest, requester, reviewer, decision, deadlines |
| execution authority | Governance | recipient, digest, policy revision, decision and approval ids, issue / expiry / consumption times |
| dispatch commitment | Governance | the exact attempt the Broker is allowed to send |
| execution and attempts | Broker | lifecycle, effect, projected result, credential cleanup status |
| audit events | both, in separate hash chains | every transition above, without secrets or payloads |

An operator can reconstruct the whole operation with
`GET /api/v1/admin/audit/operations/{invocationId}` (role `platform-operator`); see
[audit-and-evidence.md](audit-and-evidence.md).

## 5. Variations of the path

| Situation | Difference |
|---|---|
| low-risk read | no approval, no Task; the answer returns directly (about 0.4 s median, see [performance.md](performance.md)) |
| medium-risk change, Task-capable client | Task returned in about 70 ms; result confirmed after about 3 s |
| client without Tasks (or 2025-11-25) | the call waits for the final outcome and answers directly; a high-risk call answers `pending_approval` with an operation id, followed with `platform.get_operation_status` |
| AI agent | the token belongs to the human; the call must also fit an active **delegation** (tools, environments, maximum risk); agents never reach production ([identity-and-delegation.md](identity-and-delegation.md)) |
| inventory read | the Broker gets a temporary database user from Vault and revokes it afterwards |
| repeated submission key | returns the existing operation instead of creating a new one |
| platform in recovery mode | no authority is issued or consumed until an operator completes recovery ([backup-and-recovery.md](backup-and-recovery.md)) |
