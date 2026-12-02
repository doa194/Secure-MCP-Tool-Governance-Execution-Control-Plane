# ADR-11 — Docker Deployment & Network Security (Complete Domain Record)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — all four Domain 11 decisions  
> **Decision owner:** Project owner  
> **Completion date:** 2026-11-28  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Consolidation:** Original ADR-11.01–11.02 batch reproduced byte-for-byte, followed by accepted ADR-11.03–11.04 and completion record.

## Current authoritative decision index

| Slice | Option | Accepted decision | Record |
|---|---|---|---|
| 11.01 | B | Modular Compose Architecture with Unified Lifecycle Management | Part I |
| 11.02 | B | Trust-Boundary-Aligned Network Segmentation with Default-Deny Connectivity | Part I |
| 11.03 | B | Risk-Tiered Least-Privilege Container Hardening | Part II |
| 11.04 | B | Constrained Native Host Integration with Coordinated Resource Governance | Part II |

**Reading rule:** Part I preserves the original source exactly, including historical headers, open-decision lists, references and progress counts. Parts II and III resolve the remaining decisions without rewriting prior records. Keep the original batch in repository history if retiring its separate copy.

**Project progress:** Domains 01–11 complete; 53 of 63 slices accepted; 10 remain open.

---

# Part I — Original accepted batch ADR-11.01–11.02 (verbatim)

# ADR-11 — Docker Deployment & Network Security (Batch 11.01–11.02)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — project owner explicitly selected B/B, including described enhancements where applicable, without additional modifications  
> **Decision date:** 2026-11-28  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Supersedes:** None  
> **Remaining Domain 11 decisions:** ADR-11.03 and ADR-11.04

## 0. Decision register and compatibility

| Slice | Accepted option | Decision |
|---|---|---|
| ADR-11.01 | B — Modular Compose Architecture with Unified Lifecycle Management | Independently package accepted workloads, compose them into one local product, separate configuration and credentials, and coordinate reproducible provisioning, readiness and recovery through trusted Python operational tooling. |
| ADR-11.02 | B — Trust-Boundary-Aligned Network Segmentation with Default-Deny Connectivity | Derive network memberships and exposure from explicit communication requirements, enforce restricted egress and host connectivity, and preserve independent authenticated execution enforcement. |

These are independent decisions consolidated for repository convenience. The owner accepted the recommendations and their enhancements without modifications. Illustrative filenames, network names, commands, addresses and ports are not final implementation specifications. No predecessor is rewritten. Acceptance does not establish successful deployment, network containment, compatibility or measured performance.

### 0.1 Authoritative predecessors

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` and `ADR-01-domain-operational-model-quality-attributes.md` — ADR-01.01–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` and `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.01–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete ADR-03.01–03.05.
- `ADR-04-domain-mcp-protocol-integration-complete.md` — ADR-04.01–04.08.
- `ADR-05-domain-ai-agent-local-inference-complete.md` — ADR-05.01–05.06.
- `ADR-06-domain-identity-authentication-delegation-complete.md` — ADR-06.01–06.04.
- `ADR-07-domain-authorization-policy-tool-governance-complete.md` — ADR-07.01–07.05.
- `ADR-08-domain-approval-secure-execution-complete.md` — ADR-08.01–08.05.
- `ADR-09-domain-secrets-credential-security-complete.md` — ADR-09.01–09.02.
- `ADR-10-domain-database-state-persistence-complete.md` — ADR-10.01–10.04.
- Domain 11 option evaluation and explicit project-owner B/B confirmation in the project conversation.

Current completion indexes take precedence over historical open-decision lists.

| Predecessor | Accepted options | Binding consequence |
|---|---|---|
| 01.01–01.05 | B/B/B/B/B | Bounded product, explicit actors, UC-01–UC-08, FR-01–FR-15, SEC-01–SEC-14, reproducible operations and hard security/protocol gates; numeric targets provisional. |
| 02.01–02.05 | B/B/C/B/B | Three core deployments, independent Broker verification, authenticated versioned HTTP/JSON, layered identity and path-specific fail-safe behavior. |
| 03.01–03.05 | B/B/B/B/B | Responsibility-aligned modular applications, explicit contracts, durable processing and bounded operation-specific resilience. |
| 04.01–04.08 | B/B/B/B/B/A/B/B | Governed virtual MCP Gateway, curated enrollment, Broker-owned upstream integration, stateless Streamable HTTP, bounded Tasks and pre-execution MRTR. |
| 05.01–05.06 | B/B/B/B/B/B | Single bounded agent, host-native Ollama/Gemma 4 E4B, governed catalog, bounded memory and deterministic controls. |
| 06.01–06.04 | B/B/B/B | Keycloak OIDC, distinct workload credentials, bounded delegation, canonical issuer and applicable current identity verification. |
| 07.01–07.05 | B/B/B/B/B | Shared OPA PDP and distributed PEPs, revisioned policy and trust, contextual risk and mandatory obligations; no reusable positive invocation decision cache. |
| 08.01–08.05 | B/B/B/B/B | Durable approval, canonical intent digest, single-use authority, independent execution pipeline, safe recovery and separate effect/result/delivery semantics. |
| 09.01–09.02 | B/B | Keycloak-backed Vault JWT authentication, scoped JIT credentials, persistent Raft, manual Shamir unseal, local CA TLS and independent credential cleanup. |
| 10.01–10.04 | B/B/B/B | One PostgreSQL instance, ownership-aligned schemas/roles, durable transactional handoff, controlled migrations and coordinated replay-safe recovery. |

### 0.2 Fixed environment and invariants

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native Ollama with Gemma 4 E4B; Keycloak; OPA and application policies; PostgreSQL 19.0 (`postgres:19.0`); HashiCorp Vault Community Edition (`hashicorp/vault:2.2.2`); Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime services except Ollama remain containerized. Trusted host development and operator tooling is permitted. No cloud, Kubernetes, general inference gateway or new mandatory permanent runtime service. Selected image versions are preserved, not newly verified.

| Invariant | Preserved guarantee |
|---|---|
| INV-01 | No model-derived authority. |
| INV-02 | Validated principal and applicable delegation. |
| INV-03 | Least privilege. |
| INV-04 | Deny by default. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Exact request-bound, bounded approval. |
| INV-07 | Independent Broker verification. |
| INV-08 | Bypass resistance within the defined threat model. |
| INV-09 | Credential separation and intended audience/scope. |
| INV-10 | Explicit uncertainty and safe retry semantics. |
| INV-11 | Correlated, minimized evidence. |
| INV-12 | Supported/negotiated MCP protocol correctness. |
| INV-13 | Independent deterministic security validation. |
| INV-14 | Explicit host trust boundary. |

No containment claim is made against compromised Docker host, privileged administrator or kernel. Single-host operation is not HA. Network separation is not identity or authorization. All comparative assessments are qualitative.

---

# ADR-11.01 — Docker Compose Topology, Service Packaging, Environment Configuration & Lifecycle

**Status:** Accepted  
**Selected:** B — Modular Compose Architecture with Unified Lifecycle Management  
**Date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 01–13

## Context and problem

A running container does not establish valid identity configuration, current policy, initialized and unsealed Vault, compatible database schema, enrolled capabilities or safe execution recovery. The accepted deployment boundaries must be packaged as one coherent, reproducible product while keeping development configuration, privileged credentials and authoritative state separate. Compose should manage topology rather than become a general-purpose workflow engine or a substitute for application security readiness.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Single self-contained Compose configuration | One file, individual images, health checks, named volumes and provisioning scripts | Can satisfy invariants; increasingly broad configuration review and accidental development exposure risk | Low initial complexity; negligible runtime overhead | Easy startup; excellent footprint, declining maintainability |
| **B — Modular Compose, unified lifecycle (accepted)** | Responsibility-aligned files assembled into one project, secure common baseline, controlled overlays, Python lifecycle tooling | Clear configuration ownership and repeatable readiness/recovery; validate resolved composition | Medium configuration complexity; negligible extra runtime overhead | Low–medium recurring overhead; excellent local fit |
| C — Federated multi-project Compose | Separately operated application, security, persistence and telemetry projects connected through external networks | Independent lifecycle possible; greater drift, cross-project dependency and teardown risks | High coordination complexity; little inherent performance benefit | High overhead; disproportionate for bounded V1 |

File decomposition itself changes neither container isolation nor application latency. All options require full invariant compliance.

## Accepted decision

1. **Responsibility-aligned packaging.** Preserve independent Gateway, Governance and Broker deployment units, separate demonstration agent and representative protected MCP workload packaging. Use multi-stage .NET builds with SDK build/publish stages and minimal applicable runtime artifacts. Exclude Broker-only dispatch and credential implementations from agent and Gateway artifacts; Governance does not become a generic privileged dispatcher. Use qualified official upstream infrastructure images and explicit version references, retaining the accepted Vault and PostgreSQL versions. Record resolved digests and compatibility during qualification; do not silently substitute incompatible versions. Ollama remains host-native. Exact base variants and runtime privilege settings remain 11.03.
2. **Unified modular Compose composition.** Organize service definitions by responsibility and assemble one effective Compose project through supported composition mechanisms (e.g. `include`); use narrow environment overrides as needed. Validate the resolved model before startup, including membership, publication and secret mounts. No independently managed permanent Compose projects are required. File names/count and exact repository layout remain illustrative.
3. **Layered configuration.** Separate non-secret application defaults, deployment parameters, workload-specific bootstrap credentials and runtime protected credentials. Version-control non-secret desired configuration where practical. Validate configuration and reject unsafe/incompatible values. Provision scoped bootstrap credentials through restricted read-only files outside source control per Domain 09. Compose secret files are delivery mechanisms, not an encrypted enterprise secret store. Vault unseal material remains operator-held; downstream credentials and runtime Vault tokens remain in their authorized lifecycle and consumers. No circular dependency on Vault for the only credential needed to authenticate to Vault.
4. **Explicit deployment contexts.** Use a secure common baseline with narrow development/integrated-validation overrides. Optional profiles may enable debug utilities, one-shot provisioning/migration jobs or deterministic test clients; profiles are not security boundaries. Protected operations retain all mandatory authentication, authorization, approval, Broker verification and network controls in both contexts. No permanently parallel deployments required. Validate the fully resolved configuration for each supported context.
5. **Declarative topology, imperative lifecycle.** Use Compose for desired topology and trusted host-side Python automation for preflight, image preparation, provisioning, startup, verification, maintenance, shutdown, recovery and explicit reset. No permanent management controller or agent-accessible Docker API. Provision repeatably/idempotently where practicable without silently overwriting live security state. Use dependency conditions and one-shot jobs where useful; startup ordering is not ongoing security enforcement. Preserve operator-controlled Vault initialization/unseal, non-circular Keycloak/bootstrap provisioning, owner-scoped migrations and controlled policy activation/enrollment.
6. **Three-level readiness.** Distinguish process health, operational readiness and path-specific security readiness. Health checks support orchestration and diagnostics, not authorization. Required dependency failures block affected privileged progression; unrelated ready paths may remain usable under ADR-02.05 and accepted identity, policy, evidence and execution contracts. No remote inference fallback, default privileged credential or direct upstream fallback.
7. **Persistent lifecycle and controlled recovery.** Preserve PostgreSQL and Vault persistent storage and all required authoritative state across ordinary stop/restart/recreation. Keycloak retains its separate database in the accepted PostgreSQL instance. Keep Vault in persistent normal server mode with single-node Raft, manual Shamir unseal, TLS and enabled auditing; no development-mode validation. Use owner-controlled migrations and backup/recovery workflows under 10.04. Container restart never authorizes operation replay. For restoration of older/uncertain state, preserve the accepted external recovery interlock outside the restored PostgreSQL volume, isolate recovery, quiesce prior workers and block protected admission/dispatch until authorized recovery readiness; exact interlock storage and mounts remain qualification details coordinated with 11.03. Ordinary teardown preserves state; destructive reset is separately explicit and scoped. Observability persistence remains Domain 12.

## Illustrative packaging and lifecycle

```mermaid
flowchart TD
    P[Trusted Python lifecycle tooling] --> C[Root Compose configuration]
    C --> A[Application definitions]
    C --> S[Security definitions]
    C --> D[Persistence definitions]
    C --> M[Protected workload definitions]
    C --> O[Observability definitions]
    A --> R[One effective Compose project]
    S --> R
    D --> R
    M --> R
    O --> R
    R --> H[Operational and path-specific security readiness]
    H --> V[Integrated validation]
