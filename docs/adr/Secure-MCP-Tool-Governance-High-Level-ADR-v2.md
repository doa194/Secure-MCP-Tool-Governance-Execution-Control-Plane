# Secure MCP Tool Governance & Execution Control Plane

> **Artifact:** Project Purpose, Architecture Charter & High-Level ADR (ADR-000)  
> **Version:** 2.0 — domain-aligned reset  
> **Status:** **Proposed** (foundation for future slice-level decisions)  
> **Date:** 2026-11-22  
> **Architecture scope:** Fully local, production-oriented engineering demonstration  
> **Decision ownership:** Project owner; domain and slice decisions remain open until accepted in their own ADRs  
> **Supersedes:** Earlier high-level ADR-000 draft

---

## 1. Document Intent & Decision Discipline

This document defines **what the product is for**, the agreed **engineering constraints**, essential **security invariants**, the **logical system model**, and the **ADR domain/slice catalogue**. It is deliberately **not** a final component blueprint.

### Decision status vocabulary

- **Fixed constraint:** explicitly established project boundary or selected technology; do not reopen casually.
- **Architectural invariant:** security/correctness property any solution must satisfy; implementation remains open.
- **Proposed direction:** promising design, not yet adopted.
- **Open ADR decision:** multiple valid options; defer choice to its numbered slice.
- **Out of scope:** intentionally excluded from this project unless scope is formally revised.

**Rule:** A technology selection does **not** imply choosing its integration mechanism, deployment layout, schema, workflow, or internal module boundaries. Those choices require slice-level ADRs.

## 2. Purpose & Problem Definition

### Mission

Build a **Secure MCP Tool Governance & Execution Control Plane** that allows AI agents and eligible MCP clients to **discover and request** protected MCP capabilities, while trusted infrastructure **authenticates, authorizes, optionally obtains human approval, brokers, observes and audits** the corresponding operations.

**Product:** the governed tool-access and execution infrastructure.  
**Demonstration workload:** an AI agent running through Microsoft Agent Framework with a locally hosted Ollama model, plus controlled example MCP servers.

### Problem

Directly connecting agents to sensitive MCP servers creates risks that prompts and agent-side guardrails alone cannot solve:

- Tools may be broader than the human user's actual authority.
- An agent may be persuaded by a prompt injection or malicious user to invoke unwanted capabilities.
- A tool call may be authorized in principle but target a forbidden resource or use dangerous arguments.
- Privileged credentials or alternative network paths may bypass centralized policy.
- Multi-stage and asynchronous operations may outlive authorization or approval context.
- Disconnected logs and traces may make reconstruction of a security incident unreliable.

### Intended outcomes

1. **Governed discovery:** clients discover only eligible, trusted, enabled capabilities.
2. **Request-time authorization:** invocation decisions are derived from validated principal/delegation context and exact operation/resource attributes—not model assertions.
3. **Controlled execution:** protected operations require verifiable, constrained authorization and go through a secure broker or equivalent enforced data-plane boundary.
4. **Bound human approval:** high-risk operations can require approval tied to immutable request intent and an enforceable validity window.
5. **Bypass resistance:** agents cannot access protected upstream MCP servers or equivalent privileged target interfaces through an alternate, ungoverned path under the defined threat model.
6. **Operational evidence:** decisions, approvals, execution outcomes, errors and traces are correlated without leaking sensitive payloads or secrets.
7. **Reproducible validation:** automated integration, protocol, threat-scenario and failure tests demonstrate the controls and their limits.

## 3. Product Positioning & Non-Goals

**Positioning:** an AI Systems / DevSecOps infrastructure product for policy-controlled MCP capability access; not a general-purpose autonomous assistant platform.

### In scope at the product level

- Explicitly enabled MCP protocol lifecycle and approved capabilities.
- Governed tool discovery and tool invocation.
- Identity, agent identity and delegated authority context.
- Fine-grained, context-aware authorization and policy enforcement.
- Tool registry/trust and capability exposure control.
- Human approval when required by policy.
- Constrained execution, downstream credential handling and failure management.
- Durable state for governance and execution; structured security audit evidence.
- Containerized local operation, network restrictions, operational telemetry and testing.
- Minimal demonstration agent and representative MCP servers to prove functionality.

### Deliberately not assumed as product features

