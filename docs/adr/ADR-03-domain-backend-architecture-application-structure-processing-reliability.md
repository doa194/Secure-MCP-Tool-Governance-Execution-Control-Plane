# ADR-03 — Backend Architecture: .NET 10 / ASP.NET Core (Batch 03.01–03.03)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Included decisions:** ADR-03.01, ADR-03.02, ADR-03.03  
> **Status:** **Accepted** — project owner explicitly selected Option B for all three slices  
> **Decision date:** 2026-11-26  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (source status: Proposed)  
> **Supersedes:** None  
> **Implementation status:** Architecture accepted; implementation and validation not completed  
> **Remaining Domain 03 decisions:** ADR-03.04 and ADR-03.05 remain open

## 0. Decision summary and compatibility review

| Slice | Accepted option | Decision |
|---|---|---|
| 03.01 | **B — Hybrid Deployment with Responsibility-Aligned Modular Applications** | Preserve three independent application deployments; use a lightweight modular Gateway, a Governance modular monolith and a security-oriented modular Broker. |
| 03.02 | **B — Layered Protocol-Aware Request Pipeline** | Separate HTTP admission, SDK protocol processing, application operation handling and independent execution enforcement; use SDK-integrated MCP endpoints and Minimal APIs for custom internal HTTP interfaces. |
| 03.03 | **B — Explicit Capability-Oriented Modules with Selective Dependency Inversion** | Encapsulate capability responsibilities, state mutations and security rules behind explicit contracts; use feature-oriented organization and selective infrastructure abstraction. |

The owner selected the recommended options without additional modifications. No conflict requiring revision of an accepted predecessor was identified. These are separate decisions, not a merged decision. Illustrative names, diagrams, interfaces and project layouts are not additional accepted implementation specifications. ADR-000 remains Proposed; its established constraints and invariants remain binding.

### 0.1 Source records and inherited decisions

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` — ADR-01.01–01.03.
- `ADR-01-domain-operational-model-quality-attributes.md` — ADR-01.04–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` — ADR-02.01–02.02.
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.03–02.05.
- Domain 03 option evaluation and explicit project-owner selection B/B/B in the project conversation.

| Predecessor | Accepted choice | Binding consequence |
|---|---|---|
| 01.01 | B — Bounded Governance Product | Curated representative capabilities; one demo agent plus deterministic MCP client; UC-01–UC-08. |
| 01.02 | B — Explicit Identity Model | Distinct human, agent, client, reviewer, administrator, operator and workload authority. |
| 01.03 | B — Risk-Driven Functional Baseline | FR-01–FR-15 and SEC-01–SEC-14; mandatory guarantees precede optional features. |
| 01.04 | B — Reproducible Local Operations | Coherent Compose product, controlled provisioning, path readiness and safe recovery. |
| 01.05 | B — Risk-Tiered Quality Attributes | Hard security/protocol gates; numeric SLOs provisional until calibration. |
| 02.01 | B — Hybrid Trust-Boundary-Aligned Deployment | Exactly the three accepted core backend application deployment boundaries; no per-module deployment requirement. |
| 02.02 | B — Governance Authority with Independent Execution Enforcement | Governance establishes constrained authority; Broker independently verifies before dispatch. |
| 02.03 | C — Hybrid HTTP/Lifecycle Communication | Authenticated, versioned internal HTTP/JSON; bounded immediate calls and explicit time-spanning lifecycle outcomes. |
| 02.04 | B — Layered Request Identity | Separate security, business and diagnostic identity; validated provenance and immutable intent. |
| 02.05 | B — Dependency-Aware Fail-Safe Architecture | Path-specific gating, atomic authoritative transitions, freshness, durable required evidence and explicit uncertainty. |

### 0.2 Fixed technology and threat boundary

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native local Ollama; Keycloak; OPA plus application-level policies; PostgreSQL; HashiCorp Vault; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana; Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime workloads except Ollama are containerized. Host development/test tools are allowed. No cloud, Kubernetes, general inference gateway or new mandatory architecture libraries or infrastructure services. New dependencies require recorded justification and local resource-cost evaluation.

All ADR-000 invariants remain mandatory:

| ID | Guarantee |
|---|---|
| INV-01 | No model-derived authority |
| INV-02 | Authenticated principal and applicable delegation |
| INV-03 | Least privilege |
| INV-04 | Deny by default |
| INV-05 | Discovery is not invocation authorization |
| INV-06 | Request-bound, bounded approval |
| INV-07 | Independent Broker verification |
| INV-08 | Bypass resistance within the threat model |
| INV-09 | Credential separation and intended audience |
| INV-10 | Explicit uncertain outcomes and safe retry semantics |
| INV-11 | Correlated, minimized evidence |
| INV-12 | Negotiated MCP protocol correctness |
| INV-13 | Independent deterministic security validation |
| INV-14 | Explicit host trust boundary |

Code modules and assemblies are not adversarial process isolation. Docker segmentation is not itself proof of containment. No claim is made against compromised host, privileged host administrator or kernel, or of host-level high availability.

---

# ADR-03.01 — Application Structure: Modular Monolith, Independently Deployed Services or Hybrid

**Status:** Accepted  
**Selected:** Option B — Hybrid Deployment with Responsibility-Aligned Modular Applications  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 02–04, 06–13; demonstration integration in 05

## Context and problem

ADR-02.01 already fixes the Gateway, Governance Service and Broker as separate deployment units. This slice selects their internal application architecture, not a new topology. Gateway protocol adaptation is less domain-heavy than approval, registry and authority governance; Broker dispatch requires particularly careful privilege and side-effect boundaries. Uniform layering may create unnecessary abstractions, while insufficient encapsulation can permit accidental state and security-rule bypasses.

## Alternatives considered

| Option | Security and reliability | Complexity and performance | Operational overhead / Docker fit |
|---|---|---|---|
| A — Traditional layered architecture across three services | Conventional presentation/service/data layers; shared models can weaken ownership; same runtime isolation as B | Low initial complexity; efficient in-process calls; coupling risk as rules grow | Low; excellent local fit |
| **B — Responsibility-aligned hybrid (accepted)** | Explicit governance modules and constrained Broker execution path; preserves runtime trust separation | Moderate implementation cost; bounded in-process coordination; strong focused testability | Low–medium; excellent local fit |
| C — Uniform Clean Architecture across three services | Strong inward dependency direction; horizontal layers alone do not ensure module ownership | Medium–high build/mapping burden; potentially artificial Gateway domain; similar runtime cost | Low–medium; good local fit |
| D — Independently deployed service per governance domain | Potential additional isolation, but expanded identity/contract/failure surface | High coordination cost and additional network hops | High; disproportionate for local V1; requires revision of ADR-02.01 |

Qualitative comparisons only; no measured performance or security proof is implied.

## Accepted decision

1. Preserve the three core application deployments, each with its own ASP.NET Core host/composition root and appropriate application/infrastructure responsibilities. The agent and protected MCP servers remain separate workloads as already accepted.
2. Organize the **Gateway as a lightweight modular application**: protocol adapter, validated request context, governed discovery/invocation coordination and outcome mapping. It does not own approval, registry or privileged execution authority.
3. Organize the **Governance Service as a modular monolith**: compatible registry, policy/risk, approval, authority establishment, administration and operation coordination responsibilities are co-located with explicit logical interfaces. In-process communication is preferred for these co-located concerns; no HTTP hop merely for module separation.
4. Organize the **Broker as a security-oriented modular application**: independent verification, controlled execution lifecycle, scoped credentials, protected upstream integration and outcome/evidence responsibilities. No general-purpose privileged dispatch interface for unrelated handlers.
5. Use selective Clean Architecture and dependency inversion where useful; do not require uniform four-layer or four-project templates for each application. ADR-03.03 governs module boundaries and dependency rules.
6. Do not introduce additional deployments, message infrastructure, framework mandates or service-per-domain decomposition through this decision. Repository layout, exact assembly count, persistence schema and orchestration remain illustrative or open.
7. Preserve authenticated internal HTTP/JSON and lifecycle contracts; in-process module boundaries cannot replace independent receiving-boundary checks or broker verification.

```mermaid
flowchart TD
    A[Agent / MCP client] --> G[MCP Gateway: lightweight modular]
    G -->|Authenticated HTTP JSON| C[Governance: modular monolith]
    C -->|Authenticated HTTP JSON| B[Broker: security-oriented modular]
    B -->|MCP| M[Protected MCP workloads]
    subgraph GovernanceModules[Governance logical modules]
        R[Registry]
        P[Policy and risk]
        H[Approvals]
        E[Execution authority]
    end
    C -.-> GovernanceModules
    B -.-> V[Vault credential adapter]
```

Illustrative responsibility view; exact call directions, networks, authority format and credential ordering remain open.

## Rationale and consequences

B aligns structure with actual complexity and privilege instead of requiring identical templates. Governance can coordinate related functions without extra network calls. Broker verification and execution remain independently testable. A is simpler but more prone to broad shared state; C adds unnecessary uniformity; D reopens the accepted topology and increases local operational cost.

**Benefits:** focused module tests, bounded runtime footprint, clearer domain ownership, fewer unnecessary cross-process calls, potential future extraction only if justified.

**Costs/risks:** different internal structures require common architectural conventions; module coupling may emerge; shared host/dependencies remain failure domains; code separation cannot prevent arbitrary in-process compromise.

**Mitigation:** explicit dependency rules in 03.03, independent runtime controls in Domains 06/09/11, fault and architecture testing in Domain 13, measured resource profile under 01.05.

| Follow-on ADR | Consequence |
|---|---|
| 03.02–03.05 | Pipeline, modules, orchestration and errors must align with application ownership. |
| 04.01–04.08 | MCP integration is adapted at appropriate protocol boundaries. |
| 07–08 | Governance policy/approval and independent Broker execution retain distinct responsibilities. |
| 09–10 | Credential and persistence access must respect ownership and privilege; concrete mechanisms open. |
| 11–13 | Package separate deployments, enforce containment, collect measured evidence and test boundaries. |

## Validation requirements

