---
name: technical-documentation
description: >-
  Create or review final README, substantive docs, Mermaid diagrams, setup/test commands, limitations and learner-friendly comments based on verified implementation.
---

# Technical documentation

## Purpose and activation

Create or review final README, substantive docs, Mermaid diagrams, setup/test commands, limitations and learner-friendly comments based on verified implementation. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-01-domain-operational-model-quality-attributes.md` — ADR-01.04 (Operational Model, Deployment Environments, Lifecycle & Administrative Workflows), ADR-01.05 (Quality Attributes, SLOs, Reliability Targets & Acceptance Criteria)
- `ADR-02-domain-system-architecture-component-contracts.md` — ADR-02.01 (System Decomposition & Deployment Topology)
- `ADR-12-domain-observability-logging-security-audit-complete.md` — ADR-12.05 (Grafana Dashboards, Alerting, Incident Diagnostics & Operational Scenarios)
- `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` — ADR-13.05 (Python Scenario Runner, Fault Injection, Performance Tests & Reproducible Evidence)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Read AGENTS.md completely, including testing, documentation and commenting rules. Inspect final implemented repository, actual commands, configuration, test results and runtime behavior; distinguish accepted architecture from delivered functionality.
2. Preserve ADRs as decision history. Document actual system concerns, interfaces, trust boundaries, operation lifecycle, evidence, trade-offs and local limitations; cite repository-relative source paths and relevant ADR IDs.
3. Create focused root README for discovery/onboarding with accurate technology badges, purpose, features, architecture, prerequisites, setup, run/test/verify, cleanup and deeper docs links. Keep detailed material in docs.
4. Organize substantive docs by reader questions and architecture/operations concerns. Respect AGENTS.md minimum-document wording and meaningful-content rule; if they conflict, report the conflict rather than manufacture filler or silently change the quota.
5. Provide copy-ready commands and accurate Mermaid diagrams matching effective runtime, not speculative architecture. Separate implemented behavior, local simplifications, unqualified features and production considerations.
6. Apply short plain-language top-of-file comments to important files, explaining why and responsibilities; use normal comments, not XML documentation blocks. Explain security/failure logic without commenting obvious lines.
7. Perform dedicated final documentation verification after implementation/testing: run applicable commands, check links/paths, verify diagrams and claims, remove stale/progress-oriented content. Record any commands that cannot be verified and why.

## Verification and completion criteria

- README and docs describe actual implementation and verified behavior, with limitations clearly stated.
- Setup, test and cleanup commands checked against actual repository; destructive reset clearly distinguished.
- Internal links and diagrams verified; no undocumented speculative claims or fabricated metrics.
- AGENTS.md commenting and documentation rules followed; document-count ambiguity not silently resolved.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Implementation diary; duplicating ADR text wholesale; describing unimplemented features as delivered; invented commands/benchmarks; filler documents; XML documentation blocks; commenting every line.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `adr-guided-implementation`
- `engineering-evidence-qualification`