- Full resources/prompts governance, sampling, elicitation, Tasks extension, or every optional MCP feature: **evaluate in Domain 04** and implement only if justified. Protocol-required behavior still must be correct for negotiated versions.
- Multi-agent orchestration, long-term semantic memory, autonomous planning loops, and complicated workflow engines: **evaluate in Domain 05**, not inherently mandatory.
- End-user UI and administration portal: optional; choose the smallest interface that supports approvals and operator workflows.

### Out of scope

- General-purpose LLM inference gateway, model router, billing gateway or model hosting product.
- Cloud-managed services, Kubernetes, hosted LLM APIs or paid external infrastructure.
- A public MCP marketplace or unrestricted discovery of unknown third-party MCP servers.
- Unrestricted agent shell access or arbitrary host administration.
- Semantic response quality/faithfulness/hallucination monitoring as a platform feature.
- Comprehensive legal/compliance certification or claims that all prompt injection is preventable.

## 4. Fixed Technology & Environment Constraints

| Area | Selected baseline | Notes / open decisions |
|---|---|---|
| Primary application runtime | **.NET 10 / ASP.NET Core** | Deployment count, modules, background processing remain open. |
| MCP protocol integration | **Official MCP C# SDK 2.x** | Gateway model, capability coverage, protocol versions, transports, sessions and extensions remain open. |
| Demonstration AI agent | **Microsoft Agent Framework** | Agent topology, workflows, state and evaluation remain open. |
| LLM inference | **Ollama on the host**, outside Docker | Local-only; host connectivity and model selection remain open. |
| IAM | **Keycloak** | OAuth/OIDC flows, principal and workload identity design remain open. |
| Policy engine | **OPA + application-level policies** | Policy schema, evaluation topology and failure behavior remain open. |
| Durable data | **PostgreSQL** | Schema, ownership, concurrency and recovery remain open. |
| Secrets | **HashiCorp Vault** | Authentication, lease/rotation and credentials remain open. |
| Container orchestration | **Docker Compose** | All other runtime services and example workloads run in Docker; host isolation and network layouts remain open. |
| Telemetry | **OpenTelemetry, Jaeger, Prometheus, Grafana** | Focus on availability, performance, execution lifecycle and security. |
| Application logs | **Serilog + structured audit storage** | Audit contracts, integrity and retention remain open. |
| Tests | **xUnit, Testcontainers, Python scenario runner** | Layers, fixtures, threat cases and acceptance evidence remain open. |

**Runtime boundary:** Ollama is the **only planned host-native service**. The agent, gateway, governance functions, broker, Keycloak, OPA, database, Vault, telemetry stack and example MCP servers are containerized. This does not prohibit local developer tools or tests running on the host during development.

**Dependency rule:** If these components require additional supporting libraries or services, introduce them only through a recorded ADR, with a local resource-cost justification.

## 5. High-Level Architecture Hypothesis

### Logical components (not deployment units)

1. **User / operator / approver:** authenticated humans submitting tasks, managing policy, or approving operations.
2. **Demonstration AI agent / MCP client:** interprets user goals and requests capabilities; holds no policy authority.
3. **MCP Governance Gateway:** serves the client-facing MCP boundary; validates accepted protocol requests, authenticates and routes governance decisions.
4. **Identity and delegation functions:** resolve trusted user, agent, client and delegation context through Keycloak-based mechanisms.
5. **Policy & tool governance functions:** evaluate OPA-backed policy, expose permitted capabilities and maintain trust metadata.
6. **Approval functions:** manage risk-based human decisions with request-bound evidence.
7. **Secure Execution Broker:** validates authorization to execute, controls downstream credentials, invokes upstream MCP servers and records outcomes.
8. **Registered protected MCP servers:** expose selected capabilities to actual target systems.
9. **State, secrets, telemetry & audit services:** PostgreSQL, Vault and operational observability systems.

### Logical request path

```mermaid
flowchart TD
    Human[User / operator] --> Agent[AI Agent / MCP Client]
    Ollama[Host-native Ollama] <--> Agent
    Agent -->|MCP request| GW[MCP Governance Gateway]
    GW --> IAM[Identity and delegation / Keycloak]
    GW --> Policy[Tool governance + OPA]
    Policy -->|deny| Denied[Reject with governed outcome]
    Policy -->|approval required| Approval[Request-bound approval]
    Policy -->|allow| Broker[Secure Execution Broker]
    Approval -->|approved and revalidated| Broker
    Approval -->|rejected / expired| Denied
    Broker --> MCP[Protected MCP Server]
    MCP --> Target[Protected target resource]
    Broker --> Evidence[Durable state + security audit]
    GW --> Evidence
    Approval --> Evidence
    GW -.-> Obs[OpenTelemetry / Jaeger / Prometheus / Grafana]
    Broker -.-> Obs
```

