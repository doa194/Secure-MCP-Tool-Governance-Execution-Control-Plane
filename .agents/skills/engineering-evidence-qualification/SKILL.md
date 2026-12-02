---
name: engineering-evidence-qualification
description: >-
  Implement the Python scenario runner, controlled fault injection, performance calibration, sanitized evidence and final requirement-to-validation qualification.
---

# Operational qualification and engineering evidence

## Purpose and activation

Implement the Python scenario runner, controlled fault injection, performance calibration, sanitized evidence and final requirement-to-validation qualification. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-01-domain-operational-model-quality-attributes.md` — ADR-01.04 (Operational Model, Deployment Environments, Lifecycle & Administrative Workflows), ADR-01.05 (Quality Attributes, SLOs, Reliability Targets & Acceptance Criteria)
- `ADR-11-domain-docker-deployment-network-security-complete.md` — ADR-11.01 (Docker Compose Topology, Service Packaging, Environment Configuration & Lifecycle), ADR-11.04 (Ollama Host Connectivity, Local Dependency Management & Resource Allocation)
- `ADR-12-domain-observability-logging-security-audit-complete.md` — ADR-12.02 (Operational Metrics, RED/Golden Signals, SLOs & Monitoring Coverage), ADR-12.05 (Grafana Dashboards, Alerting, Incident Diagnostics & Operational Scenarios)
- `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` — ADR-13.01 (Test Architecture, Test Boundaries, Fixtures & Environment Strategy), ADR-13.04 (Security Testing, Prompt Injection, Authorization Bypass & Adversarial Behavior), ADR-13.05 (Python Scenario Runner, Fault Injection, Performance Tests & Reproducible Evidence)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Read 13.05 evidence contracts and acceptance rules. Reuse trusted Python operational adapters; separate scenario definitions, runner code/tests and generated artifacts. Identify scenario IDs/revisions and requirement mappings.
2. Implement a modular host-side CLI with registry, coordination, bounded client adapters, fault handlers, measurement and evidence collection. Keep deterministic MCP client scenarios independent of Ollama behavior; separate real-model qualification.
3. Verify environment prerequisites, effective Compose configuration, versions/digests, readiness, controlled fixtures and scope before execution. Record sanitized environment fingerprint and exact commands.
4. Run selected allow/deny/review/replay/uncertainty/bypass and recovery scenarios with explicit assertions and cleanup. Fault only authorized disposable project components; use bounded injection and guaranteed restoration/verification.
5. Measure path-specific latency, throughput, concurrency and saturation under documented local conditions; report sample count, warm-up, load shape and distribution, separating model inference, human wait, external target and governance overhead. Do not turn provisional SLO examples into measured results.
6. Produce versioned machine-readable sanitized evidence and readable summaries linked to scenario/requirement IDs. Use actual observations of effect, decisions, audit and diagnostics; distinguish pass, fail, skipped, blocked and not run according to ADR contract.
7. Run final required suites and operational checks; map all mandatory requirements to evidence, surface missing coverage and unresolved qualification. Never claim success on incomplete evidence; keep development chronology out of final product docs.

## Verification and completion criteria

- Runner itself tested for meaningful coordination, status classification, sanitization and cleanup behavior.
- Reproducible scenario command with actual results and environment details; evidence excludes secrets.
- Performance measurements calibrated and explicitly bounded to local conditions; no HA or production benchmark claims.
- Final qualification gates require passed mandatory security/protocol/operational evidence; report remaining blockers and actual commands.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Fabricated numbers; skipped mandatory case treated as pass; model-only validation; destructive fault injection outside fixture; duplicate operational tooling; progress reports in final README.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `python-operational-automation`
- `risk-based-testing`
- `adversarial-security-validation`
- `distributed-observability`