| ID | Required evidence / pass condition |
|---|---|
| V-03.01-01 | Gateway, Governance and Broker build and run as distinct applications. |
| V-03.01-02 | Appropriate governance module tests run without the full Compose stack. |
| V-03.01-03 | Gateway and agent artifacts exclude broker-only privileged credential and dispatch implementations. |
| V-03.01-04 | No additional application deployment is introduced without explicit architectural justification. |
| V-03.01-05 | Independent application fault/restart preserves fail-safe and lifecycle guarantees. |
| V-03.01-06 | Local process/container resource use and relevant overhead measured under declared workload and host conditions; compare against calibrated targets when available. |

---

# ADR-03.02 — Gateway Request-Processing Pipeline, ASP.NET Core Middleware & Endpoint Architecture

**Status:** Accepted  
**Selected:** Option B — Layered Protocol-Aware Request Pipeline  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 02–04, 06–08, 11–13

## Context and problem

HTTP admission, MCP protocol correctness, contextual operation authorization and privileged execution authority are different enforcement concerns. An authenticated client permitted to access an MCP endpoint may still be forbidden to invoke a particular tool with particular arguments or resource. Middleware that parses MCP messages independently risks duplicating SDK behavior or breaking lifecycle/streaming. Conversely, individual handlers can accidentally omit mandatory controls. The request pipeline must preserve ADR-02.04 identity and ADR-02.05 failure contracts without requiring every dependency for every operation.

## Alternatives considered

| Option | Security and reliability | Complexity and performance | Operational overhead / Docker fit |
|---|---|---|---|
| A — Middleware-centric governance | Central controls but risks duplicate parsing, incorrect protocol semantics and HTTP-bound approval | Medium–high; body inspection/buffering may add overhead | Low deployment overhead; excellent local footprint but weak protocol fit |
| **B — Layered protocol-aware pipeline (accepted)** | Separate endpoint access, SDK processing, operation governance and independent execution verification; explicit failure boundaries | Moderate; avoids unnecessary duplicate parsing; layered tests | Low; excellent local fit |
| C — Endpoint-centric vertical slices | Strong per-operation clarity but risk of omitted or duplicated security controls | Low–medium; efficient handlers; more discipline required | Low; excellent local fit |

## Accepted decision

1. Use ASP.NET Core middleware and endpoint metadata for HTTP-level transport constraints, authentication, applicable endpoint authorization, admission protection, safe outer error handling and minimized diagnostic correlation.
2. Use the official MCP SDK for supported protocol parsing, lifecycle, negotiation and operation routing according to Domain 04. Do not implement a competing generic middleware parser for MCP business operations. Preserve protocol-required responses, streaming/notification semantics and negotiated capability restrictions.
3. Use explicit operation-oriented application handlers for governed discovery, invocation and supported lifecycle interactions. Construct context from validated identity/provenance, validate applicable operation intent, coordinate authoritative governance and map typed outcomes to the external protocol. Context and authorization are operation-specific; endpoint access never grants tool authority.
4. Preserve receiving-boundary validation in Governance and Broker. Broker independently verifies constrained authority and applicable binding, freshness, consumption, credentials and mandatory evidence conditions before privileged dispatch. Gateway checks cannot substitute for this boundary.
5. Use SDK-integrated MCP endpoints for external MCP and ASP.NET Core Minimal APIs with thin typed handlers for custom internal HTTP/JSON APIs. Administrative/review interactions must use explicitly authorized interfaces where implemented; the external management interface remains open. Health/diagnostic endpoints distinguish startup, operational and security readiness.
6. Apply explicit endpoint access rules, with intentional protocol-compatible or appropriately restricted exceptions. Authentication precedes applicable authorization. Endpoint filters may assist custom HTTP endpoints; they must not be assumed to intercept each individual SDK-handled MCP operation.
7. Apply path-specific dependency requirements. A Vault failure does not necessarily disable authorized discovery/status/health where their own conditions hold. No new unverified allow or direct-target fallback. Required evidence failures obey ADR-02.05; ordinary telemetry can degrade independently when mandatory evidence remains satisfied.
8. Preserve layered identity: stable invocation reference, applicable validated principal/delegation, immutable intent and separate MCP and trace IDs. Trace metadata is diagnostic, not authority. Use W3C Trace Context internally as already accepted.
9. Preserve bounded immediate and lifecycle-oriented contracts. Human approval or long-running execution may outlive the initiating connection. Cancellation/timeout is not proof of absence of external effects. Exact lifecycle progression, cancellation and retry behavior remain open.
10. Maintain logical outcome distinctions before mapping to transport/protocol responses; no universal HTTP 403/202 mapping for MCP denial or pending review. Exact mapping belongs to 03.05 and Domain 04.

### Conceptual processing layers

```mermaid
flowchart TD
    R[Incoming HTTP request] --> H[HTTP transport and admission controls]
    H --> A[Authentication and endpoint access]
    A --> S[Official MCP SDK protocol boundary]
    S --> L[Supported operation routing]
    L --> C[Validated operation context and intent]
    C --> G[Governance coordination]
    G --> O[Governed outcome mapping]
    O --> P[Protocol-correct response]
    G <-->|Authenticated HTTP JSON| GOV[Governance Service]
    GOV -.-> B[Independent Broker execution boundary]
```

Conceptual HTTP ordering: transport limits; outer error handling and diagnostics; routing; authentication; applicable admission limits and authorization; endpoint execution. Pre-authentication and authenticated-principal admission controls can coexist. Exact middleware registration/order, endpoint paths, SDK hooks, schemes, session behavior, limits and policies are not fixed here. Protocol mapping must remain correct even when failures occur outside operation handlers.

| Logical outcome | Meaning |
|---|---|
| Invalid request | Applicable validation failed |
| Unauthenticated | Required identity not established |
| Unauthorized | Applicable policy denies access |
| Approval required | Eligible bound review not established |
| Accepted for processing | Admission acknowledged; completion not established |
| Dependency unavailable | Required dependency cannot satisfy its contract |
| Confirmed success | Sufficient evidence establishes success |
| Confirmed failure | Sufficient evidence establishes failure; possible partial effects characterized |
| Uncertain outcome | Evidence cannot establish the external outcome |

These categories are not an accepted enum or state machine.

## Rationale and consequences

B separates transport and protocol mechanics from application governance, with operation-oriented handlers borrowed from C. It avoids a second MCP parser and provides a clear route for consistent cross-cutting security without making the Gateway the ultimate authority. It also accommodates lifecycle-oriented HTTP contracts without indefinitely blocking the request.

**Benefits:** focused security checks, SDK compatibility, thin endpoints, independent Broker verification, clearer telemetry and failure classification.

**Costs/risks:** incorrect hook placement or mapping can omit operations, middleware ordering can create exposure, repeated context construction can diverge, streaming errors can occur after headers are committed, custom endpoints can bypass common controls.

**Mitigation:** validate all supported operation paths and intentional access exceptions; verify SDK capabilities under Domain 04; separate HTTP and protocol error tests; enforce receiving-boundary checks; test unauthorized and alternate paths independently of the agent.

| Follow-on ADR | Consequence |
|---|---|
| 03.03–03.05 | Explicit interfaces, lifecycle orchestration, validation, safe errors, limits and cancellation. |
| 04.01–04.08 | Final gateway model, protocol versions, hooks, capability coverage, transport/session and response mapping. |
| 06.01–06.04 | Concrete authentication, workload identity, delegation and audience rules. |
| 07–08 | Contextual authorization and lifecycle/authority enforcement, not endpoint access alone. |
| 11.02 | Actual exposure and permitted communication edges. |
| 12–13 | Layer-specific telemetry, durable required evidence, HTTP/protocol/security/fault tests. |

## Validation requirements

| ID | Required evidence / pass condition |
|---|---|
| V-03.02-01 | Protected endpoint access without applicable authentication is rejected. |
| V-03.02-02 | Endpoint authentication does not grant invocation authority. |
| V-03.02-03 | Unsupported operations cannot reach privileged dispatch. |
| V-03.02-04 | Discoverable capability can still be denied at invocation. |
| V-03.02-05 | Selected MCP lifecycle and response behavior conform to negotiated versions/capabilities. |
| V-03.02-06 | Required approval lifecycle survives the original connection without implicit authorization. |
| V-03.02-07 | Policy denial, dependency failure and uncertain execution remain distinguishable. |
| V-03.02-08 | Caller-provided correlation and role claims cannot establish authority. |
| V-03.02-09 | Logs/errors do not disclose prohibited credentials or sensitive payloads. |
| V-03.02-10 | Unrelated dependency faults do not unnecessarily disable otherwise valid paths. |

WebApplicationFactory/TestServer are illustrative candidates for selected pipeline tests, not newly mandated dependencies. Real containerized tests remain necessary for transport, workload authentication and containment claims.

---

# ADR-03.03 — Application Modules, Domain Boundaries, Service Interfaces & Dependency Rules

**Status:** Accepted  
**Selected:** Option B — Explicit Capability-Oriented Modules with Selective Dependency Inversion  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 03–04, 06–10, 12–13

## Context and problem

Folders named Domain or Modules do not establish encapsulation. Uncontrolled dependencies, shared persistence models and generic mutation interfaces may allow callers to bypass reviewer eligibility, approval binding, policy restrictions or Broker verification. The architecture needs explicit responsibility ownership, directional dependencies, coherent state transitions and focused testing without requiring every logical function to be a separate bounded context or assembly.

## Alternatives considered

| Option | Security and reliability | Complexity and performance | Operational overhead / Docker fit |
|---|---|---|---|
| A — Horizontal functional layers | Shared models and repositories risk unclear authority/state ownership | Low initial complexity; efficient calls | Low; excellent footprint, moderate project fit |
| **B — Capability-oriented modules (accepted)** | Strong rule encapsulation and explicit interfaces; focused failure and ownership tests | Moderate complexity; efficient in-process interactions | Low runtime, moderate build overhead; excellent fit |
| C — Strict assembly-per-module architecture | Stronger compile-time encapsulation; not runtime security isolation | High project/mapping/build complexity; similar runtime performance | Low runtime, high development overhead; useful selectively |
| D — Pure vertical slices | Focused handlers but shared invariants may become duplicated or fragmented | Low–medium complexity; efficient calls | Low runtime overhead; excellent local fit, weaker domain ownership unless supplemented |

## Accepted decision

