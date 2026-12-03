# Execution Broker

> **In plain words:** the Broker is the only component allowed to touch the protected systems. It never
> believes what it is told: for every operation it fetches the facts itself, checks them again, borrows a
> key from Vault for this one job, does the job, gives the key back and reports exactly what happened.

Code: `src/SecureMcp.Broker`. State: the `execution` and `credential_lifecycle` schemas, owned by the
`broker_owner` database role.

## 1. Contract with Governance

| Direction | Endpoint | Purpose |
|---|---|---|
| Governance → Broker | `POST /internal/v1/executions` | submit `{authorityId, invocationId, waitForOutcome}` |
| Governance → Broker | `GET /internal/v1/executions/{id}`, `GET …/by-authority/{id}` | status |
| Governance → Broker | `POST /internal/v1/executions/{id}/cancel` | request cancellation |
| Governance → Broker | `POST /internal/v1/executions/{id}/reconcile` | establish an uncertain outcome from the target receipt |
| Governance → Broker | `POST /internal/v1/metadata/observe` | list upstream tool definitions for registry reconciliation |
| Governance → Broker | `GET /internal/v1/audit/head` | Broker audit chain head |
| Broker → Governance | `/internal/v1/authorities/resolve`, `/consume`, `/commitments` | resolve the bound intent, single admission, per-attempt commitment |

Both directions require a workload token for the receiving service's audience **and** the expected caller
(`azp`). Submitting the same authority or invocation twice returns the existing execution (unique
constraints on both columns) — never a second execution.

## 2. Processing steps

```mermaid
flowchart TD
    S[submission: authority id] --> R[resolve bound intent from Governance]
    R --> V{verify: recipient, digest,<br/>expiry, interlock, current identity,<br/>fresh policy, approval binding}
    V -->|fail| NX[not_executed + reason]
    V -->|ok| C[acquire scoped credential from Vault<br/>record cleanup obligation first]
    C --> A[consume authority: single admission]
    A --> K[dispatch commitment for this attempt]
    K --> D[mark dispatching durably,<br/>then call protected server]
    D --> E[classify effect, project allowlisted fields,<br/>finish + audit in one transaction]
    E --> L[revoke dynamic lease]
```

1. **Resolve** the bound intent from Governance — never use data from the submission.
2. **Verify independently**:
   * intended recipient is `execution-broker`;
   * the resolved intent's digest matches;
   * the authority has not expired;
   * the recovery interlock is `normal`;
   * the initiator still exists, is enabled and is human (Keycloak admin API);
   * a fresh OPA decision with `purpose: dispatch` is not DENY;
   * high-risk work is bound to an approval.
   Any failure ends the execution as `not_executed` with a `VERIFY_*` or `DEPENDENCY_*` reason code.
3. **Acquire a scoped credential** for the route's trusted credential profile (never chosen by the caller).
   For dynamic database credentials the cleanup obligation is written **before** the credential is used.
4. **Consume** the authority — exactly one admission.
5. **Per attempt**: record a prepared attempt, obtain the dispatch commitment, mark the execution
   `dispatching` with a guard on the worker's ownership generation, and only then call the server.
6. **Classify the effect** from the structured result (`effect: applied` or `none`), keep only allowlisted
   scalar fields, and finish the execution with Broker audit evidence in the same transaction.
7. **Release the credential**: dynamic leases are revoked. A failed revocation stays `pending` for the
   cleanup worker and never changes the execution outcome.

## 3. Effect classification

| What the Broker observes | Effect | Lifecycle |
|---|---|---|
| structured result with `effect: applied` or `none` | `confirmed_success` | `completed` |
| tool error with `effect: none` | `confirmed_no_effect` | `completed` |
| protocol rejection before tool logic | `confirmed_no_effect` | `completed` |
| connection failed before sending | `confirmed_no_effect` (`UPSTREAM_UNREACHABLE`) | retried only if retry-safe |
| verification or dependency failure | `not_dispatched` | `not_executed` |
| request sent, answer lost, or missing structured result | `unknown` | `outcome_unknown` |

Governance turns these into governed outcomes: `completed` (with `executionConfirmed: true`), `failed`,
`rejected` / `unavailable` / `cancelled`, or `uncertain`.

