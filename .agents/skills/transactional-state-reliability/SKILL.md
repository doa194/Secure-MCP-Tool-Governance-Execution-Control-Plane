---
name: transactional-state-reliability
description: >-
  Implement PostgreSQL ownership, EF Core/Npgsql and SQL, revisioned state, atomic transitions, durable handoff, migrations and replay-safe recovery.
---

# Transactional state and reliability

## Purpose and activation

Implement PostgreSQL ownership, EF Core/Npgsql and SQL, revisioned state, atomic transitions, durable handoff, migrations and replay-safe recovery. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — ADR-03.04 (Commands, Execution Orchestration, Background Workers & Asynchronous Processing), ADR-03.05 (Error Handling, Validation, Concurrency, Cancellation & Configuration Conventions)
- `ADR-08-domain-approval-secure-execution-complete.md` — ADR-08.02 (Execution Request Identity, Integrity, Expiration & Single-Use Authorization), ADR-08.04 (Execution Concurrency, Idempotency, Retries, Cancellation & Failure Recovery)
- `ADR-10-domain-database-state-persistence-complete.md` — ADR-10.01 (Database Ownership, Schemas, Entity Boundaries & Data Access Strategy), ADR-10.02 (Tool Registry, Policies, Approvals & Execution History Data Models), ADR-10.03 (Transaction Boundaries, Durable State Transitions & Concurrency Consistency), ADR-10.04 (Retention, Migrations, Recovery, Backup & Data Lifecycle)
- `ADR-12-domain-observability-logging-security-audit-complete.md` — ADR-12.04 (Security Audit Event Contracts, Evidence Integrity, Retention & Trace Correlation)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Qualify postgres:19.0, EF Core 10/Npgsql and Keycloak support. Use one instance, owner-aligned Governance/Broker schemas and separate Keycloak database. Separate runtime, migration and administrative roles; do not silently substitute versions.
2. Model normalized authoritative state and immutable revisions with bounded validated JSONB where justified. Use constraints, scoped uniqueness, explicit lifecycle identities and UTC validity; enforce ownership at database grants as well as application APIs.
3. Prefer EF Core for ordinary data access, parameterized SQL for concurrency-sensitive operations where needed. Use short owner-local ACID transactions, default READ COMMITTED and optimistic/conditional updates; qualify stronger locking/isolation only where accepted.
4. Implement atomic consumption and state/evidence transitions, durable handoff and idempotent receiving contracts per 10.03. Do not hold transactions across network calls or external effects. Distinguish owner-local atomicity from distributed delivery and effect uncertainty.
5. Bound worker claims and concurrent processing, preserve attempt identity and recover from interrupted handoff without duplicate unauthorized dispatch. Use explicit state transitions rather than full Event Sourcing.
6. Maintain version-controlled owner-scoped EF migrations, reviewed generated PostgreSQL SQL and controlled one-shot migration execution; runtime roles cannot migrate. Keycloak owns its upgrades.
7. Coordinate backup/restore across PostgreSQL, Vault and relevant configuration/evidence. Treat restored authority as potentially stale or replayable; apply accepted recovery fencing and revalidation before protected dispatch. Preserve state on normal shutdown; destructive reset explicit.

## Verification and completion criteria

- Real PostgreSQL tests for grants, constraints, conditional updates, concurrency, rollback and owner-local audit atomicity.
- Crash-window and duplicate handoff tests; no cross-owner mutation or unsafe effect replay.
- Verify migration from supported states, readiness on mismatch and backup/restore drill with replay-safe recovery.
- Record actual version compatibility and backup scope; no mock DB as transaction proof.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- In-memory provider as concurrency proof; shared superuser; cross-owner private SQL; distributed transaction across HTTP; auto-migration using runtime credentials; restored pending work blindly replayed.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `secure-execution-engineering`
- `security-audit-engineering`
- `python-operational-automation`
- `risk-based-testing`