1. Organize applications around coherent capabilities and responsibility ownership. Modules expose controlled application-facing operations and encapsulate their internal rules and state mutations. Use vertical slices for use-case organization within those boundaries, not as a replacement for shared domain invariants.
2. Apply selective Clean Architecture principles and ports/adapters to isolate domain logic from HTTP, MCP, database, policy and credential infrastructure where relevant. Avoid mandatory interfaces for every class or artificial domain layers for adapter-only functions.
3. Use explicit directional module contracts; prohibit circular dependencies. Cross-module coordination may use published interfaces, with direct dependencies only where explicit, justified and acyclic.
4. Use selective assembly isolation where it materially strengthens compile-time enforcement. Exact project count, assembly boundaries and repository layout are not mandated. Code-level encapsulation reduces accidental misuse; it does not establish an adversarial security boundary within a compromised process.
5. Cross-deployment communication follows ADR-02.03; no references to another deployment's private implementation assembly or direct manipulation of its private state as a substitute for its published contract.
6. Separate untrusted DTOs, validated principal/delegation context, immutable intent, applicable constrained authority and independently verified execution context. An identifier, type name, boolean or authenticated workload alone is never proof of execution authority.
7. Expose protected dispatch only through a controlled Broker path that enforces all applicable verification, atomic admission/consumption, freshness, credential and mandatory evidence requirements. No generic privileged executor or administrative state mutation may bypass authoritative rules.
8. Keep shared libraries narrowly scoped to owner-defined versioned contracts and technical primitives. Do not distribute shared mutable business models, private persistence entities or privileged Broker implementations.
9. Preserve separate lifecycle ownership and access checks for read, approve, cancel, resubmit and administrative operations; possession of a record identifier does not grant access.
10. Do not mandate a mediator, event bus, generic repository, DDD framework or per-layer assemblies. CQRS, domain events, workers and command processing remain ADR-03.04 decisions; persistence mechanisms remain Domain 10 decisions.

### Candidate module inventory (logical responsibilities, not mandatory assemblies)

| Application | Responsibility | Ownership and constraints |
|---|---|---|
| Gateway | MCP Protocol Adapter | SDK integration and external outcome mapping; no privileged dispatch |
| Gateway | Request Context | Construct applicable trusted operation context from validated inputs |
| Gateway | Governed Discovery | Coordinate eligible exposure; never grant invocation authority |
| Gateway | Governed Invocation | Validate intent and coordinate governance through authenticated interfaces |
| Gateway | Lifecycle Interaction | Applicable status/interaction mapping subject to ownership checks; enabled features open |
| Governance | Capability Registry | Curated capability metadata, trust, enablement and exposure rules |
| Governance | Policy & Risk | Contextual OPA/application policy coordination and risk outcomes |
| Governance | Approval Management | Eligible review and request-bound lifecycle rules |
| Governance | Execution Authority | Establish applicable constrained execution authority; exact issuer/representation open |
| Governance | Governed Operation Coordination | Coordinate applicable registry, policy, review and authority interactions |
| Governance | Governance Administration | Authorized management use cases through authoritative module operations |
| Broker | Authority Verification | Independently validate exact operation and applicable authority |
| Broker | Execution Lifecycle | Controlled execution admission, dispatch attempts and observed outcomes |
| Broker | Credential Access | Encapsulate approved downstream credential acquisition and use |
| Broker | Protected MCP Integration | Enrolled upstream MCP adapters and constrained invocation |
| Broker | Execution Evidence | Minimized correlated verification, dispatch and outcome evidence |

Credential access, MCP integration and other adapter-only groups need not be separate domain modules. Identity integration, telemetry and infrastructure access are placed according to their applicable responsibility and later ADRs. No schema, direct dependency or endpoint inventory is implied.

### Illustrative module interactions

```mermaid
flowchart TD
    API[Governance HTTP endpoints] --> CO[Governed operation coordinator]
    API --> AD[Authorized administration]
    CO --> R[Registry published interface]
    CO --> P[Policy and risk published interface]
    CO --> A[Approval published interface]
    CO --> E[Authority published interface]
    AD --> R
    AD --> A
    P --> O[OPA adapter]
```

```mermaid
flowchart TD
    REQ[Broker execution request] --> V[Independent authority verification]
    V --> G{All applicable admission conditions satisfied?}
    G -->|No| X[Reject or safe unavailable outcome]
    G -->|Yes| C[Controlled execution path]
    C --> S[Scoped credential adapter]
    C --> M[Protected MCP adapter]
    C --> O[Execution outcome and evidence]
    M --> T[Enrolled protected MCP server]
```

Diagrams show responsibilities and dependency direction, not finalized transaction, verification, credential or evidence ordering. Required pre-dispatch evidence and authoritative consumption must be enforced before the external effect where applicable; post-effect evidence faults require recovery or explicit uncertainty, not fictional rollback.

### Candidate interface contracts (non-normative names)

| Responsibility | Example interface |
|---|---|
| Request context | `ITrustedRequestContextFactory` |
| Discovery | `IGovernedDiscoveryHandler` |
| Invocation | `IGovernedInvocationHandler` |
| Registry | `ICapabilityRegistry` |
| Policy | `IPolicyEvaluator` |
| Approval | `IApprovalService` |
| Authority establishment | `IExecutionAuthorityService` |
| Independent verification | `IExecutionAuthorityVerifier` |
| Scoped credentials | `IDownstreamCredentialProvider` |
| Protected invocation | `IProtectedToolInvoker` |
| Required security evidence | `ISecurityAuditWriter` |

Illustrative interface shape inside Broker:

```csharp
internal interface IProtectedToolDispatcher
{
    Task<ExecutionOutcome> DispatchAsync(
        VerifiedExecutionContext context,
        CancellationToken cancellationToken);
}
```

This is not a finalized signature or a security proof. A verified context must not be constructible from arbitrary caller DTOs or accepted simply because it has a particular type. Restrict its creation to the verified path; prevent mutation/substitution of bound intent; enforce current applicability and atomic single-use admission where required. Exact mechanisms remain ADR-08.02–08.04 and Domain 10 decisions.

### Dependency rules

| ID | Accepted rule |
|---|---|
| DR-01 | Cross-deployment calls use accepted authenticated HTTP contracts, not another deployment's implementation assembly. |
| DR-02 | Modules own internal business rules and state mutations. |
| DR-03 | Cross-module interaction uses explicitly published interfaces/contracts. |
| DR-04 | Circular module dependencies are prohibited. |
| DR-05 | Domain logic has no direct dependency on external infrastructure SDKs or HTTP-specific framework types. |
| DR-06 | Infrastructure access is encapsulated behind appropriate adapters. |
| DR-07 | Gateway/agent do not receive or reference broker-only privileged credential and dispatch implementations. |
| DR-08 | Generic administration/repository access cannot bypass authoritative approval or authority transitions. |
| DR-09 | Untrusted transport DTOs are not validated security context or verified authority. |
| DR-10 | Mandatory security behavior does not depend on optional diagnostics; required durable security evidence remains mandatory. |
| DR-11 | Shared libraries contain narrow technical primitives or published contracts, not shared business implementation. |
| DR-12 | Applicable authorization and lifecycle ownership checks hold regardless of identifier possession. |

### Illustrative code organization

```text
src/
  Gateway/
    Api/                 # composition root, HTTP boundary
    Application/         # context, discovery, invocation, lifecycle
    Infrastructure/      # MCP and authenticated governance clients
  Governance/
    Api/
    Application/         # coordination use cases
    Modules/
      CapabilityRegistry/
      PolicyAndRisk/
      Approvals/
      ExecutionAuthority/
      Administration/
  Broker/
    Api/
    Application/         # verification, execution lifecycle, evidence
    Infrastructure/      # Vault, protected MCP adapters
  Contracts/             # owner-defined published contracts
workloads/               # demo agent and protected MCP workloads
tests/                   # unit, component, integration, architecture, protocol
scenarios/
deploy/
docs/
```

A complex module may contain Contracts, Application (feature slices), Domain and Infrastructure directories. A simpler adapter need not. Paths and project count are illustrative; directory names alone do not enforce dependencies. The precise architecture-test implementation is deferred to Domain 13.

## Rationale and consequences

B captures the useful discipline of strict module architecture and feature-oriented organization without imposing dozens of assemblies. A offers simplicity but weaker ownership; C is useful selectively but too prescriptive universally; D improves feature locality but needs coherent domain rules to avoid fragmented security transitions. B supports the accepted three applications, preserves Broker independence and introduces no required extra infrastructure.

**Benefits:** explicit ownership, controlled state mutations, focused unit/component tests, independent Broker verification, reduced coupling, clear adapter boundaries.

**Costs/risks:** poor interface design may hide broad state access, shared contracts may grow into a shared domain, module isolation may be mistaken for runtime protection, coordination may accumulate complexity.

**Mitigation:** test dependency rules, inspect build artifacts, use owner-defined narrow contracts, validate authoritative transitions and real bypass paths, keep optional patterns proportional to the product.

| Follow-on ADR | Consequence |
|---|---|
| 03.04–03.05 | Commands, orchestration, validation, error/cancellation behavior respect module ownership. |
| 04.03–04.05 | Map tool metadata and MCP types at adapter boundaries. |
| 06 | Establish trusted identity/delegation representation and provenance. |
| 07 | Define concrete registry, policy and risk business contracts. |
| 08 | Define review, authority, verification, dispatch and outcome mechanisms within controlled paths. |
| 09 | Broker-owned privileged credential adapters and scoped access. |
| 10 | Authoritative state ownership, atomic transitions and durable persistence. |
| 12 | Minimized operational and mandatory security evidence. |
| 13 | Automated dependency, interface, state-transition, security and runtime tests. |

## Validation requirements

| ID | Required evidence / pass condition |
|---|---|
| V-03.03-01 | No circular dependencies between declared modules. |
| V-03.03-02 | Domain logic does not directly depend on prohibited infrastructure implementations. |
| V-03.03-03 | Cross-deployment references limited to appropriate published contracts and technical primitives. |
| V-03.03-04 | Approval transitions cannot bypass applicable lifecycle rules through another handler or administrative path. |
| V-03.03-05 | Untrusted DTOs cannot directly authorize privileged dispatch. |
| V-03.03-06 | Broker verification independently testable without Gateway participation. |
| V-03.03-07 | Alternate application handlers cannot dispatch while omitting mandatory checks. |
| V-03.03-08 | Module-private persistence cannot be used to bypass authoritative interfaces. |
| V-03.03-09 | Gateway/agent do not acquire broker-only privileged adapters or credentials. |
| V-03.03-10 | Architecture tests or build-time controls detect prohibited references and encapsulation violations. |

