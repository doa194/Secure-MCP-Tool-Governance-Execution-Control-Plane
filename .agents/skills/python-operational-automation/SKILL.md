---
name: python-operational-automation
description: >-
  Implement trusted host-side Python provisioning, preflight, Compose lifecycle, security readiness, maintenance, recovery and explicit reset automation.
---

# Python operational automation

## Purpose and activation

Implement trusted host-side Python provisioning, preflight, Compose lifecycle, security readiness, maintenance, recovery and explicit reset automation. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-01-domain-operational-model-quality-attributes.md` — ADR-01.04 (Operational Model, Deployment Environments, Lifecycle & Administrative Workflows)
- `ADR-09-domain-secrets-credential-security-complete.md` — ADR-09.01 (Vault Integration, Authentication, Secret Ownership & Credential Boundaries)
- `ADR-10-domain-database-state-persistence-complete.md` — ADR-10.04 (Retention, Migrations, Recovery, Backup & Data Lifecycle)
- `ADR-11-domain-docker-deployment-network-security-complete.md` — ADR-11.01 (Docker Compose Topology, Service Packaging, Environment Configuration & Lifecycle), ADR-11.04 (Ollama Host Connectivity, Local Dependency Management & Resource Allocation)
- `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` — ADR-13.05 (Python Scenario Runner, Fault Injection, Performance Tests & Reproducible Evidence)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Inspect existing operational tooling and accepted lifecycle contract. Use small composable Python commands/modules with explicit inputs, exit codes, timeouts and sanitized output; reuse resolved Compose project configuration.
2. Preflight local tools, required versions, Docker availability, model/tag and resource/port prerequisites without exposing secrets. Distinguish a compatibility blocker from a transient startup failure.
3. Provision non-secret desired configuration idempotently; supply workload-specific secrets through restricted external files. Coordinate Keycloak, policy, database migration, Vault initialization/manual unseal and enrollment according to owning ADRs.
4. Validate configuration and use bounded readiness polling for process, operational and security readiness. Do not mark protected operation ready until required dependencies and state are qualified.
5. Make startup/restart/recovery safe to repeat; avoid silently overwriting active policy, credentials or security-critical state. Preserve durable volumes by default.
6. Require explicit destructive reset intent and scope; separate ordinary stop/cleanup from removal of project data. Do not touch unrelated Docker projects or host configuration without authorization.
7. Share adapters with scenario runner rather than duplicating lifecycle commands. Provide clear actionable failure diagnostics and sanitized evidence; do not auto-unseal Vault or embed privileged credentials.

## Verification and completion criteria

- Unit-test meaningful command decisions and argument/secret handling; use actual Compose for operational behavior.
- Repeat setup and validate no duplicate grants/enrollment or unintended mutation.
- Demonstrate restart, safe stop, readiness failure and explicit reset safeguards in disposable project scope.
- Verify commands work on qualified host and failures produce truthful nonzero outcomes.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Shell-string interpolation of untrusted input; secret-bearing command output; infinite readiness loops; automatic destructive reset; global Docker prune; scripts that bypass approval or authorization.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `docker-network-security`
- `transactional-state-reliability`
- `vault-credential-security`
- `engineering-evidence-qualification`