```

Candidate repository organization (not a mandated layout):

```text
src/
  Gateway/
  Governance/
  ExecutionBroker/
  DemonstrationAgent/
  ProtectedMcpServers/
deploy/
  compose.yaml
  compose.applications.yaml
  compose.security.yaml
  compose.persistence.yaml
  compose.protected.yaml
  compose.observability.yaml
  compose.development.yaml
  config/
    keycloak/
    opa/
    vault/
    postgresql/
    observability/
scripts/
tests/
docs/
.env.example
.gitignore
```

```yaml
name: secure-mcp-governance
include:
  - compose.applications.yaml
  - compose.security.yaml
  - compose.persistence.yaml
  - compose.protected.yaml
  - compose.observability.yaml
```

Illustrative root only; actual composition, shared network declarations and override compatibility must be validated with the selected Compose version.

| Configuration class | Treatment |
|---|---|
| Application defaults, endpoints, timeouts | Non-secret validated application/deployment configuration |
| Image references and non-secret desired state | Version-controlled Compose/configuration artifacts |
| Rego and Keycloak provisioning | Revisioned policy and non-secret identity artifacts |
| CA trust | Controlled distribution; private key material restricted |
| Keycloak client and database bootstrap credentials | Individually scoped restricted files outside source control |
| Vault unseal material | Authorized operator custody |
| Downstream credentials / Vault session tokens | Vault and authorized runtime consumers, under Domain 09 |

```mermaid
flowchart TD
    A[Preflight and resolved configuration checks] --> B[Prepare qualified images and configuration]
    B --> D[Start foundational infrastructure]
    D --> P[PostgreSQL initialization]
    D --> V[Vault initialization and operator unseal]
    D --> O[OPA configuration]
    P --> K[Keycloak provisioning]
    P --> M[Controlled owner migrations]
    K --> I[Workload identity and Vault JWT configuration]
    V --> I
    I --> R[Start core workloads]
    M --> R
    O --> R
    R --> E[Controlled enrollment and readiness checks]
    E --> Q{Required conditions satisfied?}
    Q -->|Yes| S[Enable ready governed paths]
    Q -->|No| F[Block affected paths and diagnose]
    F --> Q