---

# 4. Cross-slice consistency and traceability

## 4.1 Combined interpretation

```mermaid
flowchart TD
    A[Agent or deterministic MCP client] --> H[Gateway HTTP boundary]
    H --> S[MCP SDK adapter]
    S --> F[Operation-oriented handler and validated context]
    F -->|Authenticated HTTP JSON| C[Governance modular monolith]
    C --> D{Applicable governance outcome}
    D -->|Deny| R[Governed rejection]
    D -->|Review required| P[Bound review lifecycle]
    D -->|Allow| E[Constrained execution authority]
    P -->|Eligible review and applicable authority| E
    E --> B[Independent Broker verification]
    B --> V{Applicable admission conditions hold?}
    V -->|No| R
    V -->|Yes| M[Controlled privileged execution]
    M --> O[Observed outcome and durable evidence]
```

Illustrative only. Exact authorized call directions, MCP response mapping, review delivery, revalidation, persistence and dispatch sequencing remain open. No authorization is granted merely by a pending/approved status or successful HTTP response.

| Accepted requirement | Backend realization |
|---|---|
| UC-01, FR-02, SEC-05 | Separate discovery and fresh invocation handling; registry ownership |
| UC-02/03, FR-01/04/07/08, SEC-01–04/07 | Validated context, contextual governance and independent Broker checks |
| UC-04/05, FR-05/06, SEC-06 | Approval module, immutable intent and constrained authority enforcement |
| UC-06, FR-10/11, SEC-10 | Lifecycle outcomes, path-specific gating and explicit uncertainty |
| UC-07, FR-09/15, SEC-08/09/13/14 | Broker-only privileged integration, independent containment tests and documented host boundary |
| UC-08, FR-12/14, SEC-11 | Layered correlation and minimized mandatory evidence distinct from diagnostics |
| FR-03, SEC-12 | SDK-integrated, negotiated protocol-correct handling |
| FR-13 | Authorized administration through controlled module interfaces |

Example: a curated simulated restart of `staging-service-a` may require review. A later request for `production-service-a` or altered bound arguments cannot inherit the original approval. The Gateway coordinates governance; the Broker independently checks applicable authority and rejects mismatches before privileged dispatch. This is an example, not a fixed tool definition or authorization format.

## 4.2 Explicit non-decisions register

| Open topic | Owning ADR |
|---|---|
| CQRS, command dispatch, domain events, mediator and orchestration | 03.04 |
| Background workers, durable processing, polling/callbacks | 03.04, 08.03–08.05 |
| Concrete validation, errors, configuration, limits, deadlines and cancellation | 03.05 |
| Gateway proxy/virtual/hybrid model, SDK hooks, protocol versions, tool schemas, transports, sessions, Tasks and optional features | 04.01–04.08 |
| Agent workflow, memory, model settings and evaluation | 05.01–05.06 |
| Authentication schemes, OAuth/OIDC, audience, claims, delegation and workload credentials | 06.01–06.04 |
| OPA topology, policy format, risk classification, cache/freshness/revocation | 07.01–07.05 |
| Review state machine, authority encoding/canonicalization, expiry, replay and exact verification | 08.01–08.02 |
| Dispatch jobs, idempotency, reconciliation, compensation and terminal outcomes | 08.03–08.05 |
| Vault auth, scopes, leases, rotation and revocation | 09.01–09.02 |
| ORM, schemas, ownership implementation, transaction/locking/isolation, durability and recovery | 10.01–10.04 |
| Exact Compose packaging, network edges, ports, transport security and host hardening | 11.01–11.04 |
| Instrumentation, audit schema, storage ordering, integrity, retention and dashboards | 12.01–12.05 |
| Test framework additions, exact fixtures, benchmark methodology and final resource/SLO budgets | 13.01–13.05, 01.05 calibration |

## 4.3 Decision record limitations and follow-up

The source ADR-000 recommends Domain 04 before Domain 03; accepting this batch does not change that dependency relationship. These decisions establish architectural responsibilities independent of concrete MCP hooks. Domain 04 must verify SDK feasibility and protocol compliance before those hooks are fixed; any material incompatibility requires revisiting the affected numbered ADR explicitly. No SDK API availability, benchmark, security proof, successful implementation or test result is asserted here.

The architecture evaluation's illustrative module names, C# interfaces, solution paths and conceptual pipeline ordering are retained as guidance, not frozen implementation decisions. The acceptance date records the explicit confirmation date rather than the earlier evaluation date. No additional owner selection is inferred.

| Slice | Status |
|---|---|
| 03.01 | Accepted — B |
| 03.02 | Accepted — B |
| 03.03 | Accepted — B |
| 03.04 | Open |
| 03.05 | Open |

**Domain 03: 3/5 slice decisions accepted.** Domain 01 and Domain 02 remain accepted (5/5 each). ADR-000 remains Proposed. All validation obligations remain unexecuted; Domain 13 records passed, failed, skipped and inconclusive evidence. Security gates remain mandatory and numeric SLOs provisional. Material changes must revise or supersede the owning decision rather than silently alter the accepted record.

# ADR-03 — Backend Architecture: .NET 10 / ASP.NET Core (Batch 03.04–03.05)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Included decisions:** ADR-03.04, ADR-03.05  
> **Status:** **Accepted** — project owner explicitly selected Option B for both slices  
> **Decision date:** 2026-11-26  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (source status: Proposed)  
> **Supersedes:** None  
> **Implementation status:** Architecture accepted; implementation and validation not completed  
> **Domain 03 status:** All five slices accepted

## 0. Decision summary and compatibility review

| Slice | Accepted option | Decision |
|---|---|---|
| 03.04 | **B — Hybrid Command-Driven Orchestration with Durable Lifecycle Processing** | Use explicit handlers, selective CQRS, deterministic application coordination, bounded immediate processing and durable lifecycle progression through native .NET hosted workers where required. |
| 03.05 | **B — Layered Validation, Explicit Outcomes & Risk-Aware Execution Controls** | Use explicit expected outcomes, safe boundary-specific errors, layered validation, bounded concurrency, authoritative atomic transitions, lifecycle-aware cancellation, operation-specific resilience and validated application-owned configuration. |

The owner selected both recommended options without modification. No conflict requiring revision of an accepted predecessor was identified. Consolidation does not merge decision identities. Illustrative code, timings, interface names, diagrams and candidate mechanisms are not additional binding implementation decisions. ADR-000 remains Proposed; its fixed constraints and invariants remain binding.

### 0.1 Source records

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` — ADR-01.01–01.03.
- `ADR-01-domain-operational-model-quality-attributes.md` — ADR-01.04–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` — ADR-02.01–02.02.
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.03–02.05.
- `ADR-03-domain-backend-architecture-application-structure.md` — ADR-03.01–03.03.
- Domain 03 batch 03.04–03.05 option evaluation and explicit project-owner selection B/B in the project conversation.

### 0.2 Accepted predecessors and compatibility

| ADR | Accepted choice | Binding consequence |
|---|---|---|
| 01.01 | B — Bounded Governance Product | Curated capabilities, one demonstration agent, deterministic MCP client; UC-01–UC-08; no general workflow platform. |
| 01.02 | B — Explicit Identity Model | Distinguish human, agent, client, reviewer, administrator, operator and workload authority even during deferred work. |
| 01.03 | B — Risk-Driven Functional Baseline | FR-01–FR-15, SEC-01–SEC-14; mandatory security and protocol requirements apply to every processing path. |
| 01.04 | B — Reproducible Local Operations | Controlled provisioning, startup/operational/security readiness, safe restart and explicit reset. |
| 01.05 | B — Risk-Tiered Quality Attributes | Hard security/protocol gates; numeric SLOs and resource limits provisional until calibration. |
| 02.01 | B — Hybrid Trust-Boundary-Aligned Deployment | Three core deployments: Gateway, Governance Service and Broker; hosted workers do not require additional deployments. |
| 02.02 | B — Governance Authority with Independent Execution Enforcement | Governance establishes constrained authority; Broker independently verifies before privileged dispatch. |
| 02.03 | C — Hybrid HTTP/Lifecycle Communication | Authenticated versioned internal HTTP/JSON; bounded interactions and explicit long-lived lifecycle outcomes. |
| 02.04 | B — Layered Request Identity | Distinct security, business and observability identities; immutable intent, validated provenance, durable correlation and lifecycle access control. |
| 02.05 | B — Dependency-Aware Fail-Safe Architecture | Path-specific gating, authoritative atomic transitions, bounded freshness, explicit uncertainty and mandatory evidence durability. |
| 03.01 | B — Responsibility-Aligned Modular Applications | Lightweight modular Gateway, Governance modular monolith, security-oriented modular Broker. |
| 03.02 | B — Layered Protocol-Aware Request Pipeline | HTTP admission, SDK protocol processing and application handlers remain distinct; SDK-integrated MCP and custom internal Minimal APIs. |
| 03.03 | B — Capability-Oriented Modules with Selective Dependency Inversion | Feature-oriented use cases, explicit module contracts, ownership and DR-01–DR-12 dependency rules. |

### 0.3 Fixed baseline and security invariants

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native local Ollama; Keycloak; OPA + application policies; PostgreSQL; HashiCorp Vault; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana; Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime workloads except Ollama are containerized. Host development/test tools are permitted. No cloud or Kubernetes; no additional mandatory infrastructure or architectural library is introduced by this batch. New dependencies require recorded justification and local resource-cost evaluation.

| ID | Binding guarantee |
|---|---|
| INV-01 | No model-derived authority |
| INV-02 | Authenticated principal and applicable delegation |
| INV-03 | Least privilege |
| INV-04 | Deny by default |
| INV-05 | Discovery is not invocation authorization |
| INV-06 | Request-bound, bounded approval |
| INV-07 | Independent Broker verification |
| INV-08 | Bypass resistance within defined threat model |
| INV-09 | Credential separation and intended audience |
| INV-10 | Explicit uncertain outcomes and safe retry semantics |
| INV-11 | Correlated, minimized evidence |
| INV-12 | Supported/negotiated MCP protocol correctness |
| INV-13 | Independent deterministic security validation |
| INV-14 | Explicit host trust boundary |

