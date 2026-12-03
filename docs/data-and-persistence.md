# Data and persistence

> **In plain words:** all decisions and executions are stored in PostgreSQL. Governance and the Broker own
> separate parts of the database and cannot touch each other's data. Every important change is written
> together with its audit record in one transaction, so the record exists exactly when the change does.

## 1. Databases

| Instance | Database | Owner of objects | Used by |
|---|---|---|---|
| `postgres` | `mcp_governance` | `governance_owner` (schemas `governance`, `registry`, `policy`, `delegation`, `approval`) and `broker_owner` (schemas `execution`, `credential_lifecycle`) | Governance, Broker |
| `postgres` | `keycloak` | `keycloak` | Keycloak only |
| `inventory-db` | `inventory` | `postgres` (synthetic target) | inventory-mcp (Vault-issued logins), Vault |

Both instances accept only TLS connections (`hostssl` lines in `pg_hba.conf`) with SCRAM-SHA-256 passwords.
Applications connect with `SslMode=VerifyFull` against the project CA and disable GSS encryption
negotiation (not used).

## 2. Roles and grants

| Role | Login | Purpose |
|---|---|---|
| `governance_owner`, `broker_owner` | no | own every object of their schemas |
| `governance_migrator`, `broker_migrator` | yes | run migrations **as** their owner role (`-c role=…_owner`) |
| `governance_runtime`, `broker_runtime` | yes | runtime data access only, granted per table and partly per column |
| `evidence_reader` | yes | read-only access to the audit tables (operator verification) |
| `keycloak` | yes | Keycloak's private database |

Roles and databases are created on first start by
[`deploy/config/postgres/init/00-roles.sh`](../deploy/config/postgres/init/00-roles.sh) from secret files.
Grants are created by the owner-scoped migrations. Highlights:

* runtime roles have **no** `INSERT`, `UPDATE`, `DELETE` or `TRUNCATE` on audit tables; they append through
  `SECURITY DEFINER` functions;
* some updates are column-level only (for example the runtime may change a tool revision's trust state but
  not its schema);
* the Broker's runtime role cannot read any Governance table, and vice versa.

## 3. Migrations

| Owner | Migrations |
|---|---|
| Governance | `20261202101521_InitialGovernance` (tables), `20261202101600_SecurityObjects` (security gate seed, audit head seed, audit functions, revocations and grants) |
| Broker | `20261202102354_InitialBroker` (tables), `20261202110000_BrokerSecurityObjects` (audit functions and grants) |

```powershell
python scripts/manage.py migrate
```

runs both owners' migrations in one-shot containers (`governance-migrate`, `broker-migrate`, Compose
profile `ops`). Services never migrate on startup.

## 4. Main tables

### Governance

| Table | Purpose | Notable constraints |
|---|---|---|
| `registry.servers`, `tools`, `tool_revisions`, `tool_observations`, `trust_transitions`, `resources`, `clients`, `credential_profiles` | registry and trust | trust state check constraint |
| `delegation.grants` | user-to-agent delegations | status check constraint |
| `policy.releases`, `policy.activations`, `policy.security_gate`, `policy.decisions` | policy releases, verification, the gate, decision records | |
| `approval.requests`, `approval.decisions` | human review | state check constraint |
| `governance.invocations` | one row per governed call, with the bound intent and digest | |
| `governance.execution_authorities` | single-use authorities | partial unique indexes: one `available` and one `consumed` per invocation; state check constraint |
| `governance.dispatch_commitments` | per-attempt commitments | |
| `governance.interactions` | requester clarification references | |
| `governance.audit_events`, `governance.audit_heads` | Governance audit chain | |

### Broker

| Table | Purpose | Notable constraints |
|---|---|---|
| `execution.executions` | one row per execution | unique `authority_id` and `invocation_id`; lifecycle check constraint; optimistic `version` column |
| `execution.attempts` | prepared, committed and responded attempts | |
| `execution.transitions` | lifecycle history | |
| `execution.audit_events`, `execution.audit_heads` | Broker audit chain | |
| `credential_lifecycle.leases` | dynamic credential cleanup obligations | |

## 5. Transaction patterns

| Pattern | Where | Why |
|---|---|---|
| **State change + evidence in one transaction** | every audited transition | evidence exists exactly when the change committed (`Rolling_back_a_transition_also_discards_its_evidence`) |
| **Conditional update decides** | authority consumption, approval decisions, dispatch ownership | `UPDATE … WHERE <expected state>`; the affected-row count is the answer |
| **Optimistic concurrency** | Broker executions | a stale copy cannot overwrite newer state; the row is reloaded before finishing |
| **Work claiming** | Governance lifecycle worker, Broker recovery worker | `FOR UPDATE SKIP LOCKED` plus a work generation per claim |
| **No network calls inside transactions** | everywhere | short locks; no partial commits waiting on remote services |
| **Only real transitions are recorded** | invocation outcomes | an unchanged state is not re-recorded; established outcomes are never overwritten (`OutcomeRecordingTests`) |

## 6. The security gate

`policy.security_gate` holds one row (`platform`): `state` (`open` / `closed`), `required_policy_revision`
and a `generation` counter. It works as a reader/writer lock:

```mermaid
sequenceDiagram
    participant R as Restriction (e.g. disable tool)
    participant G as security_gate row
    participant A as Admission (consume authority)
    R->>G: SELECT … FOR UPDATE (exclusive)
    A->>G: SELECT … FOR SHARE (waits)
    R->>R: disable tool, generation + 1
    R-->>G: COMMIT (lock released)
    G-->>A: lock granted
    A->>A: applicability check sees the disabled tool
    A-->>A: result: invalidated
```

* Restrictive changes — delegation revocation, tool disable / quarantine / reject / retire, gate state
  changes, operation cancellation, invalidation after an unreachable Broker — lock it **exclusively** and
  advance the generation.
* Authority issuance, consumption and dispatch commitment lock it **shared**: they run concurrently with
  each other but never alongside a restriction.

The integration test `An_admission_waits_for_an_in_flight_restriction_and_then_honours_it` proves the order.

## 7. Recovery interlock

`deploy/.operator/interlock/state.json` (`{"mode": "normal" | "recovery", "epoch": …}`) is stored **outside**
the database volume and mounted read-only into Governance and the Broker (cached for 2 seconds). A missing
or malformed file means "blocked". A restore cannot roll it back. See
[backup-and-recovery.md](backup-and-recovery.md).

## 8. Retention

Audit events, decisions, invocations and executions are kept; there is no automatic deletion in this
deployment. The lifecycle worker marks expired clarification interactions, approvals, authorities and
delegations as expired but does not delete them.

## 9. How it is verified

All persistence guarantees are tested against a real PostgreSQL 19 container initialized with the same
role script and migrations (`tests/SecureMcp.IntegrationTests`, 20 tests; see
[test-reference.md](test-reference.md)) and on the running platform by CR-02.
