---
name: risk-based-testing
description: >-
  Design and execute meaningful xUnit unit/component/integration tests, Testcontainers fixtures, MCP conformance and critical E2E coverage following AGENTS.md.
---

# Risk-based testing

## Purpose and activation

Design and execute meaningful xUnit unit/component/integration tests, Testcontainers fixtures, MCP conformance and critical E2E coverage following AGENTS.md. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-01-domain-product-scope-requirements.md` — ADR-01.03 (Functional Capabilities & Security Requirements)
- `ADR-01-domain-operational-model-quality-attributes.md` — ADR-01.05 (Quality Attributes, SLOs, Reliability Targets & Acceptance Criteria)
- `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` — ADR-13.01 (Test Architecture, Test Boundaries, Fixtures & Environment Strategy), ADR-13.02 (Unit, Component & Integration Testing Using xUnit and Testcontainers), ADR-13.03 (MCP Protocol Conformance, Interoperability & Contract Validation)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Identify behavior, threat/failure mechanism and relevant validation IDs before writing a test. Select cheapest reliable layer; use many meaningful unit, moderate integration, small component and very few critical E2E tests as heuristic, not quota.
2. Unit-test pure logic, policy outcome interpretation, digest vectors, transitions and edge cases with deterministic clocks/data and limited fakes. Do not mock the actual control the test claims to prove.
3. Use ASP.NET Core test hosts for real boundary behavior and xUnit/Testcontainers for actual PostgreSQL, Keycloak, OPA, Vault and other relevant dependencies when their behavior is under test. Scope/reuse fixtures safely; isolate state and bound startup/concurrency.
4. Test MCP independently at SDK and wire levels for qualified revision/capability profiles; include internal DTO compatibility and mandatory unknown/invalid cases. Do not replace wire behavior with method mocks.
5. Select critical cross-component E2E workflows and actual infrastructure checks; assert forbidden effects and authoritative evidence, not just response status. Test runtime configuration through actual platform behavior.
6. During development run focused relevant suites; before qualification run all required tests and operational checks. Record commands, environment, pass/fail/skip/block status and reasons; fix regressions without weakening assertions.
7. Map requirements many-to-many to tests and evidence; avoid duplicate testing unless distinct failure mechanism justifies it. Follow simple comments and Arrange-Act-Assert or equally clear structure.

## Verification and completion criteria

- Tests assert meaningful behavior, independent of class/file count; deterministic and isolated.
- Infrastructure semantics proved with real dependencies, not in-memory substitutes.
- Required tests and operational checks actually executed or explicitly blocked; no skipped mandatory test reported as passed.
- Traceability covers affected V-* and requirement IDs without mechanical test-per-ID inflation.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Coverage quotas; redundant E2E copies; brittle sleeps; mock-only security proof; tests that merely check configuration file existence; modifying assertions to hide failures.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `mcp-protocol-engineering`
- `adversarial-security-validation`
- `engineering-evidence-qualification`