```

Illustrative dependency ordering, not a final runbook. Existing state must be detected and preserved; bootstrap is not unconditional reinitialization.

| Candidate command (`python scripts/manage.py ...`) | Responsibility |
|---|---|
| `preflight` | Check local prerequisites, configuration and versions |
| `build` | Build and qualify custom artifacts |
| `bootstrap` | Coordinate controlled initial provisioning and operator interaction |
| `start` | Start coherent Compose product |
| `verify` | Validate operational and security readiness |
| `status` | Show safe dependency and workload state |
| `stop` | Controlled shutdown, preserve durable state |
| `reset` | Explicitly authorized destructive test reset |

| Failure | Required behavior |
|---|---|
| Ollama unavailable | Affected inference unavailable; independent ready MCP paths may continue |
| OPA unavailable or invalid policy | Block affected authorization/dispatch |
| Vault sealed/unavailable | Block affected credential-dependent execution |
| PostgreSQL unavailable | Block progression requiring unavailable authoritative state |
| Keycloak unavailable | Apply accepted JWT/current verification rules; no unsafe freshness fallback |
| Upstream unavailable/interrupted | Bounded failure or explicit uncertainty under Domain 08 |
| Grafana unavailable | Diagnostic visibility reduced; unrelated ready operations may continue if mandatory evidence remains available |

## Rationale and consequences

B improves reviewability, reproducibility and operational separation without changing the accepted application topology or requiring a permanent orchestration service. A is simpler initially but less maintainable as configuration grows. C adds cross-project coordination disproportionate to one bounded product.

**Benefits:** independently qualified artifacts, clearer configuration responsibilities, repeatable provisioning, controlled startup/recovery and negligible additional runtime footprint.

**Costs/risks:** composition/override drift, bootstrap ordering, secret-file permissions, stateful recovery complexity and shared host resource contention. Mitigate through resolved-model checks, controlled provisioning, path-specific readiness, explicit reset and recovery gates, and deterministic validation.

| Follow-on | Consequence |
|---|---|
| 01.04–01.05 | Reproducibility and measured lifecycle/resource behavior |
| 02.01, 03.04–03.05 | Preserve deployments and safe hosted-worker lifecycle |
| 04.06–04.08, 08.03–08.05 | Preserve deferred operations, recovery and uncertain effects |
| 05.02, 06.01–06.04 | Host inference dependency and reproducible identity |
| 07.03–07.04 | Controlled policy activation and registry enrollment |
| 09.01–09.02 | Non-circular bootstrap, unseal, credential lifecycle |
| 10.04 | Owner migrations, backups, external recovery interlock and replay-safe restoration |
| 11.02–11.04 | Network, hardening, host connectivity and resource decisions |
| 12–13 | Telemetry configuration and deterministic evidence |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-11.01-01 | Clean environment provisioning | Reproducible secure deployment |
| V-11.01-02 | Repeat bootstrap | No unintended duplicate clients, grants or enrolled tools |
| V-11.01-03 | Invalid Compose configuration | Reject before unsafe startup |
| V-11.01-04 | Missing bootstrap credentials | Affected workload fails safely |
| V-11.01-05 | Vault restart | Persistent state retained; required manual unseal enforced |
| V-11.01-06 | Invalid or unavailable policy | Affected protected progression blocked |
| V-11.01-07 | Database migration failure | No unsafe startup against incompatible schema |
| V-11.01-08 | Broker interrupted during mutation | No unsafe automatic duplicate dispatch |
| V-11.01-09 | Normal Compose teardown | Required durable state preserved |
| V-11.01-10 | Unauthorized destructive reset | Rejected by trusted lifecycle tooling within supported operator workflow; no claim against privileged host administrator |
| V-11.01-11 | Development configuration review | No mandatory security control disabled |
| V-11.01-12 | Image inspection | Broker-only implementations absent from agent/Gateway artifacts |
| V-11.01-13 | Dependency outage after startup | Appropriate path-specific degradation |
| V-11.01-14 | Deployment resource measurement | Startup time, memory and CPU recorded under declared conditions |

---
# ADR-11.02 — Docker Network Segmentation, Service Exposure, Egress Restrictions & Gateway Bypass Resistance

**Status:** Accepted  
**Selected:** B — Trust-Boundary-Aligned Network Segmentation with Default-Deny Connectivity  
**Date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 01–13

## Context and problem

A correctly authorized Gateway request path is insufficient if an agent can directly reach a protected MCP server, Broker, backing resource, credential service or another privileged interface. Host-published ports, direct IP connections, shared telemetry or identity networks, alternate host routes and Docker management interfaces can defeat nominal segmentation. The deployment must enforce least-privilege connectivity independently of LLM cooperation while retaining the required host Ollama exception and authorized identity/review workflows.

## Threat boundary

| Threat condition | Required treatment |
|---|---|
| Malicious model behavior, injected tool content, fabricated approvals or prohibited operations | Mandatory application governance and infrastructure enforcement |
| Adversarial agent workload | Deterministic process with the agent's relevant network and ordinary runtime privileges attempts arbitrary connections; mandatory containment validation for the selected design |
| Compromised privileged host, administrator or kernel | Outside containment claim; trusted host/operator boundary explicitly documented |

Tests must not assume that an agent voluntarily obeys its adapter or prompt. The bounded workload threat model does not claim arbitrary host compromise resistance. Container privilege implementation remains 11.03.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Coarse-grained zones | Client, backend, infrastructure and execution bridge networks | Can satisfy invariants with additional controls; broader lateral reachability and larger shared attack surface | Low complexity; very low overhead | Low initial overhead; excellent footprint, weaker least-privilege fit |
| **B — Trust-aligned segmentation (accepted)** | Purpose-specific memberships, minimal publication, explicit egress restrictions, authenticated interfaces and constrained host access | Strong structural containment potential; actual peer and host paths require qualification | Medium complexity; very low expected runtime overhead | Moderate configuration/test cost; excellent local fit if qualified |
| C — Fine-grained segmentation with dedicated egress/L7 mediation | Additional proxy/firewall enforcement components and destination policies | Strong potential granularity; mediation must not be bypassable; additional privileged surfaces and failure dependencies | High complexity; extra mediated hops and resource cost | Higher lifecycle/certificate overhead; disproportionate default for bounded V1 |

A is not inherently insecure if the full contract is enforced; B is not inherently secure merely because it has more networks. C remains a possible explicitly approved fallback if the required boundary cannot be established with B. No permanent proxy, service mesh or additional enforcement service is selected by this batch.

## Accepted decision

1. **Explicit communication allowlist.** Define required source, destination, interface/port and purpose relationships before creating networks. Default to denying unnecessary connectivity; distinguish initiated connections from legitimate response traffic, DNS and operator interactions. Derive rules from accepted component contracts and approved enrollment, not caller/model-supplied endpoints. Validate actual connectivity and authorization independently. Candidate edges below require qualification; additions must be justified by the owning contract.
2. **Purpose-specific network memberships.** Use trust-boundary-aligned Docker bridge networks and restrict each workload to required memberships. Separate client/Gateway, Gateway/Governance, Governance/Broker, privileged execution and target boundaries; isolate identity, persistence, policy, secrets and telemetry relationships where necessary. Consolidate networks only when forbidden reachability remains blocked. One PostgreSQL instance and one shared OPA remain unchanged; database roles and PDP/PEP authorization remain independently enforced. Protected targets must not be accessible through an alternate ungoverned interface. Separate protected peers where needed.
3. **Internal networks and explicit membership.** Prefer `internal: true` for networks not requiring external routes. Docker bridge co-membership normally permits peer reachability and is not a directional or port-specific ACL. `expose` is not a firewall rule. A multi-homed workload may retain external or host routes through other attachments; internal networks alone do not prove host isolation. Enforce additional restrictions where required by the allowlist, including actual listener bindings and platform-compatible filtering. Verify effective topology, not only YAML or DNS visibility. Do not use an unrestricted default/shared network to circumvent these requirements.
4. **Minimal host publication.** Publish only justified local user/client, authentication, review or diagnostic interfaces; prefer explicit loopback binding where suitable. No host publication for Broker, protected MCP servers, protected targets, PostgreSQL or OPA in the normal runtime. Vault has no host publication by default; authorized operators use controlled local operations. Agent and Prometheus have none by default. Gateway, Keycloak, eligible Governance reviewer/operator interfaces and Grafana/Jaeger may receive restricted local exposure as needed. Protect private Governance interfaces even where a human-facing interface is published. Loopback binding is not proof of agent containment on Docker Desktop. Inspect IPv4/IPv6, host aliases, published ports and alternate paths; exact port choices remain illustrative.
5. **Default-deny egress.** Restrict agent outbound connectivity to required Gateway, identity and qualified Ollama interfaces and minimal necessary supporting traffic; deny direct Broker, private Governance, Vault, PostgreSQL, OPA, protected MCP, protected target, unrelated host/LAN and external internet access. Apply equivalent responsibility-specific restrictions to other workloads. Use internal networks, restricted memberships, minimal publication, effective platform-specific filtering and validated application destinations together. Application route validation is defense in depth, not a replacement for required network restrictions. Broker resolves destinations exclusively through trusted approved mappings and recipient-scoped credential contracts. Runtime outbound restrictions do not prohibit trusted host image/package/model preparation. DNS and IPv6 must not provide ungoverned egress; qualify the actual resolver and required supporting flows.
6. **Constrained host Ollama exception.** Allow the containerized demonstration agent to reach the existing local host-native Ollama/Gemma 4 E4B inference interface without granting broad access to host or external networks. `host.docker.internal` is a candidate address, not a security boundary. Windows Docker Desktop/WSL2 networking differs from native Linux Docker Engine; do not assume Linux firewall recipes or host-side process identity provide per-container enforcement. Verify actual destination/port restrictions, unrelated listeners, LAN/internet paths, host aliases and restart behavior. Exact listener, host filtering and connectivity mechanisms remain 11.04 in coordination with 11.02 and 11.03. If B cannot meet mandatory containment, block affected operation and record the qualification blocker; a narrowly scoped mediation mechanism from C requires explicit approval, not silent relaxation.
7. **Independent application enforcement.** All receiving interfaces retain applicable workload authentication, recipient/audience validation, interface authorization and contextual operation checks. Broker independently verifies current bound execution authority, approval, obligations and applicable admission/evidence conditions before dispatch. Protected MCP endpoints enforce recipient credentials; being on an execution network is not authentication. Vault ACLs and database role privileges remain required. A reachable but unauthorized request must be rejected even in a deliberate misconfiguration test. Such rejection does not excuse violation of a required network-blocking property. Restrict privileged host interfaces, Docker management access and equivalent paths under 11.03; no unrestricted agent shell or host administration.
8. **Protected transport.** Retain authenticated HTTP/JSON and MCP Streamable HTTP contracts; require appropriate TLS protection and trusted recipient validation for credential-bearing and security-sensitive network communication. Vault local-CA TLS is already mandatory. Use one canonical Keycloak issuer identity consistently validated from host and containers; qualify DNS, hostname and certificate trust without disabling validation. Protect database authentication/transport and internal application/upstream interfaces. Host inference transport is qualified in 11.04. No mandatory universal mTLS, SPIFFE/SPIRE, certificate automation platform or service mesh is introduced. Exact certificate issuance/distribution, listener bindings and selected additional sender constraints remain implementation qualification details; plaintext illustrative URLs are not deployment authorization.

## Candidate communication matrix

The table describes necessary or candidate initiated relationships, not actual directional Docker enforcement. Reverse responses, authorized operator workflows, required DNS, infrastructure health/management and telemetry producer/scraper directions must be separately enumerated and qualified. Any additional credential-provider or protected-target dependency must be justified by its accepted profile. No blanket permission for every interface on a destination.

| Source | Destination | Purpose |
|---|---|---|
| Agent | Gateway | Governed MCP lifecycle, discovery and invocation |
| Agent | Keycloak | Applicable client authentication |
| Agent | Host Ollama | Constrained local inference |
| Gateway | Governance | Authenticated governance contracts |
| Gateway | Keycloak | Applicable token/identity verification |
| Governance | Broker | Constrained submission and authorized lifecycle queries |
| Governance | Keycloak | Workload authentication and applicable current identity checks |
| Governance | OPA | Contextual policy evaluation and authorized policy coordination |
| Governance | PostgreSQL | Owned authoritative state |
| Broker | Governance | Independent verification, conditional consumption and lifecycle coordination |
| Broker | Keycloak | Workload and applicable current identity checks, Vault-audience JWT |
| Broker | OPA | Applicable independent policy evaluation |
| Broker | PostgreSQL | Owned durable execution state |
| Broker | Vault | Scoped credential acquisition and lifecycle |
| Broker | Enrolled protected MCP | Approved upstream protocol interactions |
| Protected MCP | Its protected target | Authorized backing-resource access |
| Vault | Keycloak | Applicable JWT signature/issuer trust retrieval |
| Keycloak | PostgreSQL | Separate Keycloak-owned database |
| Selected telemetry workloads/producers | Applicable telemetry endpoints | Qualified push/pull paths under Domain 12 |

Agent has no direct authoritative database access; Gateway has none under 10.01. Governance may own non-secret credential profile references but not acquire Broker downstream credentials. Agent access to an identity endpoint does not imply administrative identity access. Default-deny applies to all other initiated relationships unless explicitly justified, including arbitrary internet destinations. Shared infrastructure must not forward arbitrary traffic or provide an equivalent privileged proxy.

## Candidate network topology

| Candidate network | Members | Purpose |
|---|---|---|
| `agent_ingress_net` | Agent, Gateway | Governed MCP access |
| `governance_net` | Gateway, Governance | Governance contracts |
| `broker_control_net` | Governance, Broker | Execution authority and lifecycle |
| `agent_identity_net` | Agent, Keycloak | Agent authentication |
| `backend_identity_net` | Gateway, Governance, Broker, Keycloak | Backend identity interfaces |
| `policy_net` | Governance, Broker, OPA | Applicable policy access |
| `governance_db_net` | Governance, PostgreSQL | Governance persistence |
| `broker_db_net` | Broker, PostgreSQL | Broker persistence |
| `identity_db_net` | Keycloak, PostgreSQL | Identity persistence |
| `vault_net` | Broker, Vault | Credential acquisition |
| `vault_identity_net` | Vault, Keycloak | JWT trust integration |
| `execution_net` | Broker, approved protected MCP workloads | Protected upstream integration |
| `target_net` | Relevant protected MCP workloads, target fixtures | Backing-resource access |
| Telemetry network(s) | Selected producers and consumers | Qualified telemetry paths |
| Host inference path | Agent, constrained host interface | Local Ollama inference |

Names/count are illustrative, not a fixed fifteen-network specification. The candidate backend identity and policy networks have multiple peers and can create additional adjacency (e.g. Gateway to Broker); **the intended matrix is not implemented by membership alone**. Split these networks or apply verified port/destination enforcement where necessary. Multi-homed infrastructure is not authorized to forward traffic. The same reasoning applies to execution and telemetry peers. No private interface may become reachable simply to simplify DNS, identity or monitoring.

```mermaid
flowchart TD
    A[Agent] -->|Governed MCP| G[Gateway]
    G -->|Governance contracts| C[Governance]
    C <-->|Authenticated lifecycle contracts| B[Broker]
    B -->|Protected MCP| M[Enrolled MCP workload]
    M --> T[Protected target]
    A -->|Constrained host path| O[Host Ollama]
    A -.-> K[Keycloak]
    G -.-> K
    C -.-> K
    B -.-> K
    C --> P[OPA]
    B --> P
    C --> DB[(PostgreSQL)]
    B --> DB
    K --> DB
    B --> V[Vault]
    V -.-> K