The diagram illustrates responsibilities, **not** concrete services, authentication token flows, synchronous/asynchronous guarantees or a settled gateway/proxy model. These are deferred.

### Conversational request boundary

A user request that does not require an MCP capability is handled by the agent and Ollama without traversing the MCP Governance Gateway. The gateway handles **supported MCP protocol operations**, including necessary lifecycle messages—not *only* `tools/call`. Unsupported routes, methods and capabilities are rejected or handled according to the negotiated protocol contract.

## 6. Baseline Security & Correctness Invariants

The following must hold regardless of implementation choices:

**INV-01 — No model-derived authority.** Agent text, system prompts, tool outputs and user-provided role claims do not grant permissions.

**INV-02 — Authenticated principal context.** Protected operations are bound to validated user/client/agent context, including explicit delegation where applicable.

**INV-03 — Least privilege.** Effective permission cannot exceed applicable user, client, agent, operation, resource and contextual restrictions.

**INV-04 — Deny by default.** Unsupported capabilities or absent/invalid authorization do not result in privileged execution.

**INV-05 — Discovery is not authorization.** Visibility of a tool does not constitute permission to invoke it; execution requires a fresh relevant check.

**INV-06 — Request-bound approval.** If approval is required, it is tied to exact operation intent and constraints, has a bounded lifetime, and cannot authorize modified arguments or targets.

**INV-07 — Broker-side verification.** The execution boundary independently verifies constrained execution authority before dispatch; a gateway claim alone is insufficient.

**INV-08 — Bypass resistance.** Under the chosen trust model, protected MCP endpoints and equivalent privileged paths are not reachable or usable directly by agent workloads.

**INV-09 — Credential separation.** Downstream target credentials are not handed to the LLM/agent; token audiences and credentials are scoped for their intended recipient.

**INV-10 — Explicit uncertain outcomes.** Timeout, crash, retry or partial failure must not be falsely reported as confirmed success. Non-idempotent operations require safe retry semantics.

**INV-11 — Evidence with minimization.** Security decisions and execution attempts are correlated and auditable without indiscriminate logging of secrets, raw prompts, tokens or sensitive tool output.

**INV-12 — Protocol-correct handling.** Only supported/negotiated MCP capabilities are exposed, with compliant lifecycle and error behavior.

**INV-13 — Independent security testing.** Protections are verified with deterministic bypass/authorization tests, not solely by observing that an LLM usually behaves safely.

**INV-14 — Host trust boundary stated.** The local host and privileged administrator are outside the agent-containment claim. Docker segmentation alone is not sufficient if the agent can reach published ports, the host Docker socket, privileged host tools or routable alternate interfaces.

## 7. Threat Model — Initial Assumptions

### Relevant threats

- Unauthorized tool calls, dangerous arguments or cross-environment resource access.
- Prompt injection via user-provided content, logs, documents or MCP responses.
- Misleading or changed tool metadata and untrusted upstream servers.
- Confused-deputy behavior across user → agent → gateway → broker → target chains.
- Credential leakage, audience confusion and unauthorized delegation.
- Gateway bypass through direct network access, host APIs, Docker socket or substitute tools.
- Replay of approvals/execution authorization and duplicate state-changing invocations.
- Availability attacks, overload, denial of service and incomplete audit correlation.

### Trust boundaries to be refined

`Human ↔ Agent App`; `Agent ↔ MCP Gateway`; `Gateway ↔ IAM/OPA/approval`; `Governance ↔ Broker`; `Broker ↔ Protected MCP Servers`; `MCP Server ↔ Target`; `Services ↔ Vault/PostgreSQL/Audit`; `Containers ↔ Host Ollama`.

**Non-claim:** This demonstrator is not a hardened defense against a compromised Docker host, privileged local administrator or arbitrary kernel compromise. Revisit the precise threat assumptions in ADR 01.03, 06.*, 07.*, 08.* and 11.*.

## 8. Operational Model & Acceptance Evidence

### Intended operation

- One reproducible local Docker Compose deployment for all containerized services, with Ollama reachable on the host through deliberately constrained connectivity.
- Explicit setup and teardown, identity bootstrapping, policy configuration, registry enrollment and secret provisioning.
- At least one normal request and one intentionally unauthorized tool request, with visible audit and trace correlation.
- Selected high-risk operation requiring human approval; denied, expired and modified-request cases are testable.
- Fault injection for unavailable policy service, stalled MCP upstream, expired token, duplicate/replayed execution and partial broker failure.

