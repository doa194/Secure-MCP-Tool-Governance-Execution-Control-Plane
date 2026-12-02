---
name: authorization-policy-engineering
description: >-
  Implement RBAC/ABAC, trusted resource-scoped policy inputs, OPA/Rego, controlled activation, registry trust lifecycle and deterministic risk obligations.
---

# Authorization and policy engineering

## Purpose and activation

Implement RBAC/ABAC, trusted resource-scoped policy inputs, OPA/Rego, controlled activation, registry trust lifecycle and deterministic risk obligations. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-04-domain-mcp-protocol-integration-complete.md` — ADR-04.03 (Tool Registration, Discovery, Metadata, Schema Validation & Tool Design), ADR-04.05 (Tool Invocation Routing, Argument Inspection, Result Validation & Response Handling)
- `ADR-06-domain-identity-authentication-delegation-complete.md` — ADR-06.03 (Delegated Authorization, Token Exchange & Credential Propagation)
- `ADR-07-domain-authorization-policy-tool-governance-complete.md` — ADR-07.01 (Authorization Model: RBAC, ABAC, Resource Constraints & Contextual Permissions), ADR-07.02 (Policy Decision Point / Policy Enforcement Point Architecture), ADR-07.03 (Policy Representation, Versioning, Distribution & Evaluation), ADR-07.04 (Tool Registry Trust Lifecycle, Ownership, Capability Exposure & Metadata Integrity), ADR-07.05 (Risk Classification, Allow/Deny/Approval-Required Decisions & Enforcement Guarantees)
- `ADR-08-domain-approval-secure-execution-complete.md` — ADR-08.01 (Human Approval Lifecycle, Authorization Authority & Reviewer Constraints), ADR-08.02 (Execution Request Identity, Integrity, Expiration & Single-Use Authorization)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Identify the applicable PEP, authoritative input owners, operation/resource constraints, delegation ceiling and required decision freshness. Build typed inputs from validated context and immutable intent; never use model role/risk/target assertions as facts.
2. Use one shared OPA PDP, Governance policy coordination and distributed application PEPs, including independent Broker verification and applicable direct evaluation. Application invariants remain mandatory even if a policy result allows.
3. Implement modular versioned Rego and immutable local bundles. Validate policy tests and input/output schema before controlled activation; record active revision/digest and handle mismatch/unavailability explicitly. Do not use reusable positive invocation decision caching in V1.
4. Implement revisioned curated registry trust lifecycle, metadata validation, approved routing and quarantine/reconciliation. Separate discovery eligibility from fresh invocation authorization; disablement and drift must affect applicable pending authority.
5. Derive deterministic contextual risk and typed mandatory obligations. High-risk requires review, lower tiers when policy requires; prohibited operations cannot be approved. Unknown mandatory obligations prevent progression.
6. Enforce policy at discovery, invocation, relevant review/authority transitions, independent dispatch and lifecycle disclosure as specified. Bound evaluation and sanitize decision evidence; record revisions and stable reason codes.
7. Test policy changes between request, approval and dispatch; preserve security gate behavior across outages and revisions.

## Verification and completion criteria

- Rego tests for default deny, resource/argument constraints, actor/delegation intersection, risk and obligations.
- Component/integration tests for trusted input construction, real OPA activation/revision and incompatible outputs.
- Verify disabled/quarantined tools cannot dispatch and stale allow cannot authorize current invocation.
- Demonstrate high-risk approval cannot overcome underlying denial; assert forbidden effects absent.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Broad role-only authorization; trusting upstream metadata; stale allow cache; automatic registration; unknown obligation ignored; OPA outage allow; approval as privilege escalation.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `identity-delegation-engineering`
- `secure-execution-engineering`
- `mcp-protocol-engineering`
- `adversarial-security-validation`