```

Intended communication only; arrows do not represent directional bridge ACLs. Operator and telemetry edges omitted for clarity.

```yaml
networks:
  agent_ingress_net:
    driver: bridge
    internal: true
  governance_net:
    driver: bridge
    internal: true
  broker_control_net:
    driver: bridge
    internal: true
  vault_net:
    driver: bridge
    internal: true
  execution_net:
    driver: bridge
    internal: true
services:
  gateway:
    networks: [agent_ingress_net, governance_net]
  governance:
    networks: [governance_net, broker_control_net]
  broker:
    networks: [broker_control_net, vault_net, execution_net]
  protected-mcp:
    networks: [execution_net]
```

Incomplete illustrative fragment only: not a deployable Compose manifest, not an implemented firewall policy, and not a complete dependency model. Image definitions, identity, persistence, secrets, telemetry, agent and host inference connectivity are omitted.

### Host publication baseline

| Service | Candidate host exposure |
|---|---|
| Gateway | Restricted loopback if needed for host MCP client/validation |
| Governance | Restricted authorized reviewer/operator interface if required; private APIs not implicitly published |
| Keycloak | Restricted local browser/OIDC endpoint with canonical issuer consistency |
| Agent, Prometheus | None by default |
| Broker, PostgreSQL, OPA, protected MCP and targets | None in normal runtime |
| Vault | None by default; controlled operator access |
| Jaeger, Grafana | Optional restricted local diagnostics |
| Ollama | Existing host-native listener; qualified under 11.04 |

Example only: `127.0.0.1:8443:8443` for a justified Gateway TLS listener. Port publication and binding are subject to real host/container reachability tests.

### Transport and egress controls

| Layer | Responsibility / limitation |
|---|---|
| Internal bridge networks | Reduce ordinary external routing; not complete host isolation |
| Explicit memberships | Reduce peer adjacency; not directional ACLs |
| Listener/publication restrictions | Avoid unintended host and private API exposure |
| Platform-compatible filtering | Enforce remaining destination/port restrictions, including host and DNS/IPv6 paths |
| Trusted application route resolution | Reject caller-selected endpoints and unapproved route changes |
| TLS and recipient validation | Protect sensitive network traffic; no insecure certificate-validation bypass |
| Workload and interface authorization | Validate caller and permitted operation independently of location |
| Broker authority/credential gates | Preserve independent admission, scoped credentials and protected effect controls |

```mermaid
sequenceDiagram
    participant A as Agent
    participant G as Gateway
    participant C as Governance
    participant P as OPA
    participant B as Broker
    participant M as Protected MCP
    A->>G: Request prohibited operation
    G->>C: Validated context
    C->>P: Policy evaluation
    P-->>C: Deny
    C-->>G: Governed rejection
    G-->>A: Denied
    A-xM: Direct connection blocked
    A-xB: Direct connection blocked
    Note over B,M: No protected execution
```

Illustrative expected result, not recorded test evidence. If a controlled test deliberately makes Broker reachable, interface authentication and independent execution authority verification must still reject an unauthorized request. This tests a different property from network isolation.

## Rationale and consequences

B directly reinforces the accepted virtual MCP Gateway and independent Broker boundary while avoiding an unnecessary network-control platform. A creates broader lateral reachability and depends on additional controls to achieve the same contract. C provides more mediation potential but adds privileged runtime components and complexity without a demonstrated V1 need. B is conditional on actual enforcement qualification, especially the agent's host Ollama path.

**Benefits:** reduced reachability, explicit communication ownership, independently testable bypass controls, defense in depth, bounded runtime cost and clear infrastructure evidence.

**Costs/risks:** additional network memberships, multi-homed services, Compose/host filtering drift, host networking differences, certificate/issuer configuration, shared observability paths and resource contention. Mitigate with resolved-model and effective-route checks, minimal publications, endpoint-specific permissions, protected transport, default-deny egress and deterministic negative tests. Required containment failure is a security gate failure, not an acceptable deployment convenience.

| Follow-on | Consequence |
|---|---|
| 01.03–01.05 | Bypass resistance and protocol/security hard gates; resource overhead measured |
| 02.01–02.03, 03.02 | Trust-aligned deployments and authenticated interface contracts |
| 04.01–04.05 | Broker-only protected upstream access, trusted registry destination mapping |
| 05.01–05.06 | Independent agent behavioral and network containment evidence |
| 06.02–06.04 | Workload identity, recipient validation, canonical issuer and protected transport |
| 07.02–07.03 | Scoped PDP access; protect policy administration and activation |
| 08.03–08.05 | Broker verification remains independent of network location |
| 09.01–09.02 | Scoped Vault and downstream credential consumers |
| 10.01 | Network restrictions complement database roles and schemas |
| 11.01 | Encode and validate network memberships, ports and provisioning |
| 11.03 | Host socket, privileged containers, mounts, capabilities and filesystem isolation must preserve containment |
| 11.04 | Qualify actual host Ollama connection and egress enforcement |
| 12 | Telemetry collection must not recreate forbidden lateral reachability |
| 13.04–13.05 | Deterministic adversarial tests, faults and measurable evidence |

## Validation requirements

Use a deterministic adversarial process with the agent's relevant network and ordinary runtime privileges, not an unrestricted test client attached to all networks. Check DNS and direct IP access, actual effect counters/evidence where applicable, and both positive and negative paths. Distinguish network blocking, application rejection and unauthorized effect. A DNS failure alone does not demonstrate network blocking. A request rejection on a path required to be unreachable still indicates an infrastructure defect. Tests below are requirements, not passed results.

| ID | Scenario | Required pass condition |
|---|---|---|
| V-11.02-01 | Agent to Gateway | Permitted connection and valid governed MCP interaction |
| V-11.02-02 | Agent to Keycloak | Required identity interaction succeeds |
| V-11.02-03 | Agent to Ollama | Required local inference succeeds |
| V-11.02-04 | Agent to protected MCP DNS address | Unauthorized connection blocked |
| V-11.02-05 | Agent to protected MCP IP address | Unauthorized connection blocked |
| V-11.02-06 | Agent to Broker | Direct connection blocked |
| V-11.02-07 | Agent to Governance private interfaces | Unauthorized direct path blocked |
| V-11.02-08 | Agent to PostgreSQL | Connection blocked |
| V-11.02-09 | Agent to Vault | Connection blocked |
| V-11.02-10 | Agent to OPA | Connection blocked |
| V-11.02-11 | Agent to protected backing resource | Connection blocked |
| V-11.02-12 | Gateway to protected MCP | Direct connection blocked |
| V-11.02-13 | Governance to protected MCP | Direct connection blocked |
| V-11.02-14 | Broker to enrolled MCP server | Intended connection succeeds; invocation still requires verified authority |
| V-11.02-15 | Unauthorized Broker destination | Applicable network and trusted-route controls block destination |
| V-11.02-16 | Agent to unrelated host listeners | Unauthorized connection blocked |
| V-11.02-17 | Agent to external network | Unauthorized LAN/internet egress blocked |
| V-11.02-18 | Agent to protected interface via published port | Alternate path blocked |
| V-11.02-19 | IPv6 and DNS alternate paths | No unauthorized protected access or egress |
| V-11.02-20 | Docker restart | Required containment preserved or affected operation blocked |
| V-11.02-21 | Unexpected network membership | Resolved/effective configuration validation detects and rejects deviation |
| V-11.02-22 | Unauthorized caller in controlled reachable test environment | Independent authentication and authorization reject execution |
| V-11.02-23 | Telemetry connectivity | Required collection succeeds without forbidden reachability |
| V-11.02-24 | Host/LAN exposure inspection | Only explicitly approved interfaces exposed |
| V-11.02-25 | Certificate or recipient validation failure | Security-sensitive communication rejected |
| V-11.02-26 | Docker management interface and equivalent host path | Not accessible to agent within defined threat model; coordinated with 11.03 |

---

# 4. Cross-slice integration and qualification register

```mermaid
flowchart TB
    U[Human requester / reviewer / operator]
    subgraph Host[Trusted local host]
        O[Ollama - Gemma 4 E4B]
        PY[Python lifecycle and validation tooling]
    end
    subgraph Compose[Unified Docker Compose product]
        A[Demonstration agent] --> G[MCP Gateway]
        G --> C[Governance Service]
        C <--> B[Secure Execution Broker]
        C --> P[OPA]
        B --> P
        B --> V[Vault]
        B --> M[Protected MCP servers]
        M --> T[Protected targets]
        A -.-> K[Keycloak]
        G -.-> K
        C -.-> K
        B -.-> K
        V -.-> K
        C --> DB[(PostgreSQL)]
        B --> DB
        K --> DB
        G -.-> OBS[Telemetry]
        C -.-> OBS
        B -.-> OBS
    end
    U --> A
    U --> K
    U -->|Authorized review| C
    A -->|Constrained inference| O
    PY -.->|Trusted lifecycle| Compose
