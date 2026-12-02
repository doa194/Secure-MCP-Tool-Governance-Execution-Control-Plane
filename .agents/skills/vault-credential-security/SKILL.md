---
name: vault-credential-security
description: >-
  Configure Vault JWT authentication, scoped ACLs, persistent Raft/TLS bootstrap, JIT downstream credentials, rotation, revocation and cleanup.
---

# Vault and credential security

## Purpose and activation

Configure Vault JWT authentication, scoped ACLs, persistent Raft/TLS bootstrap, JIT downstream credentials, rotation, revocation and cleanup. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-06-domain-identity-authentication-delegation-complete.md` — ADR-06.02 (Agent Identity, Service Authentication & Workload Credentials), ADR-06.04 (Authentication Middleware, Token Validation, Audience Boundaries & Session Lifecycle)
- `ADR-08-domain-approval-secure-execution-complete.md` — ADR-08.03 (Secure Execution Broker Architecture, Request Dispatch & Target Invocation), ADR-08.04 (Execution Concurrency, Idempotency, Retries, Cancellation & Failure Recovery)
- `ADR-09-domain-secrets-credential-security-complete.md` — ADR-09.01 (Vault Integration, Authentication, Secret Ownership & Credential Boundaries), ADR-09.02 (Scoped Credentials, Credential Acquisition, Rotation, Revocation & Secret Exposure Prevention)
- `ADR-11-domain-docker-deployment-network-security-complete.md` — ADR-11.01 (Docker Compose Topology, Service Packaging, Environment Configuration & Lifecycle), ADR-11.03 (Container Privileges, Filesystem Isolation, Runtime Hardening & Host Attack Surface)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Preserve hashicorp/vault:2.2.2 and qualify image/digest/platform compatibility. Run normal persistent single-node integrated Raft with dedicated volume, local CA TLS, explicit initialization, manual Shamir unseal and enabled audit before protected operations.
2. Establish non-circular bootstrap: restricted read-only workload-specific secret files, dedicated Keycloak Vault-audience JWT, strict issuer/subject/audience role mapping and narrow ACLs. Revoke initial root token after setup; protect unseal material and use restricted operator identities.
3. Implement direct Broker Vault adapter with bounded in-memory session tokens, concurrency-safe acquisition, renewal or reauthentication. Treat Vault access as distinct from business authorization. Do not assume JWT revocation automatically revokes Vault tokens.
4. Resolve credential profiles from approved registry/intent and intended recipient. Support scoped static and qualified dynamic credentials as specified; no caller-selected secret paths or arbitrary destinations.
5. Acquire credentials near execution using the exact ordering in 08/09; enforce scope, lifetime, bounded retention and safe disposal. Prevent credentials entering prompts, durable ordinary state, traces, logs or error bodies.
6. Coordinate rotation/revocation and lease cleanup with durable non-secret references where allowed. Track cleanup independently from effect/result; retry only qualified cleanup operations and report unresolved cleanup honestly.
7. Test sealed/unavailable Vault, expired credentials, wrong audience, denied paths, restart and rotation; preserve security readiness and no broad fallback.

## Verification and completion criteria

- Real Vault authentication and ACL denial for unauthorized workloads/paths; verify TLS and persistent restart/unseal lifecycle.
- Validate static/dynamic profile behavior where applicable, token expiry, rotation and cleanup failure.
- Canary-based sanitized leak checks across outputs and evidence; no real secrets in tests or artifacts.
- Verify unavailable required credentials prevent dispatch and cleanup failure does not rewrite established effect.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Dev mode for integrated validation; root token in workload config; committed unseal keys; generic JWT role; broad list/write ACLs; secret logging; credentials cached indefinitely; arbitrary path selection.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `identity-delegation-engineering`
- `secure-execution-engineering`
- `docker-network-security`
- `security-audit-engineering`