### Evidence categories — targets to define in Domain 01 and Domain 13

| Category | Evidence to produce | Target status |
|---|---|---|
| Access control | Unauthorized requests never reach protected execution in tested scenarios | Mandatory behavior; test coverage TBD |
| Approval integrity | Replayed, modified, expired, rejected approvals never authorize execution | Mandatory behavior; test coverage TBD |
| Bypass resistance | Documented direct-IP/host-interface/alternate-tool tests are blocked in the defined environment | Mandatory behavior; threat coverage TBD |
| Protocol interoperability | MCP lifecycle, discovery, invocation and selected extensions work with supported clients | Compatibility matrix TBD |
| Reliability | Dependency failures fail safely, recover predictably and report unknown outcomes accurately | SLOs TBD |
| Auditability | Request-to-policy-to-approval-to-execution correlation and evidence integrity | Fields/retention TBD |
| Performance | Gateway overhead, policy latency, broker throughput and execution duration | Thresholds TBD |
| Agent behavior | Real agent successfully uses governed capabilities; adversarial input attempts are measured | Non-semantic evaluation scope TBD |

### Observability scope decision

**Included:** service availability, latency, throughput, errors, resource saturation, MCP operations, policy evaluation, approval queue/latency, broker execution state, security denial rates, audit completeness, inference availability/latency as dependencies.

**Excluded:** semantic answer quality, hallucination/faithfulness metrics, retrieval relevance and general-purpose LLM evaluation dashboards. Adversarial **security** evaluations of the agent remain in scope under Domain 13.

## 9. Architecture Decision Domain Index — 13 Domains / 63 Slices

Each row below is a **candidate slice to decide**, not an accepted implementation decision. A slice may be merged with another if the decision is inseparable, while preserving traceability of each question.

### Domain 01 — Product Scope, Requirements & Operational Model (5)

| Slice | Decision topic |
|---|---|
| ADR-01.01 | Product boundaries, primary use cases and explicit non-goals |
| ADR-01.02 | Actors, user personas, agent principals and administrator responsibilities |
| ADR-01.03 | Functional capabilities and security requirements |
| ADR-01.04 | Operational model, deployment environments, lifecycle and administrative workflows |
| ADR-01.05 | Quality attributes, SLOs, reliability targets and acceptance criteria |

### Domain 02 — System Architecture & Component Contracts (5)

| Slice | Decision topic |
|---|---|
| ADR-02.01 | System decomposition and deployment topology |
| ADR-02.02 | Governance Control Plane vs Execution Data Plane responsibilities |
| ADR-02.03 | Component communication, internal APIs and contract versioning |
| ADR-02.04 | Request identity, correlation, context propagation and ownership |
| ADR-02.05 | Failure domains, dependency behavior and consistency guarantees |

### Domain 03 — Backend Architecture: .NET 10 / ASP.NET Core (5)

| Slice | Decision topic |
|---|---|
| ADR-03.01 | Application structure: modular monolith, separate services or hybrid |
| ADR-03.02 | Gateway request pipeline, middleware and endpoint architecture |
| ADR-03.03 | Application modules, domain boundaries, interfaces and dependency rules |
| ADR-03.04 | Commands, execution orchestration, background workers and async processing |
| ADR-03.05 | Errors, validation, concurrency, cancellation and configuration |

### Domain 04 — MCP Protocol & Integration: C# SDK 2.x (8)

| Slice | Decision topic |
|---|---|
| ADR-04.01 | Gateway model: transparent proxy, virtual MCP server or hybrid |
| ADR-04.02 | Protocol lifecycle, version negotiation and capability filtering |
| ADR-04.03 | Tool registration/discovery, metadata, schema validation and tool design |
| ADR-04.04 | Resources, context modeling, prompts and supported capability boundaries |
| ADR-04.05 | Tool call routing, argument inspection, result validation and response handling |
| ADR-04.06 | Transports, sessions, stateless/stateful behavior and connections |
| ADR-04.07 | Tasks extension, async operations and lifecycle management |
| ADR-04.08 | Multi-round-trip requests, sampling, elicitation and client interactions |

**Scope note:** Including a protocol extension in the ADR catalogue does not commit to enabling it. Validate SDK support and specification version at implementation time.

