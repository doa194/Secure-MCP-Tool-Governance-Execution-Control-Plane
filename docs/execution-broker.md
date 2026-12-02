# Execution Broker

The Execution Broker (`src/SecureMcp.Broker`) is the only component that holds downstream credentials and
talks to protected MCP servers. It accepts work only from Governance and verifies every authority
independently before acting. Its state lives in the `execution` and `credential_lifecycle` schemas, owned by
the `broker_owner` role.

## Contract with Governance

| Direction | Endpoint | Purpose |
|---|---|---|
| Governance → Broker | `POST /internal/v1/executions` | submit an authority id (optionally wait for the outcome) |
| Governance → Broker | `GET /internal/v1/executions/{id}`, `/by-authority/{id}` | status |
| Governance → Broker | `POST /internal/v1/executions/{id}/cancel` | request cancellation |
| Governance → Broker | `POST /internal/v1/executions/{id}/reconcile` | establish an uncertain outcome from the target receipt |
| Governance → Broker | `POST /internal/v1/metadata/observe` | observe upstream tool definitions for registry reconciliation |
| Broker → Governance | `/internal/v1/authorities/resolve`, `/consume`, `/commitments` | resolve the bound intent, single admission, per-attempt commitment |

Both directions require a workload token for the recipient's audience and the expected caller (`azp`).
Submitting the same authority or invocation twice returns the existing execution (unique constraints on
both columns) — never a second execution.

## Processing steps

1. **Resolve** the bound intent from Governance (never from the submission).
2. **Verify** intended recipient, digest consistency, expiry, the recovery interlock, the initiator's current
   state in Keycloak (exists, enabled, human), a fresh OPA decision for dispatch, and that High-risk work is
   bound to an approval. Any failure ends in `not_executed` with a `VERIFY_*` or `DEPENDENCY_*` reason.
3. **Acquire a scoped credential** from Vault for the route's trusted credential profile (never from caller
   input). For dynamic database credentials the cleanup obligation is recorded **before** use.
4. **Consume** the authority (single admission) and transition to `admitted`.
5. For each attempt: record a prepared attempt, obtain the **dispatch commitment**, then — guarded by the
   worker's ownership generation — mark the execution `dispatching` durably, and only then call the server.
6. **Classify the effect** from the structured result (`effect: applied | none`), **project** allowlisted
   scalar fields, finish the execution and append Broker audit evidence in the same transaction.
7. **Release** the credential: dynamic leases are revoked; failures stay `pending` for the cleanup worker
   and never change the execution outcome.

## Retry and uncertainty

| Retry safety (from the approved contract) | Attempts | After a lost response |
|---|---|---|
| `repeat_safe` (reads) | up to 2 | another attempt under a new commitment |
| `idempotent_key` (`inventory.adjust_stock`, bound operation key) | up to 2 | another attempt with the same key; the target deduplicates |
| `non_idempotent` (`operations.restart_workload`) | 1 | `outcome_unknown`, never retried automatically |

If a worker finds an execution already in `dispatching` (for example after a crash), it records
`outcome_unknown` (`INTERRUPTED_AFTER_COMMITMENT`) instead of sending again.

### Reconciliation

Protected servers expose receipt tools (`get_operation_receipt`, `get_adjustment_receipt`) keyed by the
invocation id. A platform operator runs:

```powershell
python scripts/manage.py reconcile <invocationId>
```

Governance asks the Broker to query the receipt with a read credential. `applied: true` establishes
`confirmed_success`; `received: false` establishes `confirmed_no_effect`; anything else keeps the
uncertainty. The operation itself is never re-sent. Receipt tools record mutating operations only, so a
reconciled *read* resolves to `confirmed_no_effect` (reads have no effect; the original result was not
delivered).

## Recovery worker

Every 2 seconds the worker claims stranded executions (`preparing`, `admitted`, `dispatching` with an
expired 60 second lease) using `FOR UPDATE SKIP LOCKED`, increments the work generation so a stale worker
can no longer cross the dispatch commitment, and processes them with the rules above. It also retries
pending lease revocations (up to 10 attempts) and refreshes the gauges shown on dashboard D03.

## Upstream connections

* A new MCP client per dispatch, no reconnection, 5 s connect timeout and 15 s call timeout.
* `operations-mcp` speaks MCP 2026-07-28 and receives its API key as a bearer token.
* `inventory-mcp` speaks MCP 2025-11-25 and receives a per-call database login in `X-Target-Credential`;
  it opens a TLS connection to `inventory-db` with that login only.
* Capacity: at most 8 concurrent executions; beyond that, submissions return `DEPENDENCY_BROKER_OVERLOADED`
  without creating work.

## Execution lifecycle

```mermaid
stateDiagram-v2
    [*] --> preparing
    preparing --> not_executed: verification / dependency failure
    preparing --> admitted: authority consumed
    admitted --> not_executed: commitment rejected / cancelled
    admitted --> dispatching: commitment durable
    dispatching --> completed: effect established
    dispatching --> outcome_unknown: response lost / interrupted
    outcome_unknown --> completed: receipt reconciliation
```