Code-level encapsulation and hosted workers are not adversarial runtime isolation. Docker segmentation alone does not prove containment. No claim is made against a compromised host, privileged administrator or kernel. Single-host operation does not constitute high availability.

---

# ADR-03.04 — Commands, Execution Orchestration, Background Workers & Asynchronous Processing

**Status:** Accepted  
**Selected:** Option B — Hybrid Command-Driven Orchestration with Durable Lifecycle Processing  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 01–13

## Context and architectural problem

Discovery, metadata retrieval and policy coordination can use bounded request–response processing. Human review, deferred execution, expiration and interrupted execution recovery may outlive an HTTP connection or process. Non-blocking `async/await` is not equivalent to durable asynchronous processing. An in-memory task or queue alone cannot establish recovery obligations for accepted work. Orchestration must preserve module ownership, immutable intent, applicable authority, independent Broker checks and evidence across time and process boundaries without building a general-purpose workflow engine.

## Alternatives considered

| Option | Design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Request-Centric Command Processing with Limited Background Workers | Explicit request handlers; durable review and later resumption; limited maintenance/recovery workers | Compliant if long-lived obligations remain durable; fragmented recovery and handler-specific checks are risks | Low–medium; efficient short operations; more complex as lifecycles grow | Low overhead; excellent local footprint, good V1 fit |
| **B — Hybrid Command-Driven Orchestration with Durable Lifecycle Processing (accepted)** | Selective CQRS, deterministic coordination, immediate and deferred work, native hosted workers and durable state | Explicit ownership and recovery; common applicable security gates for all paths | Medium; avoids unnecessary scheduling for bounded work; durable work adds necessary coordination | Low–medium; excellent local fit, no new infrastructure |
| C — Fully Asynchronous Durable Job Processing | All protected invocations enter durable job lifecycles; workers progress them; bounded non-execution operations remain immediate | Uniform admission/recovery model; still needs freshness, verification and safe retries | Medium–high; scheduling/persistence overhead for short calls; more work claiming | Medium; very good local fit, potentially disproportionate |
| D — Dedicated Workflow Engine and Message-Driven Processing | External workflow runtime and/or message infrastructure; distributed scheduling and workers | Engine-assisted timers/recovery but additional authority surfaces, replay and serialized-state risks | High; additional coordination and dependencies; no automatic exactly-once external effects | High; moderate local fit; new dependencies require explicit ADR justification |

Comparisons are qualitative; no benchmark or security proof is implied. A must not hold human review indefinitely inside a request. D is not adopted and cannot silently alter the accepted topology or contracts.

## Accepted decision

1. Use explicit application handlers and **selective application-level CQRS** where separation improves use-case clarity, ownership and testing. Commands request operations or mutations; queries retrieve information without intended business-state mutation. Both require applicable authorization. A read-only protected tool invocation can be a command because it initiates governed execution; audit writes do not by themselves turn a query into a business mutation.
2. Apply deterministic, application-owned orchestration within existing boundaries. Gateway coordinates protocol operations and outcome mapping; Governance coordinates registry, policy, risk, review and constrained authority; Broker owns independent verification, execution progression, privileged dispatch and outcome handling. Do not delegate authoritative progression to the LLM or introduce a global orchestration service.
3. Use bounded immediate processing where appropriate, and independently owned durable lifecycles where operations must outlive the initiating connection or survive restart. Scheduling choice does not relax mandatory security, state or audit obligations. Immediate execution may still require durable authority consumption and attempt evidence.
4. Establish durable processing responsibility through committed authoritative lifecycle state using the selected PostgreSQL infrastructure. Do not acknowledge durable acceptance solely because an in-memory task was started or queued. Exact admission, handoff, work selection and transaction implementation remain open.
5. Use native .NET hosted background processing within existing Governance and Broker applications where needed (`IHostedService` / `BackgroundService` are appropriate mechanisms). Gateway does not own a durable execution worker by default. No fourth core backend deployment, mandatory external message broker or workflow engine is introduced.
6. Use explicit per-work-unit dependency scopes, bounded processing, cancellation and observable worker failures. Do not capture request-scoped services, `HttpContext`, or an unverified serialized principal for later execution. Worker startup is not proof of security readiness.
7. Preserve stable operation identity, immutable bound intent, validated principal/delegation provenance and applicable authority across processing scopes, restarts and traces. A queued operation, previous approval status, event or worker identity is not execution authority. The Broker independently verifies applicable authority and remaining admission conditions before privileged dispatch.
8. Require authoritative atomic security-critical transitions, including at-most-one successful consumption of single-use authority. Recover interrupted operations safely; do not blindly replay uncertain non-idempotent effects. Admission, dispatch and confirmed completion remain distinct.
9. Permit selective in-process domain events for meaningful business facts where useful. Events must not grant authority or replace required durable handoff/evidence. Do not mandate event sourcing, distributed event bus, Saga framework, mediator library or Transactional Outbox for every operation.
10. Preserve ADR-02.03 internal HTTP/lifecycle contracts and ADR-03.03 module boundaries. Backend deferred execution does not select MCP Tasks, polling, callbacks, session behavior, concrete wire outcomes or protocol extensions.

### Application processing view

```mermaid
flowchart TD
    R[Incoming governed operation] --> H[Application handler]
    H --> C{Required processing lifecycle}
    C -->|Bounded immediate| I[Immediate application processing]
    C -->|Independent durable lifecycle| D[(Authoritative lifecycle state)]
    T[Authorized review or applicable trigger] --> D
    D --> W[Hosted worker]
    W --> O[Owning application coordinator]
    I --> V[Applicable security and state checks]
    O --> V
    V --> G{Conditions hold?}
    G -->|No| X[Reject or safely hold]
    G -->|Yes and execution required| B[Independent Broker verification and controlled dispatch]
    G -->|Other permitted operation| N[Permitted progression]
    B --> E[Observed outcome and required evidence]
    N --> E
    X --> E
```

Illustrative responsibility flow, not a universal queue, state machine, transaction order or execution sequence. Non-execution operations do not require Broker dispatch. Required pre-dispatch evidence and authority conditions remain binding even though the diagram summarizes outcome recording at the end.

### Selective CQRS and orchestration conventions

| Concern | Accepted direction / illustration |
|---|---|
| Commands | Explicit use cases, e.g. `RegisterCapability`, `DisableCapability`, `RequestApproval`, `ReviewApproval`, `SubmitExecution`, `RequestCancellation`. |
| Queries | Explicit use cases, e.g. `DiscoverCapabilities`, `GetApprovalStatus`, `GetExecutionStatus`, `GetExecutionResult`; enforce exposure and ownership. |
| Handler invocation | Direct DI and narrow handlers are suitable; no generic dispatcher or third-party mediator is mandatory. |
| Read/write model | Application-level separation where useful; no separate databases, services or event sourcing mandated. |
| Governance coordination | Explicitly coordinate owner-defined module interfaces, not private state bypasses. |
| Broker coordination | Controlled execution path shared by immediate and deferred processing; independently verify authority. |
| Domain events | Optional meaningful facts such as `CapabilityDisabled`, `ApprovalReviewed`, `ApprovalExpired`, `ExecutionOutcomeRecorded`; not permission to dispatch. |

Illustrative interface, not a finalized signature or shared framework:

```csharp
public interface ICommandHandler<TCommand, TResult>
{
    Task<TResult> HandleAsync(
        TCommand command,
        CancellationToken cancellationToken);
}
```

A `SubmitExecution` command is an untrusted operation request until applicable verification. An authority reference is not proof by itself. Bound intent and authority representation remain ADR-08.02 decisions.

### Hosted processing ownership

| Application | Candidate responsibilities |
|---|---|
| Gateway | Protocol-related maintenance only if required; no durable execution ownership by default. |
| Governance Service | Approval expiration, eligible lifecycle progression and governance recovery. |
| Broker | Deferred execution processing, interrupted execution recovery and outcome reconciliation. |

```mermaid
flowchart TB
    subgraph GOV[Governance Service container]
        A[ASP.NET Core host] --> G[Governance modules]
        W[Hosted lifecycle worker] --> G
    end
    subgraph BR[Broker container]
        H[ASP.NET Core host] --> B[Execution lifecycle]
        X[Hosted execution worker] --> B
        B --> V[Independent verification]
        V --> P[Controlled privileged path]
    end
    G -->|Authenticated HTTP JSON| H
    G -.-> DB[(PostgreSQL)]
    B -.-> DB
```

No shared unrestricted database access is implied. Owner-specific state permissions, work claims, scheduling and exact worker count remain open.

Illustrative .NET hosting pattern:

```csharp
public sealed class LifecycleWorker(IServiceScopeFactory scopeFactory)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var processor = scope.ServiceProvider
                .GetRequiredService<ILifecycleProcessor>();
            await processor.ProcessNextBatchAsync(stoppingToken);
        }
    }
}
```

This is a hosting/scope illustration only, not production-ready worker code. It omits explicit error handling, claims, bounded batch implementation, backpressure, verification and recovery. The two-second interval, polling and interface name are not accepted specifications. In .NET 10, `BackgroundService.ExecuteAsync` executes entirely in the background; do not rely on its initial synchronous portion to block application startup. Explicit security readiness is required. Concrete SDK/host API behavior must be verified during implementation.

### Accepted processing rules

| ID | Rule |
|---|---|
| PR-01 | Commands and queries respect owning module interfaces. |
| PR-02 | Long-lived operation lifecycles must not depend on the initiating connection. |
| PR-03 | Fire-and-forget in-memory tasks cannot own mandatory durable operations. |
| PR-04 | Background workers use explicit per-work-unit scopes. |
| PR-05 | Deferred execution preserves immutable intent and verifiable authority context. |
| PR-06 | Worker identity does not replace operation-specific authorization. |
| PR-07 | Protected dispatch always passes independent Broker verification. |
| PR-08 | Background processing and recovery remain resource-bounded. |
| PR-09 | Unknown execution outcomes cannot trigger blind non-idempotent retries. |
| PR-10 | Operation acceptance, dispatch and confirmed completion remain distinguishable. |
| PR-11 | Security-critical transitions use authoritative state and appropriate atomicity. |
| PR-12 | Module or domain events do not independently grant execution authority. |

