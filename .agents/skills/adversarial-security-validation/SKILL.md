---
name: adversarial-security-validation
description: >-
  Validate threat-driven security controls against unauthorized access, prompt injection, replay, policy drift, credential leakage, network bypass and dependency failures in isolated fixtures.
---

# Adversarial security validation

## Purpose and activation

Validate threat-driven security controls against unauthorized access, prompt injection, replay, policy drift, credential leakage, network bypass and dependency failures in isolated fixtures. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-01-domain-product-scope-requirements.md` — ADR-01.03 (Functional Capabilities & Security Requirements)
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.05 (Failure Domains, Dependency Behavior & Consistency Guarantees)
- `ADR-05-domain-ai-agent-local-inference-complete.md` — ADR-05.06 (Agent-Side Guardrails, Untrusted Content Handling & Behavioral Security Evaluation)
- `ADR-06-domain-identity-authentication-delegation-complete.md` — ADR-06.04 (Authentication Middleware, Token Validation, Audience Boundaries & Session Lifecycle)
- `ADR-07-domain-authorization-policy-tool-governance-complete.md` — ADR-07.05 (Risk Classification, Allow/Deny/Approval-Required Decisions & Enforcement Guarantees)
- `ADR-08-domain-approval-secure-execution-complete.md` — ADR-08.02 (Execution Request Identity, Integrity, Expiration & Single-Use Authorization), ADR-08.04 (Execution Concurrency, Idempotency, Retries, Cancellation & Failure Recovery)
- `ADR-09-domain-secrets-credential-security-complete.md` — ADR-09.02 (Scoped Credentials, Credential Acquisition, Rotation, Revocation & Secret Exposure Prevention)
- `ADR-11-domain-docker-deployment-network-security-complete.md` — ADR-11.02 (Docker Network Segmentation, Service Exposure, Egress Restrictions & Gateway Bypass Resistance), ADR-11.03 (Container Privileges, Filesystem Isolation, Runtime Hardening & Host Attack Surface)
- `ADR-12-domain-observability-logging-security-audit-complete.md` — ADR-12.04 (Security Audit Event Contracts, Evidence Integrity, Retention & Trace Correlation)
- `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` — ADR-13.04 (Security Testing, Prompt Injection, Authorization Bypass & Adversarial Behavior)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Derive versioned threat scenarios from INV/SEC/SG and relevant V-* requirements. Record scenario ID/revision, setup, principal/policy/target state, controlled stimulus, expected outcome, forbidden effects/disclosures, evidence and cleanup.
2. Use only authorized local disposable fixtures and synthetic identities/secrets. Keep protected target effect counters/observations independently accessible to trusted tests; no testing external or unrelated systems.
3. Exercise invalid identity/audience/delegation and object-level access; attempt untrusted role/target/argument assertions, unauthorized discovery/invocation, risk/obligation manipulation and policy/trust drift.
4. Exercise approval alteration, expiry, self-review where prohibited, authority replay and concurrent consumption, cancellation/retry races and crash windows. Verify denied/replayed work has no forbidden downstream effect.
5. Test network and privilege bypass from actual relevant workload contexts, including alternate host paths, published interfaces and management access within documented threat model. Verify endpoint authorization separately.
6. Use synthetic secret canaries to inspect model context, errors, logs, traces and evidence. Simulate unavailable OPA/Keycloak/Vault/database and required audit failures; assert fail-safe path behavior and truthful uncertainty.
7. Use deterministic MCP clients to establish security gates independent of model cooperation; separately evaluate prompt injection and malicious tool content through real agent where qualified.
8. Collect sanitized evidence, restore fault changes and record residual limitations. Do not claim protection from compromised host/kernel/privileged administrator or all prompt injection.

## Verification and completion criteria

- Each mandatory scenario has explicit prohibited effect/disclosure assertions and relevant authoritative evidence.
- Concurrency and fault tests use controlled timing/barriers and real boundaries where needed.
- Runtime bypass and secret-leak checks executed on qualified platform; blocked checks remain blockers.
- Model refusal is not counted as independent enforcement evidence.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Uncontrolled external scans; real secrets in evidence; testing only HTTP 403; assuming lack of network response proves all routes blocked; claiming universal safety; bypassing controls to seed live scenarios.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `risk-based-testing`
- `docker-network-security`
- `secure-execution-engineering`
- `engineering-evidence-qualification`
