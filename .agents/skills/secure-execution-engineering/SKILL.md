---
name: secure-execution-engineering
description: >-
  Implement durable review, canonical intent digest, single-use execution authority, independent Broker admission, dispatch, idempotency and recovery.
---

# Approval and secure execution engineering

## Purpose and activation

Implement durable review, canonical intent digest, single-use execution authority, independent Broker admission, dispatch, idempotency and recovery. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-02-domain-system-architecture-component-contracts.md` — ADR-02.02 (Governance Control Plane vs. Execution Data Plane Responsibilities)
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.05 (Failure Domains, Dependency Behavior & Consistency Guarantees)
- `ADR-07-domain-authorization-policy-tool-governance-complete.md` — ADR-07.05 (Risk Classification, Allow/Deny/Approval-Required Decisions & Enforcement Guarantees)
- `ADR-08-domain-approval-secure-execution-complete.md` — ADR-08.01 (Human Approval Lifecycle, Authorization Authority & Reviewer Constraints), ADR-08.02 (Execution Request Identity, Integrity, Expiration & Single-Use Authorization), ADR-08.03 (Secure Execution Broker Architecture, Request Dispatch & Target Invocation), ADR-08.04 (Execution Concurrency, Idempotency, Retries, Cancellation & Failure Recovery), ADR-08.05 (Results, Execution Evidence, Approval-to-Execution Binding & Terminal States)
- `ADR-09-domain-secrets-credential-security-complete.md` — ADR-09.02 (Scoped Credentials, Credential Acquisition, Rotation, Revocation & Secret Exposure Prevention)
- `ADR-10-domain-database-state-persistence-complete.md` — ADR-10.03 (Transaction Boundaries, Durable State Transitions & Concurrency Consistency)
- `ADR-12-domain-observability-logging-security-audit-complete.md` — ADR-12.04 (Security Audit Event Contracts, Evidence Integrity, Retention & Trace Correlation)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Read exact ordering, validity and transition requirements in 08.01–08.05 and 10.03 before changing the execution pipeline. Define owner-local states and typed outcomes; distinguish eligibility, approval, execution authority and external effect.
2. Implement Governance-owned durable contextual review with one independently eligible reviewer for V1. Enforce separation of duties and current review applicability; rejected, expired, modified or unauthorized requests cannot progress.
3. Canonicalize validated immutable intent using the accepted versioned deterministic JSON representation and SHA-256. Bind applicable identities, tool/target revisions and constraints as specified; test canonical vectors across producer and verifier.
4. Establish short-lived stateful single-use authority in Governance. Broker independently verifies current applicable restrictions, bound intent and authority using authenticated owner contracts; consume atomically through Governance, never through Broker private SQL or a gateway allow flag.
5. Implement common Broker admission/dispatch pipeline for immediate and durable work. Follow accepted transaction, authority-consumption, required evidence, dispatch-commitment and credential acquisition ordering exactly; do not infer ordering from this checklist. Use trusted enrolled routing and scoped credentials.
6. Apply operation-specific idempotency and retry/recovery policy. Persist attempt identity and responsibility, bound concurrency, handle races and distinguish cancellation before dispatch from already possible effects. Reconcile uncertainty only with qualified evidence; never assume crash/timeout means no effect.
7. Record separate effect, result, delivery and credential-cleanup semantics; authorize result/status retrieval and apply disclosure policy. Preserve required audit atomically where specified; do not fabricate terminal success.
8. Examine each crash window and concurrent replay path, including consumed authority with interrupted handoff. Use actual owner-local persistence and qualified target effect evidence.

## Verification and completion criteria

- Canonical intent vectors; modified target/argument, wrong principal, expiry, reviewer eligibility and replay denial.
- Real PostgreSQL concurrent consumption and durable handoff tests; exactly the allowed admission behavior, not a global exactly-once claim.
- Deterministic protected fixture verifies effect absence or count for denial, replay, retry, crash and cancellation cases.
- Verify policy/identity/trust drift, required audit failure and cleanup failure with separate truthful lifecycle outcomes.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- IsApproved flag as authority; digest alone as credential; cross-owner writes; replay consumed authority; blind retries after possible effect; transport success as proof of effect; alternate dispatch path.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `authorization-policy-engineering`
- `identity-delegation-engineering`
- `transactional-state-reliability`
- `vault-credential-security`
- `security-audit-engineering`
- `adversarial-security-validation`