### Domain 05 — AI Agent & Local Inference (6)

| Slice | Decision topic |
|---|---|
| ADR-05.01 | Demonstration agent topology, responsibilities and autonomy boundaries |
| ADR-05.02 | Ollama integration, model selection, function calling and inference settings |
| ADR-05.03 | Tool selection, MCP interoperability and execution request contracts |
| ADR-05.04 | Agent memory, session state, context and persistence boundaries |
| ADR-05.05 | Planning, reasoning, deterministic workflows and human interaction |
| ADR-05.06 | Guardrails, untrusted content handling and behavioral security evaluation |

### Domain 06 — Identity, Authentication & Delegation (4)

| Slice | Decision topic |
|---|---|
| ADR-06.01 | User authentication, claims and principal modeling |
| ADR-06.02 | Agent identity, service authentication and workload credentials |
| ADR-06.03 | Delegation, token exchange and credential propagation |
| ADR-06.04 | Middleware, token validation, audiences and session lifecycle |

### Domain 07 — Authorization, Policy & Tool Governance (5)

| Slice | Decision topic |
|---|---|
| ADR-07.01 | RBAC/ABAC, resource restrictions and contextual permissions |
| ADR-07.02 | Policy Decision Point / Policy Enforcement Point topology |
| ADR-07.03 | Policy representation, versioning, distribution and evaluation |
| ADR-07.04 | Tool registry trust lifecycle, ownership, exposure and metadata integrity |
| ADR-07.05 | Risk classification, allow/deny/approval-required and guarantees |

### Domain 08 — Approval & Secure Execution (5)

| Slice | Decision topic |
|---|---|
| ADR-08.01 | Human approval state machine, reviewers and constraints |
| ADR-08.02 | Request identity, integrity, expiration and single-use execution authorization |
| ADR-08.03 | Execution Broker architecture, dispatch and target invocation |
| ADR-08.04 | Concurrency, idempotency, retries, cancellation and recovery |
| ADR-08.05 | Results, evidence, approval-execution binding and terminal states |

### Domain 09 — Secrets & Credential Security (2)

| Slice | Decision topic |
|---|---|
| ADR-09.01 | Vault integration, authentication, ownership and credential boundaries |
| ADR-09.02 | Credential acquisition, scopes, rotation, revocation and exposure prevention |

### Domain 10 — Database, State & Persistence (4)

| Slice | Decision topic |
|---|---|
| ADR-10.01 | Database ownership, schemas, entities and data access strategy |
| ADR-10.02 | Tool registry, policy, approval and execution history models |
| ADR-10.03 | Transactions, durable transitions and concurrency consistency |
| ADR-10.04 | Retention, migrations, recovery, backup and data lifecycle |

### Domain 11 — Docker Deployment & Network Security (4)

| Slice | Decision topic |
|---|---|
| ADR-11.01 | Compose topology, service packaging, configuration and lifecycle |
| ADR-11.02 | Network segmentation, exposure, egress and gateway bypass resistance |
| ADR-11.03 | Container privileges, filesystem isolation, hardening and host attack surface |
| ADR-11.04 | Host Ollama connectivity, local dependencies and resource allocation |

### Domain 12 — Observability, Logging & Security Audit (5)

| Slice | Decision topic |
|---|---|
| ADR-12.01 | OpenTelemetry instrumentation, tracing and context propagation |
| ADR-12.02 | Operational metrics, RED/golden signals, SLOs and monitoring |
| ADR-12.03 | Structured logging, Serilog and collection |
| ADR-12.04 | Security audit contracts, evidence integrity, retention and correlation |
| ADR-12.05 | Grafana dashboards, alerting, diagnostics and scenarios |

### Domain 13 — Testing, Security Validation & Evidence (5)

| Slice | Decision topic |
|---|---|
| ADR-13.01 | Test boundaries, layers, fixtures and environments |
| ADR-13.02 | xUnit and Testcontainers unit/component/integration strategy |
| ADR-13.03 | MCP protocol conformance, interoperability and contract testing |
| ADR-13.04 | Security and prompt-injection/bypass/adversarial scenarios |
| ADR-13.05 | Python scenario runner, fault injection, performance and evidence |

**Count check:** 5 + 5 + 5 + 8 + 6 + 4 + 5 + 5 + 2 + 4 + 4 + 5 + 5 = **63**.

## 10. ADR Dependencies & Suggested Decision Sequence

Prioritize dependencies rather than choosing one entire domain at a time without revisiting overlaps:

