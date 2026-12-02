---
name: docker-network-security
description: >-
  Package and harden modular Docker Compose workloads, verify default-deny network and egress controls, protect host access and qualify native Ollama connectivity.
---

# Docker deployment and network security

## Purpose and activation

Package and harden modular Docker Compose workloads, verify default-deny network and egress controls, protect host access and qualify native Ollama connectivity. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-02-domain-system-architecture-component-contracts.md` — ADR-02.01 (System Decomposition & Deployment Topology), ADR-02.02 (Governance Control Plane vs. Execution Data Plane Responsibilities)
- `ADR-09-domain-secrets-credential-security-complete.md` — ADR-09.01 (Vault Integration, Authentication, Secret Ownership & Credential Boundaries)
- `ADR-11-domain-docker-deployment-network-security-complete.md` — ADR-11.01 (Docker Compose Topology, Service Packaging, Environment Configuration & Lifecycle), ADR-11.02 (Docker Network Segmentation, Service Exposure, Egress Restrictions & Gateway Bypass Resistance), ADR-11.03 (Container Privileges, Filesystem Isolation, Runtime Hardening & Host Attack Surface), ADR-11.04 (Ollama Host Connectivity, Local Dependency Management & Resource Allocation)
- `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` — ADR-13.04 (Security Testing, Prompt Injection, Authorization Bypass & Adversarial Behavior)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Inventory runtime boundaries and required communication edges: initiator, destination, port/interface, purpose and authentication. Use one unified modular Compose project with narrow overlays and validate the resolved configuration.
2. Build independently packaged .NET workloads with multi-stage builds and minimal runtime artifacts. Exclude Broker-only implementations from Agent/Gateway artifacts. Pin qualified upstream images; retain selected Vault/PostgreSQL versions. Ollama remains host-native.
3. Derive network memberships and enforcement from explicit allowlist. Account for bidirectional bridge reachability, DNS, response traffic, published ports, host gateway and telemetry paths. Private networking does not authenticate callers; enforce both layers.
4. Apply least privilege: non-root where supported, restricted writable paths, scoped read-only secret files, capability dropping and applicable host security restrictions. Prohibit privileged mode, Docker socket/API, host namespaces, broad mounts and unnecessary devices; document qualified narrow exceptions.
5. Qualify Windows Docker Desktop/WSL2 host boundary and constrained Agent-to-Ollama path. Do not equate host.docker.internal or internal networks with effective egress restriction. Verify arbitrary host interfaces, alternate routes and protected target connectivity from actual workload contexts.
6. Set bounded resource/concurrency/log budgets, path-specific readiness, persistent volumes and safe lifecycle controls. Measure local saturation separately from inference; avoid claiming HA.
7. Run positive and negative connectivity checks under effective deployed configuration. If platform cannot enforce a mandatory restriction, mark containment qualification blocked rather than weaken it.

## Verification and completion criteria

- Validate resolved Compose, image contents, effective user/capabilities/mounts, exposed ports and secrets access.
- Positive required edges and negative forbidden edges from actual relevant container contexts; check host access and Docker management access.
- Verify no direct Agent-to-protected-target path, even via alternate exposed interfaces; independently verify endpoint authorization.
- Exercise restart, readiness, resource pressure and native inference connectivity; record exact host platform and limitations.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Host networking as shortcut; exposing protected upstream ports; mounting Docker socket; broad host access; assuming network membership is directional; disabling TLS/security to make startup pass.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `python-operational-automation`
- `vault-credential-security`
- `governed-agent-engineering`
- `adversarial-security-validation`