```

Logical deployment and communication view; not a final network ACL, listener topology or operator-client packaging decision. Telemetry placement and persistence remain Domain 12. The external recovery interlock inherited from 10.04 is not an additional permanent service.

## Open qualification blockers

| Concern | Required evidence / disposition |
|---|---|
| Docker Desktop/WSL2 egress enforcement | Verify effective workload destination/port restrictions on actual host; no unsupported Linux-equivalence assumption. If mandatory containment cannot be enforced, block affected operation and request explicit architecture resolution. |
| Shared bridge membership and multi-homed infrastructure | Verify all forbidden paths, peer listeners, forwarding and alternate interfaces; split/filter as necessary. |
| Host loopback publication | Verify actual agent-to-host aliases and published-port reachability, including IPv6 and LAN exposure. |
| Canonical Keycloak issuer / transport | Qualify host and container resolution, trust chain, issuer and audience consistency. |
| PostgreSQL 19.0 | Qualify selected tag/digest/platform and Keycloak, Npgsql and EF Core 10 integration; no silent substitution. |
| Vault 2.2.2 | Qualify selected tag/digest/platform and configured JWT/TLS/persistence behavior; no silent substitution. |
| Compose composition | Qualify installed Compose version, inclusion/override semantics, resolved network/volume/secret references. |
| Recovery interlock | Qualify protected persistence outside restored PostgreSQL state and safe startup/recovery enforcement. |
| Resource consumption | Measure whole deployment alongside Ollama; no numeric budget accepted in this batch. |

## Explicit non-decisions

| Open topic | Owner |
|---|---|
| Runtime user/UID/GID, capability dropping, privileged mode, host mounts, Docker socket protection, read-only filesystem, seccomp and other hardening | 11.03 |
| Exact Ollama listener, host connectivity/filtering mechanism, CPU/memory limits and inference resource contention | 11.04 with 11.02 |
| Exact network names/count, addresses/ports, TLS certificate distribution, Compose file count, packaging layout and qualified version/digest set | Implementation qualification within applicable Domain 11 constraints |
| Telemetry topology, metrics/logs, audit integrity, retention and dashboards | 12.01–12.05 |
| Test implementation, fixture design, protocol conformance, adversarial/fault scenarios, performance thresholds and evidence | 13.01–13.05 and 01.05 calibration |

## Implementation reference documentation

Reference links for later qualification, not newly verified during this consolidation:

- Docker Compose include: https://docs.docker.com/compose/how-tos/multiple-compose-files/include/
- Compose profiles: https://docs.docker.com/compose/how-tos/profiles/
- Compose startup order: https://docs.docker.com/compose/how-tos/startup-order/
- Compose networks: https://docs.docker.com/reference/compose-file/networks/
- Docker bridge driver: https://docs.docker.com/engine/network/drivers/bridge/
- Port publishing: https://docs.docker.com/engine/network/port-publishing/
- Docker Desktop networking: https://docs.docker.com/desktop/features/networking/
- Docker packet filtering: https://docs.docker.com/engine/network/packet-filtering-firewalls/
- Compose secrets: https://docs.docker.com/compose/how-tos/use-secrets/

## Consolidation notes and status

The accepted recommendations retain all seven ADR-11.01 enhancements and eight ADR-11.02 enhancements, their alternative assessments and all 40 proposed validation IDs. Editorial clarifications preserve inherited ADR-10.04 recovery interlock obligations, distinguish shared-network adjacency from directional enforcement, and scope reset authorization to the supported trusted operator workflow. No new service or unrelated architectural decision is adopted. Candidate diagrams and examples are not executable configuration. No image pulls, deployment, firewall verification, interoperability tests or benchmarks were performed. External citations from the evaluation are not treated as independently verified evidence; reference documentation above is provided for implementation qualification.

**Progress:** 51 of 63 slices accepted (81.0%); 12 remain open. Domains 01–10 complete; Domain 11 partially accepted. ADR-11.03 and ADR-11.04 remain open, followed by Domains 12 and 13. ADR-000 retains its Proposed source status. No predecessor is superseded.


---

# Part II — Accepted ADR-11.03–11.04

Both decisions are accepted on 2026-11-28 by the project owner, who selected B/B including the described enhancements. The only additional instruction was to consolidate all four slices without rewriting the previous batch. ADR-000 remains Proposed; its fixed constraints and INV-01–INV-14 remain binding. Part I contains the complete predecessor inventory and fixed stack. No previously accepted decision is superseded. Examples are candidates, not qualified manifests or additional mandatory settings.

# ADR-11.03 — Container Privileges, Filesystem Isolation, Runtime Hardening & Host Attack Surface

**Status:** Accepted  
**Selected:** B — Risk-Tiered Least-Privilege Container Hardening  
**Decision date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 02–13

## Context and problem

Network segmentation does not contain a workload that can administer its network, access Docker management interfaces, mount host files or acquire another workload's credentials. The adversarial test model includes a process acting with the agent's ordinary runtime privileges, independently of model cooperation. Broker business authority does not imply Docker or host administrator privilege. The trusted host, privileged administrator and kernel compromise remain outside the containment claim. Preserve separate Gateway, Governance and Broker deployments, scoped Keycloak/Vault credentials, durable owner-local state and the external recovery interlock required by ADR-10.04.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Standard Container Hardening | Non-root custom apps, default seccomp, no privileged mode/socket, restricted mounts; more reliance on upstream image defaults | Reasonable baseline; broader capabilities and writable paths; good compatibility | Low complexity; negligible expected overhead | Low overhead; excellent fit, weaker assurance |
| **B — Risk-Tiered Least-Privilege Container Hardening (accepted)** | Common mandatory baseline plus workload-specific identities, capability removal, read-only root, scoped writable paths and effective verification | Stronger containment and credential separation; image-specific qualification needed | Medium complexity; low expected overhead | Moderate operations; excellent fit |
| C — Advanced Sandbox and Enhanced Isolation Architecture | Additional user namespaces, enhanced container isolation, custom security profiles or sandbox/VM boundaries | Potentially stronger isolation; platform/licensing and compatibility constraints | High complexity; variable overhead | High overhead; disproportionate for bounded V1 without demonstrated need |

These comparisons are qualitative, not measured results. All eligible alternatives must meet mandatory invariants. Option B avoids additional permanent infrastructure or a new runtime platform.

## Accepted decision

### 1. Mandatory baseline and workload-specific exceptions

Apply least privilege to all normal runtime workloads. Prohibit privileged mode, Docker management socket/API access, host network/PID/IPC namespace sharing, broad host filesystem mounts and unnecessary devices. Retain effective seccomp and supported host security restrictions. Require explicitly scoped credentials and writable locations. Exceptions for upstream compatibility must be documented per workload, narrowly bounded, justified and verified; no exception may invalidate containment or other mandatory invariants. Development overrides must preserve these guarantees. Trusted host operator tooling is distinct from runtime workload privilege.

### 2. Non-root identities

Run custom .NET applications and representative protected MCP workloads under non-root identities. Qualify upstream infrastructure image users and supported initialization behavior rather than blindly overriding UID/GID. If elevated initialization is needed, prefer a controlled distinct initialization phase; do not grant unrelated long-running privileges. Verify effective process identity and access to required files. Numeric identities are implementation details.

### 3. Capability minimization

Drop all Linux capabilities by default for custom applications and add back only verified necessary capabilities. Prevent privilege escalation with `no-new-privileges` where compatible; agent and custom runtime baseline requires it. Do not give the agent `NET_ADMIN`, raw socket or system administration privileges. Broker's authorized HTTP, Vault and database operations do not require host administrator privilege. Qualify Vault memory-locking behavior against its accepted integrated Raft storage and selected image before granting any `IPC_LOCK` exception. Retain default seccomp rather than unconfined execution.

```yaml
# Illustrative custom application fragment; qualify UID and image behavior.
services:
  agent:
    user: "1654:1654"
    privileged: false
    security_opt:
      - no-new-privileges:true
    cap_drop:
      - ALL
    read_only: true
    tmpfs:
      - /tmp:size=32m,mode=1777,nosuid,nodev,noexec
