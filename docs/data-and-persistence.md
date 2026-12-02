# Data and persistence

All authoritative state is in PostgreSQL 19. This page describes the databases, ownership model, schemas,
migrations, transaction patterns and the security gate.

## Databases

| Instance | Database | Owner of objects | Used by |
|---|---|---|---|
| `postgres` | `mcp_governance` | `governance_owner` (schemas `governance`, `registry`, `policy`, `delegation`, `approval`) and `broker_owner` (schemas `execution`, `credential_lifecycle`) | Governance, Broker |
| `postgres` | `keycloak` | `keycloak` | Keycloak only |
| `inventory-db` | `inventory` | `postgres` (synthetic target) | inventory-mcp (Vault-issued logins), Vault |

Both instances require TLS (`hostssl` only in `pg_hba.conf`, SCRAM-SHA-256 passwords). Applications connect
with `SslMode=VerifyFull` against the project CA.

## Roles

| Role | Login | Purpose |
|---|---|---|
| `governance_owner`, `broker_owner` | no | own all objects of their schemas |
| `governance_migrator`, `broker_migrator` | yes | run migrations **as** their owner role (`-c role=…_owner`) |
| `governance_runtime`, `broker_runtime` | yes | runtime DML only, granted per table and partly per column |
| `evidence_reader` | yes | read-only access to the audit tables (operator verification) |
| `keycloak` | yes | Keycloak's private database |

Roles are created on first start by [`deploy/config/postgres/init/00-roles.sh`](../deploy/config/postgres/init/00-roles.sh)
from secret files; grants are created by the owner-scoped migrations. Each runtime role can use only its own
owner's schemas: the Broker cannot read Governance tables (integration test
`Broker_runtime_role_cannot_read_governance_owned_tables`) and vice versa; they talk over HTTP.

## Migrations

* EF Core 10 migrations per owner (`src/SecureMcp.Governance/Persistence/Migrations`,
  `src/SecureMcp.Broker/Persistence/Migrations`), each with its own history table.
* A second migration per owner creates the security objects: audit-append functions (`SECURITY DEFINER`),
  revocations of default privileges and the explicit grants.
* `python scripts/manage.py migrate` runs both as one-shot containers (`governance-migrate`,
  `broker-migrate`, Compose profile `ops`). Services never migrate at startup.

## Key Governance tables

| Table | Purpose |
|---|---|
| `registry.servers`, `tools`, `tool_revisions`, `tool_observations`, `trust_transitions`, `resources`, `clients`, `credential_profiles` | registry and trust |
| `delegation.grants` | user-to-agent delegations |
| `policy.releases`, `policy.activations`, `policy.security_gate`, `policy.decisions` | policy releases, the gate, decision records |
| `approval.requests`, `approval.decisions` | human review |
| `governance.invocations` | one row per governed call, with the bound intent and digest |
| `governance.execution_authorities` | single-use authorities (partial unique indexes: one available, one consumed) |
| `governance.dispatch_commitments` | per-attempt commitments |
| `governance.interactions` | clarification (MRTR) references |
| `governance.audit_events`, `governance.audit_heads` | Governance audit chain |

Broker tables: `execution.executions` (unique `authority_id` and `invocation_id`, lifecycle check constraint,
optimistic `version`), `execution.attempts`, `execution.transitions`, `execution.audit_events`,
`execution.audit_heads`, `credential_lifecycle.leases`.

## Transaction patterns

* **State change + evidence in one transaction.** Audit events are appended inside the transaction of the
  transition they describe; if the transition rolls back, so does its evidence (integration test
  `Rolling_back_a_transition_also_discards_its_evidence`).
* **Conditional updates as the authority.** Single-use transitions (`available → consumed`, approval
  decisions, dispatch ownership) are `UPDATE … WHERE <expected state>`; the affected-row count decides.
* **Optimistic concurrency** on Broker executions (`version` column).
* **Work claiming** with `FOR UPDATE SKIP LOCKED` and a work generation per claim.
* **Short transactions.** HTTP calls are never made while a transaction is open.

## The security gate

`policy.security_gate` has one row (`platform`) with `state` (`open`/`closed`), `required_policy_revision`
and a `generation` counter. It behaves like a reader/writer lock:

* restrictive changes (delegation revocation, tool disable/quarantine/retire/reject, policy gate changes,
  operation cancellation, Broker-unreachable invalidation) lock it `FOR UPDATE` and advance the generation;
* authority issuance, consumption and dispatch commitment lock it `FOR SHARE`.

So a restriction waits for in-flight admissions and blocks new ones until it commits, and admissions run
concurrently with each other. The integration test
`An_admission_waits_for_an_in_flight_restriction_and_then_honours_it` proves the ordering.

## Recovery interlock

`deploy/.operator/interlock/state.json` (`{"mode": "normal" | "recovery", "epoch": ...}`) lives **outside**
the database volume and is mounted read-only into Governance and the Broker (cached for 2 seconds). Missing
or malformed means blocked. Restoring an older database cannot roll it back. See
[backup-and-recovery.md](backup-and-recovery.md).

## Retention

Audit events, decisions and invocations are kept; there is no automatic deletion in this deployment.
Expired clarification interactions, approvals, authorities and delegations are marked expired by the
lifecycle worker but not deleted.
