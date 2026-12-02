# Governed invocation lifecycle

This document follows one tool call from the client to the protected server and back. It names the
states, the checks and the records created at each step. Component responsibilities are described in
[architecture.md](architecture.md).

## 1. Discovery

`tools/list` reaches the Gateway, which asks Governance for the caller's **personalized** catalog.
Governance lists only tools whose revision is `trusted`, whose server is enrolled and which are enabled,
then asks OPA (`securemcp/discovery/visible`) which of them the caller may see: a role must grant the tool
and, for agent clients, an active delegation must cover it. The result is marked private with a 30 second
time-to-live. Listing a tool is **not** permission to call it.

## 2. Invocation and intent binding

```mermaid
sequenceDiagram
    participant C as Client
    participant G as Gateway
    participant GV as Governance
    participant O as OPA
    participant B as Broker
    participant V as Vault
    participant T as Protected server
    C->>G: tools/call (user token)
    G->>GV: invocation (workload token + subject evidence)
    GV->>GV: validate arguments against approved contract,<br/>resolve target, bind immutable intent (digest)
    GV->>O: decision (role, delegation, target, risk, arguments)
    O-->>GV: ALLOW / DENY / APPROVAL_REQUIRED + obligations
    alt APPROVAL_REQUIRED
        GV-->>G: pending_approval (Task for modern clients)
        Note over GV: reviewer approves via management API
    end
    GV->>GV: current-identity re-check, issue authority (60 s, single use)
    GV->>B: submit authority id
    B->>GV: resolve bound intent
    B->>B: verify recipient, digest, expiry, interlock
    B->>O: re-evaluate policy for dispatch
    B->>V: just-in-time scoped credential
    B->>GV: consume authority (single admission)
    B->>GV: dispatch commitment for this attempt
    B->>T: tools/call with scoped credential
    T-->>B: structured result + effect
    B->>V: revoke dynamic lease
    B-->>GV: execution status (effect, projected result)
    GV-->>G: governed outcome
    G-->>C: result / task status
```

When the call arrives, Governance:

1. checks the caller (human subject evidence, client registration, delegation reference for agents);
2. resolves the exposed tool to its **approved contract revision** (schema, argument mapping, result
   projection, risk baseline, retry safety, credential profile);
3. validates arguments **exactly** (no extra properties, no type coercion, strict JSON without duplicate keys);
4. resolves the target resource (environment and criticality come from the registry, never from the caller).
   If the target argument is missing and the client supports it, Governance asks for it with a **requester
   clarification** (MRTR): an `input_required` result listing only the targets the caller may use;
5. builds the **operation intent** (tool, contract digest, route, target, exposed and upstream arguments,
   initiator) and its SHA-256 digest over canonical JSON. Everything later is bound to this digest.

## 3. Policy decision and risk

OPA returns decision contract v1: `outcome`, `effective_risk`, `reason_codes`, `obligations`. Risk only goes
up from the tool's baseline (critical target or large stock delta → `high`). Governance interprets the
result fail-closed: an unknown outcome, an unsupported obligation or an inconsistent pair (for example
`high` + `ALLOW`) is a technical failure, never an allow. Details: [authorization-and-policy.md](authorization-and-policy.md).

| Effective risk | Outcome | What happens next |
|---|---|---|
| low | ALLOW | authority issued immediately |
| medium | ALLOW + `current_identity_revalidation` | the user is re-checked in Keycloak, then authority issued |
| high | APPROVAL_REQUIRED + `human_approval` | approval request created; nothing runs until an eligible reviewer approves |
| prohibited / not permitted | DENY | terminal, nothing dispatched |

## 4. Approval (High risk only)

The approval request stores the exact intent digest the reviewer sees. An eligible reviewer (role
`approver`, not the requester, current roles from Keycloak, OPA `securemcp/review/decision`) approves or
rejects through the management API. An approval is usable for 5 minutes and must be decided within 15.
Details: [approvals-and-execution-authority.md](approvals-and-execution-authority.md).

## 5. Execution authority

Governance issues an **execution authority**: intended recipient `execution-broker`, bound intent digest,
policy revision, decision id and approval id, 60 second lifetime. At most one authority per invocation can
be available. Issuance takes the security gate (shared) and re-checks applicability: delegation still
active, tool still enabled and trusted, contract revision unchanged, approval still valid.

## 6. Broker verification and dispatch

The Broker never trusts the submission. It resolves the intent from Governance and verifies the intended
recipient, the digest, the expiry, the recovery interlock, the initiator's current state in Keycloak, a
fresh OPA decision and the approval binding. Only then does it obtain a **just-in-time credential** from
Vault, record the cleanup obligation for dynamic leases, **consume** the authority (one admission only)
and obtain a **dispatch commitment** for the exact attempt. The call to the protected server happens after
the commitment is durable. Details: [execution-broker.md](execution-broker.md).

## 7. Effect classification and result

| Observation | Effect | Governed outcome |
|---|---|---|
| target reports `applied` / `none` | `confirmed_success` | `completed`, `executionConfirmed: true` |
| target error, no effect | `confirmed_no_effect` / `confirmed_failure` | `failed` |
| rejected before sending | `not_dispatched` | `rejected`, `unavailable` or `cancelled` |
| response lost after sending | `unknown` | `uncertain`, never retried for non-idempotent tools |

Only allowlisted scalar result fields leave the Broker and Governance (for example the protected server's
`internalEndpoint` field is dropped). Dynamic database credentials are revoked right after use.

## 8. Tasks and status

Clients that declare the MCP Tasks extension receive a task handle for mutating tools and poll
`tasks/get`; read-only tools and older clients get a synchronous answer (or `accepted` with an operation
id). Tasks belong to their creator; another user gets "not found". `tasks/cancel` cancels work that has not
been dispatched. An `uncertain` operation can later be **reconciled** from the target's receipt by a
platform operator; it is never replayed. See [mcp-protocol-profile.md](mcp-protocol-profile.md).

## Invocation states

| State | Meaning |
|---|---|
| `pending_approval` | waiting for an eligible reviewer |
| `authorized` | authority issued, not yet admitted by the Broker |
| `dispatched` | admitted by the Broker; outcome pending |
| `completed` | effect established by the target |
| `failed` / `cancelled` / `denied` / `rejected` / `expired` | terminal without a confirmed effect |
| `uncertain` | the effect may or may not have happened; awaiting reconciliation |

Established outcomes (`completed`, `failed`, `cancelled`) are never overwritten; `uncertain` can move to an
established outcome only through receipt-based reconciliation.