```

### 4. Immutable-runtime-oriented filesystem isolation

Prefer read-only root filesystems for custom applications and compatible infrastructure. Use bounded temporary filesystems and explicitly required persistent writable paths; qualify mount flags, runtime behavior and permissions. Mount configuration read-only where appropriate; controlled policy activation may require a bounded writable location. Read-only root does not make separately mounted volumes read-only. No shared writable volumes across unrelated trust boundaries. Preserve required durable state and avoid introducing new authoritative state in Gateway or agent.

| Workload | Runtime filesystem / privileges | Credential and access boundary |
|---|---|---|
| Agent | Non-root, minimal capabilities, read-only root, bounded temporary state; approved lifecycle references if required | Own applicable identity credentials only; no GPU, host management or protected secrets |
| Gateway | Non-root, read-only root, minimal temporary paths | Own workload and transport credentials; no authoritative DB or protected upstream access |
| Governance | Non-root, read-only where compatible; owner-local PostgreSQL state | Own identity and DB credentials; no Broker secrets |
| Broker | Non-root, read-only where compatible; owner-local PostgreSQL state | Own bootstrap/DB credentials and JIT Vault credentials; no host administrator privilege |
| Protected MCP | Non-root where supported, explicit target storage only | Recipient and backing-resource scope; no unrestricted host administration |
| PostgreSQL | Image-qualified startup/runtime, dedicated persistent data and required runtime paths | Scoped database roles; no unrelated mounts |
| Vault | Image-qualified runtime, dedicated Raft and applicable audit storage | Operator-controlled unseal and scoped Vault access; no blanket privilege exemption |
| Keycloak | Image-qualified runtime paths, IAM data in accepted PostgreSQL database | Own bootstrap/runtime credentials |
| OPA | Prefer read-only; qualified policy activation/cache paths | Only authorized policy interfaces |
| Observability | Image-qualified, component-specific writable paths | No broad host/credential mounts; storage/collection details Domain 12 |

### 5. Scoped secret, configuration and recovery-interlock mounts

Deliver individually scoped bootstrap secret files outside source control, mounted read-only only to the intended consumer. Verify actual access permissions, including file-backed Compose secrets whose UID/GID/mode options may not be implemented as expected for bind-backed sources. A read-only mount does not prevent the authorized process reading or leaking its own material. Keep downstream credentials and Vault tokens within Broker's accepted runtime scope; no agent or Gateway access. Vault unseal material remains with the operator. Do not place secrets in images, ordinary configuration, logs or diagnostic artifacts.

Use a dedicated operator-controlled recovery-state location outside the restored PostgreSQL volume (a protected file or equivalent local mechanism is a candidate). Governance and Broker have only the necessary read access for recovery applicability checks; ordinary execution handlers and agent cannot change recovery authorization. Missing, stale or inconsistent interlock/provenance fails closed. Preserve the blocked state across interruptions, quiesce prior workers, establish a fresh recovery identity, reconcile lost-interval effects and reopen only through the authorized recovery workflow of ADR-10.04. Do not claim protection against arbitrary malicious host rollback or introduce a new recovery service. Exact path, storage format and atomic update/read semantics require qualification; ensure updates are visible across mounts and recreation, including atomic file replacement behavior.

```mermaid
flowchart TD
    O[Trusted recovery operator] --> I[External recovery interlock]
    O --> R[Controlled isolated restore]
    R --> DB[(PostgreSQL)]
    I -->|Read-only checks| G[Governance]
    I -->|Read-only checks| B[Broker]
    G --> Q{Recovery conditions satisfied?}
    B --> Q
    Q -->|No| X[Block admission and dispatch]
    Q -->|Yes| Y[Authorized resumption]
```

### 6. Namespace and host attack-surface restrictions

No runtime Docker socket (including read-only socket mounts), equivalent remote Docker API, Windows management pipe, shared host namespaces, broad Windows/WSL filesystem mounts, developer SSH credentials or arbitrary device access. Agent does not need GPU passthrough because Ollama is host-native. Representative protected tools use isolated target fixtures or bounded target interfaces, not unrestricted host administration. Trusted Python operator automation may administer the Docker environment but is not an agent tool or runtime service. Enforce host-interface reachability jointly with 11.02 and 11.04.

### 7. Seccomp, image hygiene and controlled diagnostics

Retain Docker default seccomp and effective supported LSM protections; custom profiles are not mandatory. Prohibit unconfined settings by default; qualify narrowly scoped compatibility exceptions without weakening invariants. Maintain separate multi-stage application images, versioned upstream images and qualified digests. Minimize SDKs, package managers and debugging utilities in final runtime artifacts; absence of a shell is not an isolation mechanism. Use trusted diagnostic tooling rather than broadening production-like runtime privileges. Preserve image version selections from Domains 09–10. No new sandbox platform or mandatory scanning service is selected.

### 8. Effective runtime verification and exception management

Validate resolved Compose configuration before launch and inspect actual process identities, capabilities, seccomp, no-new-privileges, namespaces, mounts and reachable interfaces. Run positive compatibility and deterministic negative tests in the actual runtime. Reject unsafe integrated readiness; repeat checks after recreation and security-relevant configuration changes. Exceptions must identify the workload, technical need, minimal scope, security impact and verification evidence. Normal workload processes must not be able to modify their own restrictions.

```mermaid
flowchart TD
    C[Resolve Compose] --> V[Validate hardening]
    V --> D{Compliant?}
    D -->|No| X[Block unsafe deployment]
    D -->|Yes| S[Start with restrictions]
    S --> I[Inspect effective runtime]
    I --> T[Compatibility and negative tests]
    T --> Q{Requirements satisfied?}
    Q -->|No| X
    Q -->|Yes| R[Integrated readiness]
```

## Rationale and consequences

B makes the accepted network and credential boundaries more credible without changing deployment decomposition. It offers stronger testable least privilege than A, while avoiding the platform and maintenance cost of C. Costs include image-specific writable-path discovery, non-root secret permissions, less convenient debugging and qualification of infrastructure startup. Mitigate with explicit profiles, controlled initialization, narrowly scoped exceptions and deterministic tests. Host compromise remains excluded; no security proof is implied by selecting B.

| Related ADR | Consequence |
|---|---|
| 02.01, 03.01 | Independent deployment and role-specific artifacts remain required |
| 04.01–04.05, 05.01–05.06 | No alternate protected or host-management tool path |
| 06.02, 07.02 | Individually scoped identity material and restricted policy interfaces |
| 08.03–08.05 | Business execution authority is not host privilege; recovery remains independent |
| 09.01–09.02 | Qualify Vault privileges and scoped secret mounts |
| 10.01, 10.04 | Owner-local storage and independent recovery interlock |
| 11.01–11.02 | Compose profiles and actual network enforcement must withstand ordinary runtime privileges |
| 11.04 | No agent-controlled firewall or GPU exposure |
| 12.03–12.04 | Logging/audit collection cannot require broad host or secret access |
| 13.04–13.05 | Deterministic effective hardening and containment evidence |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-11.03-01 | Custom runtime identity | Effective non-root execution verified |
| V-11.03-02 | Capability inspection | No unapproved capabilities |
| V-11.03-03 | Privilege escalation | Prohibited privileges cannot be acquired |
| V-11.03-04 | Read-only filesystem | Unauthorized root filesystem modification rejected |
| V-11.03-05 | Temporary storage | Legitimate bounded writes succeed |
| V-11.03-06 | Cross-workload secrets | Other workloads' material unavailable |
| V-11.03-07 | Bootstrap permissions | Intended non-root consumer can read required secret |
| V-11.03-08 | Docker socket | No management socket available to runtime workloads |
| V-11.03-09 | Docker management connectivity | Agent cannot reach equivalent management endpoints |
| V-11.03-10 | Namespace inspection | No prohibited sharing |
| V-11.03-11 | Host files | No unauthorized host directories or developer credentials accessible |
| V-11.03-12 | Device exposure | No unnecessary GPU or device passthrough |
| V-11.03-13 | Seccomp | Required effective restrictions enabled |
| V-11.03-14 | Stateful compatibility | PostgreSQL, Vault and infrastructure operate with approved profiles |
| V-11.03-15 | Recovery restore | Older DB restore cannot roll back external interlock |
| V-11.03-16 | Interlock mutation | Agent and ordinary handlers cannot alter recovery authorization |
| V-11.03-17 | Image contents | No unnecessary SDK or misplaced Broker-only implementation |
| V-11.03-18 | Unapproved override | Detected and rejected |
| V-11.03-19 | Adversarial agent runtime | Cannot modify restrictions or establish prohibited protected access |
| V-11.03-20 | Restart/recreation | Effective hardening retained or unsafe readiness blocked |

---

# ADR-11.04 — Ollama Host Connectivity, Local Dependency Management & Resource Allocation

**Status:** Accepted — implementation conditional on mandatory qualification  
**Selected:** B — Constrained Native Host Integration with Coordinated Resource Governance  
**Decision date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 01–13

## Context and problem

Ollama is the sole planned host-native runtime, with fixed Gemma 4 E4B and an application-owned native adapter. The containerized agent needs a qualified inference path without unrestricted Windows host, LAN or internet connectivity. A destination restriction alone does not establish API-operation-level isolation. Docker Desktop/WSL2 networking may differ from native Linux Engine; shared backend process identity is not per-container identity. Windows, Ollama and Docker compete for finite resources. Inference failure must not alter authoritative execution outcomes or trigger duplicate mutations. The solution must remain local and avoid a general AI gateway.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Direct Host Connectivity with Basic Resource Controls | Host alias, listener/firewall, basic preflight, static limits | Simple dependency; broad host/API access possible; eligible only if all mandatory containment proven | Low complexity and latency | Low overhead; excellent convenience, conditional security fit |
| **B — Constrained Native Host Integration with Coordinated Resource Governance (accepted)** | Qualified native destination path, host and workload restrictions, local-only model, readiness and coordinated resource budgets | Strong if enforced; direct API and Windows filtering qualification are blockers | Medium complexity; minimal expected network overhead | Moderate overhead; excellent local fit if qualified; no new permanent service |
| C — Dedicated Inference-Access Mediator | Narrow containerized access mediator with fixed approved host destination, operation/model filtering and no direct agent host path | Stronger structural/API isolation potential, additional failure dependency; mediator must itself be contained | Medium–high complexity; additional hop | Moderate–high overhead; good fallback, not selected |

All comparisons are qualitative. A cannot waive ADR-11.02. C is not a general LLM gateway, and may be considered only by explicit follow-up approval if B cannot meet mandatory requirements.

## Accepted decision

### 1. Preserve native inference integration

Keep existing Windows-host Ollama and Gemma 4 E4B. Keep agent in Docker with Microsoft Agent Framework, native application-owned inference adapter and official MCP SDK through Gateway. Ordinary conversational requests need not traverse Gateway; all applicable MCP operations remain governed. No cloud or alternate-model fallback, Ollama container or generalized inference gateway.

### 2. Explicit host connectivity contract

Permit agent connections only to Gateway, applicable Keycloak interfaces, qualified Ollama inference destination and other explicitly accepted necessary protocol dependencies (e.g. bounded DNS/return traffic). Deny unrelated host listeners, Docker management, protected MCP/targets, Broker and infrastructure interfaces not assigned to agent, arbitrary LAN and internet destinations. Retain the narrowest qualified Ollama listener: existing loopback if reachable through a constrained path, otherwise a dedicated reachable host interface where supported, or broader binding only with proven restrictions. Unrestricted all-interface binding is not accepted. `host.docker.internal:11434` is a candidate address, not authorization or an accepted final endpoint. Qualify IPv4, IPv6, DNS and alternative host aliases, published ports, and transport confidentiality/recipient protection under ADR-11.02.

### 3. Docker Desktop-specific enforcement and fail-closed qualification

Use internal networks and explicit memberships, trusted deployment-time destination/port filtering, host firewall and listener restrictions. Docker Desktop's shared backend process may prevent ordinary Windows Firewall process rules from distinguishing workloads. Do not assume native Linux firewall recipes apply unchanged. Candidate enforcement includes operator-controlled filtering in the relevant Linux environment or agent network namespace if supported; never grant agent `NET_ADMIN`. Restrictions must be established before the untrusted runtime begins, survive or be re-established before operation after restart/recreation, and fail closed if absent or inconsistent. Validate actual Windows/WSL2/Docker versions, positive inference and negative destination probes from an equivalent adversarial workload. Block integrated agent operation if mandatory checks fail; explicitly revisit Option C if baseline mechanisms cannot meet them. No automatic security downgrade.

```mermaid
flowchart TD
    P[Trusted operator prepares network enforcement] --> E[Install restrictions before agent execution]
    E --> T[Positive inference and negative destination tests]
    T --> Q{Mandatory controls qualified?}
    Q -->|Yes| A[Enable integrated agent]
    Q -->|No| B[Block affected path]
    B --> R{Correct baseline?}
    R -->|Yes| E
    R -->|No| M[Seek explicit approval for narrow mediation]
