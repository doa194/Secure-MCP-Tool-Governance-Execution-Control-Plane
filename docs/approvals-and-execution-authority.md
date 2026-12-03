# Approvals and execution authority

> **In plain words:** a high-risk action waits until a different person (a reviewer) looks at the *exact*
> request and approves it. Every action — approved or low-risk — then gets a one-time "voucher" (an
> execution authority) that is valid for 60 seconds and can be used exactly once by the Broker.

The surrounding flow is described in [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md).

## 1. When is an approval needed?

When policy returns `APPROVAL_REQUIRED`, which happens for **high** effective risk:

* restarting a workload whose registry criticality is `critical` (for example `staging-ledger`);
* adjusting stock by more than 100 units in either direction.

Low- and medium-risk operations never wait for a human; prohibited operations can never be approved.

## 2. Approval requests

An approval request stores everything the reviewer needs and everything that binds it:

| Field | Meaning |
|---|---|
| `approvalId`, `invocationId` | identifiers |
| `operation`, `target`, `targetEnvironment`, `targetCriticality` | what will happen to which resource |
| `arguments` | the exposed arguments exactly as they will be executed |
| `effectiveRisk`, `contractRevision` | the risk computed by policy and the approved tool contract revision |
| `intentDigest` | SHA-256 fingerprint of the bound intent |
| `requester` | who asked (a reviewer cannot be the requester) |
| `reviewDeadline` | 15 minutes after creation |
| `usableUntil` | 5 minutes after approval |

### Life cycle

```mermaid
stateDiagram-v2
    [*] --> pending
    pending --> approved: eligible reviewer approves
    pending --> rejected: eligible reviewer rejects
    pending --> expired: review deadline passes
    pending --> invalidated: cancellation / restriction / restore
    approved --> expired: not used within 5 minutes
    approved --> invalidated: restore
```

### Reviewer eligibility

A reviewer must, **at the moment of the decision**:

1. hold the `approver` realm role — read live from Keycloak, not only from the token;
2. not be the requester (checked in application code *and* in `review.rego`);
3. be allowed to review the target environment (`staging`) and risk (up to `high`).

If Keycloak or OPA cannot be reached during the decision, the decision is refused (HTTP 503) rather than
accepted.

### Exactly one decision

Decisions use a conditional database update (`… WHERE state = 'pending'`). Two simultaneous approvals
cannot both succeed; a second decision on a decided request returns HTTP 409 (`REVIEW_NOT_PENDING`).

### Reviewer API (role `approver`)

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/v1/approvals/pending` | requests the reviewer may decide |
| GET | `/api/v1/approvals/{approvalId}` | one request with its bound intent |
| POST | `/api/v1/approvals/{approvalId}/approve` | approve; body `{"reason": "..."}` |
| POST | `/api/v1/approvals/{approvalId}/reject` | reject |

A recorded example of a pending request and its approval is in
[verification-evidence.md](verification-evidence.md).

## 3. Execution authority

An execution authority is the permission the Broker needs to run **one** operation.

| Property | Value |
|---|---|
| Intended recipient | `execution-broker` — checked by the Broker and inside the consuming update |
| Lifetime | 60 seconds |
| Bound to | intent digest, policy revision, decision id, approval id (if any), security-gate generation |
| Availability | at most one `available` authority per invocation (partial unique index) |
| States | `available` → `consumed` / `expired` / `invalidated` |

### Issuance

Governance issues an authority while holding the security gate **shared**. It requires:

* the gate is open and its required policy revision equals the decision's revision;
* the recovery interlock is `normal`;
* the invocation is still **applicable** — not cancelled, delegation still active, tool still enabled and
  trusted, contract revision unchanged, and (if an approval exists) approved, unexpired and bound to the
  same intent digest.

### Consumption — one admission

The Broker asks Governance to consume the authority for its execution id and the digest it verified.
Governance re-checks applicability under the gate, then runs:

```sql
UPDATE governance.execution_authorities
   SET state = 'consumed', execution_id = @exec, consumed_at = @now, version = version + 1
 WHERE authority_id = @id AND invocation_id = @inv AND intent_digest = @digest
   AND intended_recipient = @recipient AND state = 'available' AND expires_at > @now
```

The number of affected rows decides: one caller succeeds, every other gets `conflict`. A repeated request
from the **same** execution returns `already_consumed_same_execution` — an idempotent answer for a lost
acknowledgement, never a second admission.

| Consumption result | Meaning |
|---|---|
| `consumed` | admitted |
| `already_consumed_same_execution` | the same execution asked again (safe repeat) |
| `conflict` | another execution already holds it |
| `digest_mismatch` | the Broker verified a different intent |
| `expired` / `invalidated` | no longer usable |
| `blocked` | gate closed, recovery mode, or a caller other than the Broker |
| `not_found` | unknown authority |

### Dispatch commitment — one attempt

Admission is not a standing right to execute. Before **each** attempt the Broker obtains a commitment for
that attempt id; it is ordered against cancellation and restrictions in the same way. A cancellation or
restriction committed before the commitment prevents the attempt.

## 4. Cancellation

`tasks/cancel` (or the `platform.cancel_operation` tool) records cancellation under the security gate
(exclusive lock). From then on the applicability check refuses issuance, consumption and commitment for
that invocation — approving it afterwards cannot lead to execution — and Broker work that has not been
committed is not dispatched. Work that was already dispatched cannot be undone; its outcome is reported
honestly.

## 5. Why replay is impossible

| Replay attempt | Why it fails | Proven by |
|---|---|---|
| approve the same request twice | conditional decision update | AP-03 |
| use an approval for changed arguments | different intent digest → new invocation, new approval | intent unit tests |
| use an approval after cancelling | applicability check | EX-02 |
| consume an authority twice | conditional single consumption | `Concurrent_consumption_admits_exactly_one_execution` |
| re-send after a lost response | same execution id → idempotent answer | `Repeating_the_same_admission_is_idempotent_not_a_second_admission` |
| execute after the tool is disabled | applicability re-check under the gate | `Disabling_the_capability_after_issuance_invalidates_the_authority` |
| use an old approval after restoring a backup | restore invalidates approvals and authorities | RC-01 |
| execute after an outage, long after approval | 60-second authority lifetime | FT-05 |
