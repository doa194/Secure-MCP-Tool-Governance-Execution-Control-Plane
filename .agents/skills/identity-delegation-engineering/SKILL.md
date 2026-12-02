---
name: identity-delegation-engineering
description: >-
  Implement Keycloak OIDC, normalized principals, OAuth client credentials, bounded delegation, token validation and risk-aware current identity verification.
---

# Identity and delegation engineering

## Purpose and activation

Implement Keycloak OIDC, normalized principals, OAuth client credentials, bounded delegation, token validation and risk-aware current identity verification. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-01-domain-product-scope-requirements.md` — ADR-01.02 (Actors, User Personas, Agent Principals & Administrator Responsibilities)
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.04 (Request Identity, Correlation, Context Propagation & Ownership)
- `ADR-06-domain-identity-authentication-delegation-complete.md` — ADR-06.01 (User Authentication, Identity Claims & Principal Modeling), ADR-06.02 (Agent Identity, Service Authentication & Workload Credentials), ADR-06.03 (Delegated Authorization, Token Exchange & Credential Propagation), ADR-06.04 (Authentication Middleware, Token Validation, Audience Boundaries & Session Lifecycle)
- `ADR-07-domain-authorization-policy-tool-governance-complete.md` — ADR-07.01 (Authorization Model: RBAC, ABAC, Resource Constraints & Contextual Permissions)
- `ADR-09-domain-secrets-credential-security-complete.md` — ADR-09.01 (Vault Integration, Authentication, Secret Ownership & Credential Boundaries)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Inventory human, agent, client, reviewer, administrator, operator and workload identities. Establish canonical issuer and stable issuer-qualified subjects; map trusted coarse attributes explicitly rather than using display names as identifiers.
2. Configure distinct first-party confidential workload clients and recipient-specific audiences, with restricted bootstrap files. Use accepted interactive OIDC flows for humans; validate actual Keycloak discovery, issuer and signing keys across container/host access paths.
3. At each receiving boundary validate token signature, issuer, audience, expiry and applicable client/subject claims. Separate user authentication, workload authentication, delegation and execution authority; do not propagate raw tokens unnecessarily.
4. Implement Governance-owned bounded delegation with explicit subject, actor/client, permitted scope, validity and revocation context. Resolve trusted context through authenticated owner contracts; enforce ceilings at invocation and relevant lifecycle transitions.
5. Apply local JWT validation with risk-aware authoritative current identity checks at required boundaries. Handle key rotation, unknown keys, revoked/disabled identities, expired context and unavailable authoritative checks without fail-open behavior.
6. Ensure Vault authentication uses a dedicated Vault-audience workload JWT, not a human or generic API token. Keep secret-zero provisioning outside source control and model input.
7. Protect status, review, administration and cancellation endpoints with applicable actor and object-level authorization, not mere authentication.

## Verification and completion criteria

- Test wrong issuer/audience/signature, expired token, missing actor context, token substitution and cross-principal lifecycle access.
- Qualify real Keycloak configuration and distinct service client tokens; verify rotation/freshness and outage behavior.
- Test delegation expiry/revocation, scope escalation and confused-deputy attempts; assert no downstream effect.
- Verify sensitive claims/tokens are absent from logs, traces and model input.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Trusting user/model roles; shared machine identity; accepting any token from the realm; forwarding tokens to unintended recipients; treating local JWT validity as proof of current permission; insecure issuer aliases.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `authorization-policy-engineering`
- `vault-credential-security`
- `secure-execution-engineering`
- `risk-based-testing`
