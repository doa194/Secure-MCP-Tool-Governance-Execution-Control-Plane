---
name: adr-guided-implementation
description: >-
  Implement or review any substantial repository change against accepted architecture; resolve slice ownership, cross-domain dependencies, decision conflicts, and validation traceability.
---

# ADR-guided implementation

## Purpose and activation

Implement or review any substantial repository change against accepted architecture; resolve slice ownership, cross-domain dependencies, decision conflicts, and validation traceability. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-01-domain-product-scope-requirements.md` — ADR-01.01 (Product Boundaries, Primary Use Cases & Explicit Non-Goals), ADR-01.02 (Actors, User Personas, Agent Principals & Administrator Responsibilities), ADR-01.03 (Functional Capabilities & Security Requirements)
- `ADR-01-domain-operational-model-quality-attributes.md` — ADR-01.04 (Operational Model, Deployment Environments, Lifecycle & Administrative Workflows), ADR-01.05 (Quality Attributes, SLOs, Reliability Targets & Acceptance Criteria)
- `ADR-02-domain-system-architecture-component-contracts.md` — ADR-02.01 (System Decomposition & Deployment Topology), ADR-02.02 (Governance Control Plane vs. Execution Data Plane Responsibilities)
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.03 (Component Communication, Internal APIs & Contract Versioning), ADR-02.04 (Request Identity, Correlation, Context Propagation & Ownership), ADR-02.05 (Failure Domains, Dependency Behavior & Consistency Guarantees)
- `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` — ADR-13.01 (Test Architecture, Test Boundaries, Fixtures & Environment Strategy), ADR-13.05 (Python Scenario Runner, Fault Injection, Performance Tests & Reproducible Evidence)
- For every other affected slice, locate its authoritative domain file using the ADR-000 catalogue and the current Domain 13 completion index.

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Inspect repository state, root and scoped AGENTS.md, INITIAL_PROMPT.md, ADR-000 and current completion indexes. Locate records by basename, not an assumed path; resolve duplicates by content and accepted provenance.
2. Identify affected behavior, owning component, trust boundary, data owner and public/internal contracts. Read the full accepted sections and validation tables of directly affected slices; expand to dependencies referenced in those sections.
3. Build a small working matrix: requirement/ADR ID, normative obligation, implementation location, affected contract, validation ID and intended evidence. Include relevant UC, FR, SEC and INV identifiers. Reuse existing evidence links where applicable.
4. Distinguish accepted requirements, historical batch status, illustrative examples, provisional targets and unresolved qualification. The final Domain 13 register establishes 63 accepted slices; do not reopen choices because an older header says open.
5. Choose the smallest compatible change; inspect existing abstractions and tests before creating new ones. Keep the three core runtime boundaries and local constraints intact. Identify any new dependency or architectural deviation for owner review before adoption.
6. Execute focused implementation and tests, then assess integration and operational consequences. Keep temporary task notes separate from final product documentation.
7. Update the working traceability matrix with actual evidence, unresolved gaps and qualification status; do not declare an ADR implemented solely because a file exists.

## Verification and completion criteria

- Every changed security-critical contract has an identified owner and relevant accepted slice/validation references.
- No implementation assumes an illustrative field, duration or endpoint is mandatory without checking the normative text.
- Conflicts and missing dependencies are recorded with exact source locations; unaffected tasks may continue safely.
- All changed obligations are mapped to actual verification, not a blanket pass claim.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Replacing a selected option with a rejected alternative; inventing new ADRs as accepted; treating historical open lists as current; silently downgrading versions or weakening controls; loading unrelated skills mechanically.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `risk-based-testing`
- `engineering-evidence-qualification`