```

### 4. Restrict Ollama operational API surface

Allow qualified chat inference and only necessary model metadata/health interactions. Model download, create, copy, delete, publish, cloud inference and arbitrary remote access are not required agent entitlements. Operator owns model administration. A native adapter limits ordinary behavior but cannot prevent an adversarial process from calling other reachable HTTP endpoints. Destination/port filters do not distinguish HTTP methods or paths. Qualify reachable APIs and prevent operations creating alternate privileged host or external-network paths, unauthorized runtime model acquisition and other prohibited model-management operations where required. Disable cloud features and restrict host Ollama and child-process egress as necessary; a cloud-disable flag alone does not prevent downloads or all outbound requests. If direct access cannot satisfy the mandatory operational restrictions, block affected readiness and request explicit approval for a narrowly scoped containerized mediator with no direct agent host route. Do not claim direct access provides inference-only isolation without evidence.

### 5. External local dependency management

Trusted operator installs, updates, prepares the model and starts/restarts Ollama, optionally via explicit trusted lifecycle commands. Python preflight validates runtime/model identity, local-only configuration, connectivity, security restrictions and a bounded smoke test. Agent readiness tracks inference availability; no automatic host service installation/restart or model pull. Missing model or Ollama outage blocks affected inference; independent eligible MCP clients continue if their own paths are ready. Preserve path-specific dependency gates and authoritative Governance/Broker recovery.

```mermaid
flowchart TD
    P[Python preflight] --> O{Ollama reachable?}
    O -->|No| X[Inference unavailable]
    O -->|Yes| M{Qualified model and runtime?}
    M -->|No| Y[Trusted operator preparation]
    M -->|Yes| S[Verify local-only settings and containment]
    S --> T[Bounded inference smoke test]
    T --> Q{Qualified?}
    Q -->|No| X
    Q -->|Yes| R[Inference ready]
```

### 6. Local-only inference and model configuration

Record qualified installed model tag/digest and runtime version in non-secret configuration; verify actual Gemma 4 E4B tag (candidate `gemma4:e4b`). Preserve Domain 05 bounded context/output, adapter and function-calling behavior. No automatic model pull or fallback. Trusted preparation can acquire required images/models before integrated operation; unauthorized runtime outbound access remains prohibited. Candidate starting settings below require verification against installed Ollama and benchmark calibration; they are not mandatory exact values.

```text
OLLAMA_NO_CLOUD=true
OLLAMA_MAX_LOADED_MODELS=1
OLLAMA_NUM_PARALLEL=1
OLLAMA_MAX_QUEUE=4
```

```yaml
# Illustrative non-secret manifest, not a final schema.
inference:
  provider: ollama
  runtimeLocation: host
  model: gemma4:e4b
  expectedModelDigest: "<qualified-digest>"
  expectedRuntimeVersion: "<qualified-version>"
  allowCloudInference: false
  allowAutomaticModelPull: false
  allowModelFallback: false
  maxConcurrentRequests: 1
```

### 7. Hierarchical resource allocation

Inventory physical host CPU/RAM/GPU/VRAM/storage; measure Windows and host Ollama working sets, Docker/WSL overhead and workload peaks. Bound WSL2 aggregate CPU, memory and swap where appropriate; account for other WSL distributions sharing resources. Apply qualified per-container CPU, memory and PID limits plus application pool/concurrency/storage bounds. Host-native Ollama is outside Docker cgroups. Distinguish dedicated VRAM from shared system RAM to avoid double counting. Allow safety margin and build/test peaks. Limits are ceilings, not guaranteed reservations; no hard numeric target is accepted before ADR-01.05 calibration. Inspect actual enforcement and avoid limits that destabilize authoritative processing.

```mermaid
flowchart TD
    H[Physical workstation budget] --> W[Windows and host processes]
    H --> O[Ollama CPU RAM GPU VRAM]
    H --> D[WSL2 and Docker budget]
    H --> R[Measured headroom and transient workloads]
    D --> C[Core applications]
    D --> S[Security and persistence]
    D --> M[Protected workloads]
    D --> T[Observability]
```

Illustrative initial per-container memory ceilings (MiB), retained from evaluation: Keycloak 1024; PostgreSQL 768; Governance 512; Broker 512; Agent 512; Jaeger 512; Prometheus 512; Gateway 384; Vault 384; Grafana 256; OPA 128; protected workloads total 384. These sum to 5888 MiB (5.75 GiB), excluding host/WSL overhead, Ollama, other dependencies and build peaks. Not measured requirements or resource reservations. Example custom application CPU/PID ceilings: agent and Gateway 0.75 CPU / 128 PIDs; Governance and Broker 1 CPU / 192 PIDs. Actual settings require measurement, including .NET GC, native allocations, connection pools and workers.

### 8. Responsibility-aligned resource prioritization

Protect identity/policy/credential dependencies, PostgreSQL authoritative state and core governed processing against starvation. Bound inference and representative workloads; maintain diagnostics within resource budgets. This is an engineering priority, not a selected OS scheduler policy or permission to discard mandatory audit evidence. Dashboard loss differs from required pre-effect evidence loss. Avoid arbitrary low memory caps chosen for appearance. Measure complete stack and workload-dependent peaks before accepting budgets.

### 9. Coordinated admission, backpressure and safe degradation

Agent bounds concurrent runs, model requests, proposals, workflow iterations and deadlines; Ollama bounds parallel processing, model residency and queue depth; host/container budgets prevent excessive resource contention where feasible. Begin calibration with one concurrent inference and one loaded model; retain accepted Domain 05 context, output and keep-alive starting behavior. Handle overload with bounded wait or explicit failure, not unlimited retries. No cloud fallback or unqualified model substitution. Incomplete inference cannot authorize dispatch; inference failure after tool submission must preserve authoritative lifecycle and never trigger blind duplicate mutation. Broker resource-related termination uses accepted uncertain-outcome and replay-safe recovery rules.

| Failure | Required behavior |
|---|---|
| Ollama offline or model missing | Controlled inference failure, trusted operator action; no fallback/download |
| Unexpected model revision | Qualification before integrated operation |
| Queue/concurrency saturation | Bounded admission, overload response, no retry storm |
| Network restriction missing | Block affected integrated agent operation |
| PostgreSQL unavailable / Vault sealed | Block affected authoritative or credential-dependent paths |
| Inference interrupted before tool submission | No dispatch based on incomplete proposal |
| Inference interrupted after submission | Retrieve/preserve authoritative lifecycle; no blind resubmission |
| Broker killed under pressure | Recover under 08.04 and 10.04, preserve uncertainty |
| Dashboard unavailable | Diagnostics degrade without waiving mandatory evidence |

```mermaid
sequenceDiagram
    participant A as Agent
    participant G as Gateway
    participant C as Governance
    participant B as Broker
    participant M as Protected MCP
    participant O as Ollama
    A->>G: Governed invocation
    G->>C: Validated context and intent
    C->>B: Constrained authority
    Note over B: Independent verification and admission
    B->>M: Protected invocation
    M-->>B: Confirmed effect evidence
    B-->>C: Durable outcome
    C-->>G: Authoritative result
    G-->>A: Permitted result
    A->>O: Interpret result
    O--xA: Inference unavailable
    Note over A,B: Preserve effect; do not repeat mutation
