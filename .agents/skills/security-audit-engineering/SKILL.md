---
name: security-audit-engineering
description: >-
  Implement owner-local transactional security evidence, tamper-evident audit chains, protected signed checkpoints, authorized investigation and retention.
---

# Security audit engineering

## Purpose and activation

Implement owner-local transactional security evidence, tamper-evident audit chains, protected signed checkpoints, authorized investigation and retention. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.04 (Request Identity, Correlation, Context Propagation & Ownership)
- `ADR-08-domain-approval-secure-execution-complete.md` — ADR-08.02 (Execution Request Identity, Integrity, Expiration & Single-Use Authorization), ADR-08.05 (Results, Execution Evidence, Approval-to-Execution Binding & Terminal States)
- `ADR-10-domain-database-state-persistence-complete.md` — ADR-10.03 (Transaction Boundaries, Durable State Transitions & Concurrency Consistency), ADR-10.04 (Retention, Migrations, Recovery, Backup & Data Lifecycle)
- `ADR-12-domain-observability-logging-security-audit-complete.md` — ADR-12.04 (Security Audit Event Contracts, Evidence Integrity, Retention & Trace Correlation)
- `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` — ADR-13.04 (Security Testing, Prompt Injection, Authorization Bypass & Adversarial Behavior)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Read 12.04 exact event, chain, checkpoint and retention contracts before implementing. Assign Governance and Broker owner-local streams; each records its own authoritative facts, never fabricates another owner's history.
2. Define minimized versioned audit event schema with stable identities, relevant revisions, correlation and evidence classifications. Separate security audit from Serilog diagnostics; avoid raw tokens, secrets, prompts, unnecessary arguments and results.
3. Persist required owner-local evidence with security-critical transitions in the same transaction where mandated. Gate dispatch on required pre-dispatch evidence; if post-dispatch persistence fails, preserve uncertainty/recovery rather than erase possible effects.
4. Implement deterministic tamper-evident chaining with concurrency-safe sequencing and canonical representation per ADR. Qualify protected signed checkpoints, signing/verification access and key lifecycle exactly as accepted; do not invent a new signing service.
5. Implement authorized bounded query and integrity verification workflows, retention and checkpoint-aware history management. Preserve required unresolved lifecycle evidence and detect gaps/mutations; explain what chains and checkpoints cannot prove under host compromise.
6. Correlate invocation, review, authority, attempt, effect and cleanup evidence with optional diagnostic traces; do not treat trace existence as proof of security decision or effect.
7. Verify backup/restore and retention preserve integrity/recovery obligations. Keep exported evidence sanitized and access-controlled.

## Verification and completion criteria

- Real database tests for state/evidence atomicity and concurrent append integrity.
- Detect modified/deleted/reordered evidence and checkpoint verification failure using isolated fixtures; test authorized retrieval and forbidden disclosure.
- Inject required evidence failure before and after possible effects; assert correct dispatch/uncertainty semantics.
- Verify chain/checkpoint recovery and retention behavior against 12.04 validation IDs.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Plain logs as authoritative audit; cross-owner history writes; signing keys in ordinary evidence; claiming hash chains are immutable or tamper-proof; deleting unresolved evidence; leaking sensitive payloads.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `transactional-state-reliability`
- `secure-execution-engineering`
- `distributed-observability`
- `adversarial-security-validation`