## 4. Retries and uncertainty

| Retry safety (from the approved contract) | Attempts | After a lost response |
|---|---|---|
| `repeat_safe` (reads) | up to 2 | a second attempt under a new commitment |
| `idempotent_key` (`inventory.adjust_stock`) | up to 2 | a second attempt with the **same** operation key; the target deduplicates |
| `non_idempotent` (`operations.restart_workload`) | 1 | `outcome_unknown`; never retried automatically |

If a worker finds an execution already `dispatching` (for example after a crash), it records
`outcome_unknown` with reason `INTERRUPTED_AFTER_COMMITMENT` instead of sending again.

## 5. Reconciliation

Protected servers keep **receipts** keyed by the operation key (the invocation id): `get_operation_receipt`
on operations-mcp and `get_adjustment_receipt` on inventory-mcp. A platform operator runs:

```powershell
python scripts/manage.py reconcile <invocationId>
```

Governance asks the Broker to read the receipt with a read credential:

| Receipt | Established effect |
|---|---|
| `applied: true` | `confirmed_success` → outcome `completed` |
| `received: false` | `confirmed_no_effect` → outcome `failed` |
| anything else / unavailable | uncertainty stays |

The operation itself is never re-sent. Receipt tools record mutating operations only, so a reconciled
*read* resolves to `confirmed_no_effect` (a read has no effect; the original result was not delivered).
Scenario FT-01 proves the full path: dropped response → `uncertain` → reconciled `completed` → still one
effect on the target.

## 6. Recovery worker

Every 2 seconds the worker:

* claims stranded executions (`preparing`, `admitted` or `dispatching` with an expired 60-second lease)
  using `FOR UPDATE SKIP LOCKED`, increments the **work generation** so a stale worker can no longer pass the
  dispatch-commitment guard, and processes them with the rules above;
* retries pending lease revocations (at most 10 attempts each);
* refreshes the gauges shown on dashboard D03 (uncertain outcomes, pending cleanup, pending work).

## 7. Upstream connections

| Server | MCP revision | Credential delivery |
|---|---|---|
| `operations-mcp` (`https://operations-mcp:8443/mcp`) | 2026-07-28 | API key as `Authorization: Bearer` |
| `inventory-mcp` (`https://inventory-mcp:8443/mcp`) | 2025-11-25 | per-call database login in `X-Target-Credential` |

* A new MCP client per dispatch, no reconnection, 5-second connect timeout, 15-second call timeout.
* The upstream tool is registered with the client as known (no header-mapped parameters), so no extra
  `tools/list` round trip happens before the call.
* Capacity: at most 8 concurrent executions; a submission beyond that returns
  `DEPENDENCY_BROKER_OVERLOADED` without creating work.

## 8. Execution lifecycle

```mermaid
stateDiagram-v2
    [*] --> preparing
    preparing --> not_executed: verification or dependency failure
    preparing --> admitted: authority consumed
    admitted --> not_executed: commitment rejected or cancelled
    admitted --> dispatching: commitment durable
    dispatching --> completed: effect established
    dispatching --> outcome_unknown: response lost or interrupted
    outcome_unknown --> completed: receipt reconciliation
```

## 9. Broker audit events

`execution.prepared`, `execution.admitted`, `execution.dispatch.committed`, `execution.effect.established`,
`execution.effect.uncertain`, `execution.verification.rejected`, `execution.cancellation.requested` and
reconciliation events are appended to the `broker-audit` chain (see
[audit-and-evidence.md](audit-and-evidence.md)).

## 10. How it is verified

| Behavior | Evidence |
|---|---|
| One effect per approved operation | FN-03, FN-04, FN-05, AI-02 (independent target counters) |
| Lost response → uncertain → reconciled, no duplicate | FT-01 |
| Target error → failed, no effect | FT-02 |
| Vault sealed → not executed | FT-04 |
| Broker down → no late execution | FT-05 |
| Dynamic lease revoked after use | FN-02 |
| Database refuses a second execution per authority | `A_second_execution_for_the_same_authority_is_refused_by_the_database` |
| Broker cannot read Governance tables | `Broker_runtime_role_cannot_read_governance_owned_tables` |