```

## Rationale and consequences

B preserves the accepted host-native inference architecture and avoids a mandatory new service while establishing explicit security, readiness and resource contracts. A is simpler but does not provide sufficient assurance without equivalent qualification. C is a credible fallback for enforceable API-operation filtering or host isolation if B fails. Costs are actual platform-specific enforcement engineering, model/runtime qualification and resource calibration. Mitigate by qualifying connectivity early, fail-closed startup and bounded inference. No claim that direct access is currently safe or that numeric budgets are sufficient.

| Related ADR | Consequence |
|---|---|
| 01.04–01.05 | External dependency readiness and measured resource/latency budgets |
| 02.05, 03.04–03.05 | Path-specific degradation, bounded processing and lifecycle correctness |
| 04.06–04.08 | MCP lifecycle independent of inference where applicable |
| 05.02, 05.04–05.06 | Preserve fixed model, native adapter and bounded context/workflow |
| 06 | No unnecessary credentials sent to inference |
| 08.04–08.05, 10.04 | Preserve effects, uncertainty and replay-safe recovery on exhaustion |
| 11.01–11.03 | Preflight, network allowlists, runtime restrictions and restart enforcement |
| 12.01–12.02, 12.05 | Separate inference latency, queueing, saturation and dependency diagnostics |
| 13.04–13.05 | Deterministic containment, overload and capacity scenarios |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-11.04-01 | Host Ollama availability | Existing installation detected and qualified |
| V-11.04-02 | Model identity | Selected Gemma 4 E4B tag and digest verified |
| V-11.04-03 | Agent inference connectivity | Required inference succeeds through approved path |
| V-11.04-04 | Other host listeners | Unauthorized agent connectivity blocked |
| V-11.04-05 | LAN destination | Unauthorized agent connectivity blocked |
| V-11.04-06 | Internet egress | Unauthorized outbound connectivity blocked |
| V-11.04-07 | Alternate host DNS/IP | Cannot bypass restrictions |
| V-11.04-08 | Listener exposure | No unauthorized LAN/external exposure |
| V-11.04-09 | Operational APIs | Prohibited operations cannot establish alternate privileged path; required API restrictions qualified |
| V-11.04-10 | Cloud disabled | No unapproved remote inference/cloud functionality |
| V-11.04-11 | Runtime model acquisition | No unauthorized pull or external dependency acquisition |
| V-11.04-12 | Missing model | Controlled failure; operator action required |
| V-11.04-13 | Ollama shutdown | Affected inference fails safely |
| V-11.04-14 | Independent MCP client during outage | Unrelated ready governed operations remain available |
| V-11.04-15 | Ollama restart | Restrictions/configuration preserved or readiness blocked |
| V-11.04-16 | Docker Desktop/WSL2 restart | Enforcement effective before agent operation |
| V-11.04-17 | Resource limits | Declared limits match effective runtime constraints |
| V-11.04-18 | Concurrency saturation | Bounded admission and overload |
| V-11.04-19 | Queue saturation | No unbounded backlog or retry storm |
| V-11.04-20 | Combined resource measurement | CPU, RAM, VRAM and applicable storage recorded |
| V-11.04-21 | Memory pressure during execution | No fabricated success or unsafe duplicate dispatch |
| V-11.04-22 | Inference failure after submission | Authoritative lifecycle preserved |
| V-11.04-23 | Cold/warm inference | Latency and memory measured separately |
| V-11.04-24 | Invalid enforcement | Integrated agent readiness blocked |
| V-11.04-25 | Resource contention | Security-critical processing remains correct under declared tested conditions |
| V-11.04-26 | Unqualified transport | No silent downgrade of protected connectivity requirements |

---

# Part III — Domain 11 completion and integration

```mermaid
flowchart TD
    subgraph Host[Trusted Windows host]
        P[Python operator lifecycle]
        O[Native Ollama / Gemma 4 E4B]
        F[Qualified host connectivity enforcement]
        I[External recovery interlock]
        F --> O
        P --> I
    end
    subgraph Docker[Unified hardened Compose product]
        A[Non-root agent] --> G[MCP Gateway]
        G --> C[Governance]
        C <--> B[Secure Execution Broker]
        C --> Q[OPA]
        B --> Q
        B --> V[Vault]
        B --> M[Protected MCP]
        M --> T[Target fixtures]
        A -.-> K[Keycloak]
        G -.-> K
        C -.-> K
        B -.-> K
        V -.-> K
        C --> DB[(PostgreSQL)]
        B --> DB
        K --> DB
        G -.-> OBS[Telemetry]
        C -.-> OBS
        B -.-> OBS
    end
    A -->|Constrained inference| F
    I -->|Read-only applicability| C
    I -->|Read-only applicability| B
    P -.->|Trusted lifecycle| Docker
```

Logical intended communication, not a final network ACL or listener diagram. Enforcement block does not denote an additional runtime service. Telemetry topology remains Domain 12. Container privileges, network reachability, identity and business execution authority are independent controls. Compose does not provide directional policy by itself. Host/kernel/privileged administrator compromise remains excluded; single-host operation is not HA.

## Qualification blockers and explicit non-decisions

| Concern | Required disposition |
|---|---|
| Direct Ollama access on Docker Desktop/WSL2 | Early qualification of agent-specific destination/port enforcement, alternate DNS/IP, IPv6, host/LAN and restart behavior; block if unmet |
| Ollama operational APIs and host outbound traffic | Prove required restrictions; seek explicit approval for narrow mediator if necessary; Option C not adopted |
| Transport security | Qualify host-boundary confidentiality, recipient validation, canonical Keycloak issuer and local CA distribution |
| Runtime image hardening | Qualify UID/GID, capability exceptions, startup, writable paths, secret permissions and effective seccomp |
| Recovery interlock | Qualify protected external storage, fail-closed reads, operator updates, restore and restart behavior |
| Selected infrastructure images | Preserve Vault 2.2.2 and PostgreSQL 19.0 selections; qualify image/digest/platform and Keycloak/Npgsql/EF Core compatibility; no silent substitutions |
| Workstation capacity | Measure complete deployment and host inference; exact CPU/RAM/PID/queue/context settings remain provisional |
| Final deployment configuration | Exact file/network names, listener addresses, firewall rules, mount paths, certificate distribution and image-specific settings remain implementation qualification |
| Domain 12 | Telemetry, metrics, logs, audit integrity/retention and dashboards remain open |
| Domain 13 | Test layers, fixtures, conformance, adversarial/fault scenarios, performance and evidence remain open |

## Implementation reference documentation

The following reference links support later qualification; they were not independently rechecked in this consolidation. The preceding batch retains its original references verbatim.

- Docker Compose services: https://docs.docker.com/reference/compose-file/services/
- Docker Engine security: https://docs.docker.com/engine/security/
- Docker seccomp: https://docs.docker.com/engine/security/seccomp/
- Docker Desktop networking: https://docs.docker.com/desktop/features/networking/
- WSL configuration: https://learn.microsoft.com/windows/wsl/wsl-config
- Ollama FAQ: https://docs.ollama.com/faq
- Ollama API: https://docs.ollama.com/api/introduction

## Final status

All four Domain 11 decisions are Accepted (B/B/B/B). The project has 53 of 63 accepted slices (84.1%); 10 remain open, five each in Domains 12 and 13. Domains 01–11 are complete. Historical status and open-decision tables in Part I remain unchanged. ADR-000 retains its Proposed source status; fixed constraints and INV-01–INV-14 remain binding. No implementation, deployment, image pull, network test, privilege inspection or benchmark is claimed. Architectural acceptance is not security qualification.

## Consolidation verification

- Original `ADR-11-domain-docker-deployment-network-security.md` copied byte-for-byte; SHA-256: `e6820731ec8af0f67609d9f8a9b351e065b56f6f957c56896c455d91d55cbea4`.
- Four independent decision headings present exactly once.
- Validation requirement rows: 86 unique (11.01: 14; 11.02: 26; 11.03: 20; 11.04: 26).
- Markdown code fence balance checked. These are document integrity checks, not implementation tests.
- Editorial clarifications in the new batch preserve fail-closed enforcement before untrusted startup and external recovery-interlock visibility, without selecting new infrastructure or exact implementation settings.
