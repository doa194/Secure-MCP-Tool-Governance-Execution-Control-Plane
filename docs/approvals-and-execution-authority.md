# Approvals and execution authority

High-risk operations need a human decision, and every operation — approved or not — needs a single-use
**execution authority** before the Broker will run it. This page describes both and the rules that prevent
replay. The surrounding flow is in [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md).

## Approval requests

An approval request is created when policy returns `APPROVAL_REQUIRED`. It stores:

* the exact intent digest (tool, contract revision, target, exposed and upstream arguments, initiator);
* the requester, effective risk and target environment/criticality shown to the reviewer;
* a review deadline (15 minutes) and, once approved, a usability window (5 minutes).

| State | Meaning |
|---|---|
| `pending` | waiting for a reviewer |
| `approved` | approved; usable until `usableUntil` |
| `rejected` | refused by a reviewer; the operation never runs |
| `expired` | not decided in time, or not used in time |
| `invalidated` | made unusable by cancellation, a restrictive change or a restore |

### Reviewer eligibility

A reviewer must, **at decision time**:

* hold the `approver` realm role (read from Keycloak, not from the token alone);
* not be the requester (self-approval is refused in application code and in `review.rego`);
* be allowed to review the target environment and risk (staging, up to High).

Decisions use a conditional update, so two simultaneous decisions cannot both succeed; a second decision
returns an error (scenario AP-03).

### Reviewer API (role `approver`)

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/v1/approvals/pending` | requests the reviewer may decide |
| GET | `/api/v1/approvals/{approvalId}` | one request with its bound intent |
| POST | `/api/v1/approvals/{approvalId}/approve` | approve (`{"reason": "..."}`) |
| POST | `/api/v1/approvals/{approvalId}/reject` | reject |

## Execution authority

| Property | Value |
|---|---|
| Intended recipient | `execution-broker` (checked by the Broker and in the conditional update) |
| Lifetime | 60 seconds |
| Binding | intent digest, policy revision, decision id, approval id (if any), security generation |
| Availability | at most one `available` authority per invocation (partial unique index) |
| States | `available` → `consumed` / `expired` / `invalidated` |

### Issuance

Under the security gate (shared lock), Governance verifies the gate is open with the required policy
revision, the recovery interlock is normal, and the invocation is still applicable: not cancelled,
delegation active, tool enabled and trusted, contract revision unchanged, approval approved, unexpired and
bound to the same digest.

### Consumption (one admission)

The Broker asks Governance to consume the authority for its execution id and verified digest. Governance
re-checks applicability under the gate and then performs a conditional update
(`state = 'available' AND expires_at > now AND digest = ... AND recipient = ...`). Exactly one caller can
succeed; a repeated request for the **same** execution returns `AlreadyConsumedBySameExecution` (lost
acknowledgement), any other gets `Conflict`. Integration tests run eight concurrent consumers against
PostgreSQL to prove this.

### Dispatch commitment (per attempt)

Admission alone is not a standing right to execute. Before each attempt the Broker obtains a
**dispatch commitment** for that attempt id, again ordered against restrictive changes and cancellation.
A cancellation or restriction committed before the commitment prevents the attempt.

## Cancellation

`tasks/cancel` (or `platform.cancel_operation`) records cancellation under the security gate (exclusive
lock). From then on the applicability check refuses issuance, consumption and dispatch commitment for that
invocation, so approving it afterwards cannot lead to execution, and a Broker execution that has not been
committed is not dispatched (scenario EX-02). Work already dispatched cannot be undone; its outcome is
reported honestly.

## What makes replay impossible

| Replay attempt | Why it fails |
|---|---|
| Approve the same request twice | conditional decision update; second decision refused |
| Use an approval for changed arguments | different intent digest; new invocation needs new approval |
| Re-submit an authority | single available authority; conditional single consumption |
| Re-send after a lost response | same execution id → idempotent answer; never a second admission |
| Use an approval after a restore | restore invalidates pending approvals and removes usability of approved ones (RC-01) |