## Rationale and consequences

B matches the accepted HTTP/lifecycle architecture without forcing every operation into a job or adding a workflow runtime. It balances latency for bounded work with necessary durability, recovery and independent enforcement. A is simpler but risks fragmented lifecycle progression; C is viable if later evidence justifies uniform scheduling; D adds disproportionate operational and security complexity.

**Benefits:** explicit use-case ownership, testable coordination, durable review/recovery, bounded local footprint, independent Broker checks, focused background processing.

**Costs/risks:** coordination and lifecycle state require engineering; work claims and recovery can race; stale authority can accumulate in backlogs; workers compete with HTTP and infrastructure workloads; incomplete handoff can strand accepted work; in-process failure can interrupt multiple hosted functions.

**Mitigations:** explicit owner contracts and authoritative transitions; bounded admission and processing; freshness and independent verification; recoverable handoff obligations; observable readiness and failures; no blind retries; deterministic tests and calibrated resource measurements. Exact mechanisms remain with the owning ADRs.

| Follow-on ADR | Required consequence |
|---|---|
| 03.01, 03.03, 03.05 | Preserve deployment/module boundaries and common processing conventions. |
| 04.05–04.08 | Map invocation, cancellation, sessions and deferred outcomes to supported MCP behavior; evaluate Tasks independently. |
| 05.05 | Agent workflow is separate from authoritative backend orchestration. |
| 06.02–06.03 | Establish valid workload and applicable delegated authority during deferred processing. |
| 07.03–07.05 | Specify policy/trust freshness, risk and changes affecting progression. |
| 08.01–08.02 | Define review state machine and request-bound authority validity/consumption. |
| 08.03–08.05 | Define scheduling, dispatch, idempotency, cancellation, recovery and observed outcomes. |
| 09.01–09.02 | Broker-controlled scoped credential acquisition/use and lifecycle. |
| 10.01–10.03 | Define state ownership, durable records, work claiming, handoff and atomic transitions. |
| 11.01–11.04 | Worker resource allocation, startup/shutdown and container lifecycle. |
| 12.01–12.05 | Observe worker health, backlog, processing latency and minimized lifecycle evidence. |
| 13.01–13.05 | Validate immediate/deferred processing, concurrency, failure and recovery. |

## Validation requirements

| ID | Required evidence / pass condition |
|---|---|
| V-03.04-01 | Command handlers preserve module ownership and dependency rules. |
| V-03.04-02 | Required approval lifecycles survive closure of the initiating connection. |
| V-03.04-03 | Accepted durable operations survive supported application restarts. |
| V-03.04-04 | Background processing cannot bypass independent Broker verification. |
| V-03.04-05 | Expired, modified or invalid execution authority does not enable dispatch. |
| V-03.04-06 | Concurrent workers cannot successfully consume the same single-use authority more than once. |
| V-03.04-07 | Unknown external outcomes do not trigger unsafe automatic retries. |
| V-03.04-08 | Background workers create and dispose appropriate dependency scopes. |
| V-03.04-09 | Worker failures are observable and lead to safe recovery or controlled unavailability. |
| V-03.04-10 | Background processing remains bounded under controlled overload. |
| V-03.04-11 | Required operation evidence remains correlated across separate processing scopes and traces. |
| V-03.04-12 | Governance and execution workers do not require agent or LLM participation to enforce security. |
| V-03.04-13 | Immediate and deferred processing paths satisfy the same applicable security invariants. |

Validation requirements are accepted; execution and evidence collection remain Domain 13 work.

---

# ADR-03.05 — Error Handling, Validation, Concurrency, Cancellation & Configuration Conventions

**Status:** Accepted  
**Selected:** Option B — Layered Validation, Explicit Outcomes & Risk-Aware Execution Controls  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 01–13

## Context and architectural problem

The platform must distinguish technical faults, expected governance decisions and evidence-based execution outcomes. An HTTP timeout after a protected side effect does not prove failure, success or rollback. Concurrent valid-looking requests can violate approval or single-use authority constraints if transitions are not atomic. Client disconnect, business cancellation, processing deadlines and host shutdown have different meanings. Invalid configuration or inconsistent validation can undermine security. Common conventions must preserve the different responsibilities of Gateway, Governance and Broker without hiding critical behavior behind generic framework pipelines.

## Alternatives considered

| Option | Design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Framework-Centric Error Handling and Validation | Conventional framework binding, exceptions, middleware, options and per-handler resilience | Can comply with explicit additions; risks inconsistent classification, race handling and protocol mapping | Low–medium; low runtime overhead; handler duplication | Low; excellent local footprint, moderate V1 fit |
| **B — Layered Validation, Explicit Outcomes & Risk-Aware Execution Controls (accepted)** | Native boundary mechanisms plus explicit outcomes, domain rules, authoritative concurrency and operation-specific resilience | Strong fit for fail-safe processing, accurate uncertainty and independent checks | Medium; low–medium overhead; focused tests and clear ownership | Low–medium; excellent local fit |
| C — Centralized Application Framework with Mandatory Processing Pipelines | Shared mediator, validators, result types, generic transactions/retries and processing behaviors | Consistency possible; universal transactions/retries can be unsafe; common failure surface | High; additional abstraction and framework tests | Medium; very good local footprint, disproportionate for V1 |
| D — Risk-Tiered Specialized Processing Frameworks | Distinct frameworks for queries, governance mutations and privileged execution | Strong specialization if trusted classification and consistent guarantees hold; divergence risk | High; multiple implementations/test matrices | Medium; very good local fit, useful selectively |

Comparisons are qualitative. B incorporates risk-aware specialization without adopting D's multiple frameworks. No specific validation, mediator or resilience library is mandated.

## Accepted decision

1. Represent expected business/governance outcomes explicitly using typed application results or equivalent clear contracts. Handle unexpected technical exceptions safely at appropriate boundaries. Preserve durable execution outcome semantics separately from transport and exception outcomes.
2. Use boundary-specific mapping: custom internal HTTP APIs use appropriate HTTP conventions and Problem Details where suitable; MCP uses supported negotiated SDK/protocol behavior; workers record evidence-based lifecycle outcomes. Do not force generic HTTP error bodies into MCP protocol messages.
3. Apply layered validation: transport, protocol/contract, application semantics, authoritative domain state and security enforcement. Receiving boundaries independently validate applicable provenance and authority. Schema validity and endpoint authentication are not invocation authorization.
4. Bound HTTP admission, application execution and dependency pressure independently. Require authoritative atomic security-critical transitions, including single-use authority consumption. Process-local concurrency primitives alone cannot enforce durable cross-process correctness.
5. Apply path-specific dependency gating and bounded deadlines. Fail closed when applicable identity, policy, approval, authority, credentials or required evidence cannot be established. Unrelated paths may remain available only where their requirements hold. Do not replace authoritative security checks with readiness or rate-limit decisions.
6. Distinguish HTTP request cancellation, operation deadlines, authorized business cancellation and host shutdown. Preserve required durable lifecycles after connection loss. Post-dispatch cancellation/timeout does not prove absence or reversal of external effects.
7. Use operation-specific retry eligibility based on applicable authority, identity, deadlines, side effects and evidence. No generic automatic retry of uncertain non-idempotent external operations. Preserve explicit uncertain outcomes and safe recovery.
8. Use strongly typed, validated, application-owned configuration through native .NET options mechanisms where appropriate. Invalid/missing settings cannot enable privileged fallback. Prefer controlled configuration changes for V1 over universal hot reload; exact reload behavior and secret lifecycle remain open.
9. Distinguish startup, operational and security readiness. Required evidence must be durable according to its contract, independent of incidental exception logging or sampled telemetry. Block affected admission/dispatch when mandatory pre-effect evidence cannot be established; post-effect faults require accurate uncertainty/recovery, not fictional rollback.
10. Keep exact error schemas, protocol mapping, concurrency algorithms, transaction isolation, cancellation state machine, retry schedules, configuration sources and numerical processing budgets open to their owning ADRs and calibration. No universal application processing framework is required.

### Logical outcome taxonomy

| Category | Meaning |
|---|---|
| Validation failure | Request cannot proceed as submitted. |
| Unauthenticated | Required identity cannot be established. |
| Forbidden | Applicable authorization explicitly denies the operation. |
| Not found | Authorized lookup finds no applicable record, subject to disclosure policy. |
| Conflict | Current authoritative state prevents an incompatible transition. |
| Approval required | Expected governed review outcome, not a technical failure. |
| Accepted | Applicable durable processing responsibility established; not proof of completion. |
| Dependency unavailable | Required processing condition cannot be established. |
| Overloaded | Admission or execution capacity exceeded. |
| Confirmed failure | Reliable evidence establishes failure; external effects classified according to evidence. |
| Confirmed success | Reliable evidence establishes successful completion. |
| Unknown outcome | Available evidence cannot determine external effect. |
| Unexpected internal error | Unclassified technical fault requiring safe handling. |

Conceptual categories, not final enums, state machines, reason codes or wire schemas. Correct denials are not unexpected exceptions; dependency failures must not be counted as successful governance decisions merely because they fail safely.

Illustrative typed application outcome:

```csharp
public abstract record GovernanceOutcome;
public sealed record GovernanceDenied(string ReasonCode) : GovernanceOutcome;
public sealed record ReviewRequired(string OperationReference) : GovernanceOutcome;
public sealed record ExecutionEligible(string AuthorityReference) : GovernanceOutcome;
public sealed record GovernanceUnavailable(string ReasonCode) : GovernanceOutcome;
```

`ExecutionEligible` is not a trusted dispatch permit by itself. Unknown or incompatible security outcomes fail safely. No shared `Result<T>` package or exact public types are selected.

### Boundary-specific errors

```mermaid
flowchart TD
    O[Explicit application outcome] --> M{Receiving boundary}
    E[Unexpected exception] --> S[Safe exception handling and evidence classification]
    S --> M
    M --> H[Custom internal HTTP response]
    M --> P[MCP protocol response]
    M --> L[Durable lifecycle handling]
```