```mermaid
flowchart LR
    D1[01 Product] --> D2[02 System]
    D2 --> D4[04 MCP]
    D4 --> D3[03 Backend]
    D2 --> D6[06 Identity]
    D6 --> D7[07 Policy]
    D7 --> D8[08 Approval + Execution]
    D8 --> D9[09 Secrets]
    D8 --> D10[10 State]
    D2 --> D11[11 Docker + Networks]
    D4 --> D5[05 Agent + Ollama]
    D3 --> D12[12 Observability]
    D8 --> D13[13 Testing]
    D11 --> D13
```

**Recommended path:** 01 → 02 → 04 → 03 → 06/07/08/09 (iterative) → 10/11 → 05 → 12/13. Define testability, audit requirements and network threats from the start, even if detailed implementation ADRs are written later.

**Cross-domain contracts to watch:**

- 02 ↔ 04: gateway interface versus MCP protocol semantics.
- 04 ↔ 07: tool discovery metadata versus authorization and tool trust.
- 06 ↔ 07 ↔ 08: principal identity, decisions and execution authority.
- 08 ↔ 10: approval state, durable execution and duplicate prevention.
- 08 ↔ 09 ↔ 11: broker credentials, target reachability and bypass prevention.
- 05 ↔ 06: user delegation into agent-initiated MCP calls.
- 12 ↔ 13: telemetry contracts as security and reliability test evidence.

## 11. Explicitly Open Architectural Questions

The following are **not settled by ADR-000**:

- Proxy vs curated virtual server vs hybrid MCP Gateway architecture.
- Logical vs independently deployed governance components and broker.
- Supported optional MCP resources, prompts, Tasks, sampling/elicitation and multi-round-trip interactions.
- Full token/delegation protocol, claim shape, agent identity and credential lifecycle.
- OPA deployment mode, policy data source, cache/failure semantics and PDP/PEP location.
- Tool registry enrollment, metadata verification, trust lifecycle and risk model.
- Approval interface, workflow states, reviewer policy and execution authorization format.
- Broker job model, queueing, transactions, cancellation, unknown-result and retry semantics.
- PostgreSQL schemas, consistency patterns, isolation levels and audit durability choices.
- Docker network topology, host access and specific security hardening mechanism.
- Ollama model choice, agent workflow complexity, agent memory and inference configuration.
- Telemetry pipeline specifics, log storage for application logs and evidence retention.
- Numeric SLOs, performance budgets, resource ceilings and exact test coverage.

## 12. ADR Slice Template & Change Control

Each slice should record:

1. **Status / date / owner / affected domains.**
2. **Problem and requirements**, including relevant invariants.
3. **Two to four realistic options** with diagrams where useful.
4. **Trade-offs:** security, correctness, complexity, performance, local resource cost, operability and testability.
5. **Decision** only after evaluating alternatives.
6. **Consequences / risks / mitigations** and dependencies on other slices.
7. **Verification:** deterministic tests and observable success criteria.
8. **Supersedes / revisits:** track changes without silently rewriting past decisions.

Store this file as `docs/architecture/ADR-000-project-charter.md` and individual records as `docs/adr/ADR-XX.YY-short-topic.md` (suggested paths, not required repository layout).

### ADR-000 decision statement

> **Proposed:** Establish a local, MCP-native governance and execution security product with externalized authorization, independently enforced protected execution, and verifiable audit evidence. Accept the chosen technology and deployment boundaries as project constraints. Adopt 13 ADR domains and 63 candidate slices as the decision backlog. **Defer all specific component-design choices to their corresponding slice-level ADRs.**

### Consequences

**Benefits:** clear purpose, clean separation of security authority from LLM behavior, traceable decision-making, locally reproducible evidence, focused portfolio positioning.

**Costs / risks:** significant integration breadth; protocol/SDK evolution; complex delegation and approval semantics; resource consumption of local security/observability stack; need to prove network containment in the actual Docker environment.

**Mitigation:** keep the demonstration agent simple, make optional MCP features opt-in, specify security invariants up front, benchmark local resource use, stage ADRs in dependency order, and validate real bypass attempts rather than relying on architecture diagrams.

---

## 13. Next Step

Start with **ADR-01.01 — Product Boundaries, Primary Use Cases & Explicit Non-Goals**. Determine what a usable V1 must include, which clients and MCP capabilities are supported, who the actors are, and which product behaviors must be evidenced. Then proceed to **ADR-01.02** and continue according to domain dependencies.