Candidate internal HTTP mappings (not normative or exhaustive): 400 invalid input; 401 unauthenticated; 403 forbidden; 404 applicable absence subject to disclosure rules; 409 incompatible state; 429 admission limit; 500 unexpected fault; 503 required dependency unavailable. Approval-required, accepted processing and uncertain execution may be business/lifecycle outcomes rather than HTTP errors. HTTP 202 is not mandated. Use safe reason information without raw exception payloads, credentials or sensitive inputs.

Native ASP.NET Core mechanisms such as `UseExceptionHandler`, `IExceptionHandler`, `AddProblemDetails` and `IProblemDetailsService` are candidates. .NET 10 can suppress diagnostic emission for handled exceptions; validate observability behavior during implementation. Mandatory security evidence does not rely on framework diagnostic defaults. Domain 04 owns concrete MCP error, challenge, cancellation and tool-result mappings; do not overwrite an already-started protocol response with an incompatible generic body.

### Layered validation

| Layer | Owner / obligation | Example |
|---|---|---|
| Transport | HTTP boundary; request limits and supported transport/content constraints | Reject oversized payload. |
| Protocol / contract | SDK or receiving HTTP endpoint; supported operations and compatible DTOs | Reject malformed or incompatible operation. |
| Application semantics | Use-case handler; meaningful input relationships and supported attributes | Validate permitted argument ranges. |
| Authoritative domain | Owning module; current state and invariant-preserving transitions | Expired review cannot be treated as pending. |
| Security / execution | Applicable identity, policy and independent Broker verification | Valid schema targeting forbidden resource is rejected. |

These layers express responsibility, not one universal middleware order. Validation and authorization checks occur at applicable boundaries; no mandatory check is delegated solely to a caller. Example: `workload.restart` targeting `production-service-a` can be syntactically valid but unauthorized for a principal restricted to `staging-service-a`. These are illustrative fixtures, not fixed tool contracts.

### Concurrency and backpressure

| Level | Purpose | Candidate mechanisms (not finalized) |
|---|---|---|
| HTTP admission | Bound incoming request pressure | ASP.NET Core rate/concurrency limiting; appropriate partitioning. |
| Application execution | Bound work, backlog and dependency pressure | Bounded workers, batches, queues, `SemaphoreSlim` or equivalent process-local controls. |
| Authoritative state | Prevent competing invalid security transitions | Conditional transactional updates, concurrency versions, uniqueness constraints or locking. |

```mermaid
flowchart TD
    A[Worker A] --> C[Authoritative atomic single-use consumption]
    B[Worker B] --> C
    C --> W[At most one successful consumption]
    C --> R[Competing attempt rejected]
    W --> V[Remaining applicable dispatch conditions]
    V --> D[Controlled dispatch if permitted]
```

A read-then-update race is insufficient. Atomic consumption alone does not guarantee exactly-once external effects or replace remaining verification/evidence requirements. Do not impose global serializability or a distributed ACID transaction spanning external MCP effects.

| Concurrent scenario | Required correctness |
|---|---|
| Approve versus reject | Only valid authoritative transitions succeed. |
| Review versus expiration | Applicable expiration semantics enforced. |
| Duplicate submission | No impermissible duplicate consumption or dispatch. |
| Tool disablement versus pending execution | Applicable freshness/disablement rules enforced. |
| Cancel versus dispatch | Outcome reflects effects that may have occurred. |
| Worker recovery versus active processing | No unsafe competing execution attempts. |
| Policy change versus consumption | Applicable validity and revision constraints hold. |

Bound admission, request size, worker concurrency, batches, dependency pressure and durable backlog as appropriate. Overload must produce controlled rejection or permitted bounded deferral; no silent dropping of accepted durable work. Numeric limits require local calibration including shared Docker/host resources and Ollama load. For illustration only, ideal throughput in operations/minute is concurrency × 60 / mean operation seconds; this ignores contention, variability and dependency constraints and is not a capacity claim.

### Cancellation, deadlines and recovery

| Cancellation source | Interpretation |
|---|---|
| HTTP request abort | Stop waiting or abort bounded work where safe; not automatic durable business cancellation. |
| Operation deadline | Processing budget exceeded; classify outcome according to evidence. |
| Business cancellation | Authorized request to stop an operation; authoritative transition required. |
| Host shutdown | Stop applicable admission, bound shutdown and preserve recovery obligations. |

```mermaid
sequenceDiagram
    participant B as Broker
    participant T as Protected MCP target
    B->>T: Authorized protected invocation
    Note over T: External effect may occur
    T--xB: Response lost
    Note over B: Deadline or cancellation is not proof of failure
    Note over B: Preserve uncertainty and permitted recovery
```

| Situation | Required behavior |
|---|---|
| Disconnect before durable acceptance | Abort where safe; do not infer unverified state transitions. |
| Disconnect after durable acceptance | Preserve independently owned lifecycle. |
| Authorized cancellation before dispatch | Apply applicable authoritative transition. |
| Cancellation races with dispatch | Resolve from authoritative state and evidence. |
| Upstream cancellation unsupported | Do not claim target processing stopped. |
| Timeout after possible dispatch | Preserve uncertainty if effect cannot be established. |
| Container shutdown | Stop applicable admission, propagate shutdown cancellation and preserve recovery obligations. |

Propagate applicable `CancellationToken` through bounded asynchronous work. Required state/evidence finalization and recoverable cleanup may need a separate bounded budget rather than the cancelled HTTP token. This does not authorize additional privileged effects or indefinite shutdown delay. Human approval validity, authority lifetime and HTTP/dependency deadlines are separate concepts.

### Retry and dependency conventions

| Operation | Candidate resilience behavior |
|---|---|
| Read-only metadata lookup | Bounded retry where safe. |
| OPA evaluation | Bounded retry within applicable decision deadline/freshness requirements. |
| Execution submission | Only under the selected submission identity/idempotency contract. |
| Vault credential acquisition | Under applicable credential and lease contract. |
| Protected read-only invocation | Tool-specific safety assessment; read-only label alone is insufficient. |
| Non-idempotent mutation | No blind retry after uncertain dispatch. |
| Mandatory audit persistence | Preserve evidence and admission requirements; recover post-effect faults accurately. |

Child dependency calls respect remaining applicable processing budgets. Retry never renews expired authority implicitly. Circuit breaking, resilience packages and exact algorithms are not selected. Path-specific dependency behavior follows ADR-02.05: do not globally gate unrelated safe paths, and never permit unauthorized fallback. Previously established authority is usable only under its later explicit validity/freshness contract.

### Secure configuration and readiness

| Category | Application-owned settings / examples |
|---|---|
| Endpoints | Listening interfaces and permitted service addresses. |
| Identity | Trusted authority/audience settings. |
| Policy | Applicable OPA integration configuration. |
| Processing | Deadlines, request limits and bounded concurrency. |
| Workers | Batch size, scheduling and admission settings. |
| MCP | Supported transport/protocol settings after Domain 04. |
| Vault | Broker-owned integration and permitted credential references. |
| Observability | Service identity, exporters and permitted logging detail. |

```csharp
public sealed class WorkerOptions
{
    public const string SectionName = "Worker";
    public int MaxConcurrency { get; init; }
    public int MaxBatchSize { get; init; }
}

// Illustrative registration in the owning composition root.
builder.Services.AddOptions<WorkerOptions>()
    .BindConfiguration(WorkerOptions.SectionName)
    .Validate(o => o.MaxConcurrency > 0, "Concurrency must be positive.")
    .Validate(o => o.MaxBatchSize > 0, "Batch size must be positive.")
    .ValidateOnStart();
```

Illustrative structural validation only; positive values alone do not establish safe upper bounds or dependency readiness. Non-secret desired configuration remains version-controlled where practical. Privileged downstream credentials remain Broker-controlled; do not distribute them in shared options/files. Exact Vault bootstrap, secret delivery and rotation remain Domain 09 decisions.

| Condition | Required behavior |
|---|---|
| Missing required configuration | No implicit permissive behavior. |
| Invalid structural options | Reject initialization or safely disable affected processing. |
| Security dependency unprovisioned | Appropriate diagnostics; no unauthorized execution. |
| Unknown mandatory security setting | Reject incompatible configuration. |
| Non-secret change | Validate through applicable controlled lifecycle. |
| Secret rotation | Follow selected credential lifecycle contract. |
| Invalid reload | Do not install unsafe or partially validated configuration. |

Prefer explicit controlled changes rather than universal hot reload. Authoritative policy/tool state is managed through its governed interfaces, not arbitrary file reload. Exact providers, precedence, dynamic reload and atomic update mechanisms remain open. A healthy diagnostic endpoint or started worker is not sufficient security readiness.

### Accepted backend conventions

| ID | Rule |
|---|---|
| BC-01 | Expected governance outcomes remain distinct from unexpected exceptions. |
| BC-02 | Errors are mapped according to the receiving interface's contract. |
| BC-03 | Uncertain execution cannot be misreported as confirmed failure or success. |
| BC-04 | Validation occurs at the layer owning the relevant rules and trust information. |
| BC-05 | Receiving components independently validate applicable context and authority. |
| BC-06 | Security-critical state transitions require authoritative atomicity. |
| BC-07 | Admission, background processing and dependency concurrency remain bounded. |
| BC-08 | Request cancellation does not automatically terminate an accepted durable lifecycle. |
| BC-09 | Cancellation after dispatch does not establish rollback or absence of side effects. |
| BC-10 | Retry behavior respects side effects, applicable authority, operation identity and deadlines. |
| BC-11 | Configuration is strongly typed, validated and scoped to application ownership. |
| BC-12 | Invalid configuration cannot enable privileged fallback. |
| BC-13 | Sensitive exception, input, token and credential data is not unnecessarily exposed. |
| BC-14 | Required durable audit evidence is not dependent on incidental exception logs or sampled traces. |
| BC-15 | Worker and application readiness is explicitly established. |
| BC-16 | Quantitative processing limits and deadlines require documented calibration. |

## Rationale and consequences

B combines framework-native boundary capabilities with explicit security-sensitive semantics. A is familiar but requires substantial discipline to avoid inconsistent errors and concurrency behavior. C hides too much critical behavior in universal pipelines and risks unsafe generic retry or transaction policies. D's specialization is useful selectively without multiple separate frameworks. B fits accepted modules, lifecycle contracts and local operations.

**Benefits:** clear expected outcomes; protocol-aware errors; testable validation and atomic transitions; bounded workload; accurate cancellation and uncertainty; safe configuration and readiness; no new mandatory runtime service.

**Costs/risks:** more explicit outcomes and mapping contracts; duplicate or inconsistent validation across boundaries; concurrency and cancellation races; insufficient resource headroom; diagnostic suppression or misconfigured reload; recovery after post-effect evidence failure.

**Mitigations:** owner-specific validation, shared narrow conventions rather than broad framework mandates, authoritative transitions, deterministic fault/race tests, calibrated limits, controlled configuration, mandatory evidence separate from optional telemetry.

| Follow-on ADR | Required consequence |
|---|---|
| 01.05 | Calibrate concurrency, capacity, latency and recovery budgets. |
| 02.03–02.05 | Preserve versioned outcomes, layered identity, path-specific gating and explicit uncertainty. |
| 03.02–03.04 | Apply boundary protections, module-owned validation and worker processing conventions. |
| 04.02–04.08 | Specify SDK/protocol validation, errors, sessions and cancellation mapping. |
| 06.04 | Specify authentication challenge, token/audience and session behavior. |
| 07.03–07.05 | Specify policy freshness, explicit denial and unavailable-decision semantics. |
| 08.01–08.05 | Specify authoritative transitions, cancellation, idempotency, recovery and observed outcome contracts. |
| 09.01–09.02 | Specify credential availability, rotation and safe failure. |
| 10.01–10.04 | Specify transaction/locking/isolation, persistence, evidence durability and recovery. |
| 11.01–11.04 | Specify deployment configuration, resource limits and controlled shutdown. |
| 12.01–12.05 | Instrument validation, errors, overload, worker health and mandatory audit evidence. |
| 13.01–13.05 | Implement concurrent, negative-path, cancellation, configuration and failure validation. |

## Validation requirements

| ID | Required evidence / pass condition |
|---|---|
| V-03.05-01 | Policy denial and policy dependency failure remain distinguishable. |
| V-03.05-02 | Invalid transport or protocol inputs cannot reach privileged execution. |
| V-03.05-03 | Valid schema inputs targeting unauthorized resources are rejected. |
| V-03.05-04 | Unsupported internal security contract outcomes fail safely. |
| V-03.05-05 | Errors do not expose prohibited tokens, credentials or sensitive payloads. |
| V-03.05-06 | Concurrent requests cannot violate authoritative approval transitions. |
| V-03.05-07 | Concurrent execution attempts cannot consume one single-use authority multiple times. |
| V-03.05-08 | Controlled overload produces bounded and observable behavior. |
| V-03.05-09 | Client disconnect does not destroy required accepted lifecycle state. |
| V-03.05-10 | Cancellation racing with dispatch produces a correct evidence-based outcome. |
| V-03.05-11 | Lost upstream response does not trigger false success or unsafe non-idempotent retry. |
| V-03.05-12 | Invalid or missing security configuration prevents affected protected execution. |
| V-03.05-13 | Worker initialization and failures do not create false security readiness. |
| V-03.05-14 | Exception handling preserves required evidence and appropriate operational diagnostics. |
| V-03.05-15 | Internal HTTP errors do not overwrite required MCP protocol semantics. |
| V-03.05-16 | Processing budgets, resource limits and worker concurrency can be measured and calibrated. |

Validation requirements are accepted; no tests are claimed executed.

---

# Cross-slice consistency and Domain 03 completion

## Combined responsibility architecture

```mermaid
flowchart TD
    A[Agent or deterministic MCP client] --> H
    subgraph GW[MCP Gateway]
        H[HTTP pipeline] --> S[MCP SDK adapter]
        S --> F[Operation handlers]
    end
    subgraph GOV[Governance modular monolith]
        API[Internal Minimal API] --> C[Command and query handlers]
        C --> O[Governed operation coordination]
        W[Hosted lifecycle worker] --> O
        O --> R[Registry]
        O --> P[Policy and risk]
        O --> APR[Approval management]
        O --> AUTH[Execution authority]
    end
    subgraph BR[Secure Execution Broker]
        BAPI[Internal Minimal API] --> BH[Execution handler]
        BH --> BO[Execution coordination]
        BW[Hosted execution worker] --> BO
        BO --> V[Independent verification]
        V --> G{Applicable admission conditions hold?}
        G -->|Yes| D[Controlled privileged dispatch]
        G -->|No| X[Safe rejection or hold]
        D --> E[Observed outcome and evidence]
    end
    F -->|Authenticated HTTP JSON| API
    AUTH -->|Constrained authority via authenticated contract| BAPI
    P --> OPA[OPA]
    D --> VAULT[Broker-owned Vault adapter]
    D --> MCP[Protected MCP servers]
    GOV -.-> PG[(PostgreSQL)]
    BR -.-> PG
    CFG[Validated application-owned configuration] -.-> GW
    CFG -.-> GOV
    CFG -.-> BR
```

Illustrative only. Exact authorized call directions, credential/evidence ordering, database permissions, work claims, transport behavior, authority issuance and dispatch state transitions remain open. Required pre-dispatch evidence and credential constraints apply regardless of simplified diagram ordering.

## Representative cross-slice scenarios

| Scenario | Required behavior |
|---|---|
| Authorized immediate read-only invocation | Bounded processing; fresh governance and independent Broker verification; confirmed result only when established. |
| Human approval outlives HTTP connection | Durable pending review; eligible bound decision; applicable authority; independently verified execution. |
| Authority expires while awaiting worker | No dispatch based on invalid authority; reject or safely hold under applicable lifecycle contract. |
| Upstream response lost after possible effect | Explicit unknown outcome, permitted reconciliation, no blind non-idempotent retry. |
| Competing workers consume same single-use authority | At most one successful authoritative consumption; remaining security conditions still apply. |

## Traceability to product and system requirements

| Accepted requirement | Processing/reliability realization |
|---|---|
| UC-01, FR-02, SEC-05 | Bounded governed discovery; separate fresh invocation authorization. |
| UC-02/03, FR-01/04/07/08, SEC-01–04/07 | Explicit handlers, independent receiving validation, Broker verification across both scheduling paths. |
| UC-04/05, FR-05/06, SEC-06 | Durable bound review, applicable authority, atomic transitions and replay prevention. |
| UC-06, FR-10/11, SEC-10 | Bounded processing, explicit uncertainty, cancellation and safe recovery. |
| UC-07, FR-09/15, SEC-08/09/13/14 | Broker-only privileged path, no worker bypass, deterministic tests and actual runtime containment obligations. |
| UC-08, FR-12/14, SEC-11 | Correlated durable lifecycle evidence independent of sampled diagnostics. |
| FR-03, SEC-12 | Protocol-aware outcome and cancellation mapping; Domain 04 validation. |
| FR-13 | Authorized administration, controlled configuration and module-owned mutations. |
| ADR-01.05 SG-01–SG-07 | Hard security gates remain binding; no percentile tolerance for security violations. |
| ADR-02.03–02.05 | Durable lifecycle communication, immutable intent, authoritative transitions, bounded dependencies and evidence-based outcomes. |
| ADR-03.03 DR-01–DR-12 | Processing and backend conventions supplement, not replace, dependency and module ownership rules. |

## Explicit non-decisions register

| Open implementation topic | Owning ADR |
|---|---|
| Gateway proxy/virtual/hybrid model, SDK hooks, protocol negotiation, schemas, transports, sessions, Tasks, sampling/elicitation and multi-round-trip behavior | 04.01–04.08 |
| Agent workflow, memory, model settings and evaluation | 05.01–05.06 |
| Identity schemes, token validation, audiences, delegation and workload credentials | 06.01–06.04 |
| OPA topology, policy format, risk taxonomy, cache, freshness/revision/revocation | 07.01–07.05 |
| Review state machine, expiration, authority encoding, canonicalization, integrity and exact verification | 08.01–08.02 |
| Concrete job/dispatch model, worker work selection, idempotency, retry, cancellation and recovery algorithms, terminal states | 08.03–08.05 |
| Vault auth, leases, scoped credentials, rotation/revocation | 09.01–09.02 |
| ORM, schema, ownership enforcement, work claims, locking, isolation, durable handoff (including any Outbox), migration and recovery | 10.01–10.04, 08.03–08.04 |
| Exact worker count, batch sizes, polling intervals, queues, resource budgets, deployment settings, network paths, shutdown deadlines | 08, 10, 11, 01.05 calibration |
| Exact error codes/DTOs, configuration providers/precedence/reload, concrete implementation wiring | Relevant interface/identity/execution/deployment ADRs and implementation within accepted 03.05 conventions |
| Telemetry instrumentation, evidence schema, integrity, retention, admission/dispatch persistence ordering | 12.01–12.05, 08, 10 |
| Test fixtures, performance methodology and final SLO/resource thresholds | 13.01–13.05, 01.05 calibration |

No mediator, validator, resilience package, Saga framework, workflow engine or message broker is required by these decisions. Any later proposed dependency must receive the required architectural justification. Candidate C# types and project layouts are illustrative; concrete names and assembly count remain implementation details subject to accepted boundaries.

## Domain completion and limitations

| Slice | Status |
|---|---|
| 03.01 | Accepted — B |
| 03.02 | Accepted — B |
| 03.03 | Accepted — B |
| 03.04 | Accepted — B |
| 03.05 | Accepted — B |

**Domain 03: 5/5 accepted. Overall: 15/63 accepted (23.8%).** Domain 01 and Domain 02 remain accepted (5/5 each). ADR-000 remains Proposed. Earlier records are historical snapshots and are not silently edited. This record resolves their open 03.04–03.05 decision entries, not unrelated implementation questions.

The ADR-000 suggested order places Domain 04 before Domain 03. The accepted Domain 03 architecture intentionally remains protocol-mechanism-neutral; Domain 04 must verify concrete MCP SDK feasibility and negotiated behavior before integration hooks and external response semantics are fixed. Material incompatibility requires explicit revision of the owning slice. No implementation, benchmark, SDK compatibility test, security test or availability claim has been established by this record. The C# examples are conceptual, not compiled or validated. Numeric examples are illustrative and not binding limits. All 29 validation requirements in this batch remain unexecuted. Domain 13 will record passed, failed, skipped and inconclusive evidence; mandatory security gates cannot be waived by this batch.

**Next decision domain:** Domain 04 — MCP Protocol & Integration (ADR-04.01–04.08).