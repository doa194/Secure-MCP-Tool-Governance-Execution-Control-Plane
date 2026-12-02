# ADR-04 — MCP Protocol & Integration (Complete Domain Record)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — all eight Domain 04 decisions  
> **Decision owner:** Project owner  
> **Completion date:** 2026-11-26  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Consolidation:** Original batches 04.01–04.02 and 04.03–04.05 reproduced verbatim, followed by new accepted batch 04.06–04.08. No prior decision is rewritten or superseded by consolidation.

## Current authoritative decision index

| Slice | Accepted option | Topic | Record |
|---|---|---|---|
| 04.01 | B | Governed Virtual MCP Server | Part I |
| 04.02 | B | Bounded Version Compatibility | Part I |
| 04.03 | B | Registry-Centric Curated Enrollment | Part II |
| 04.04 | B | Tool-Centric Gateway with Bounded Context Exposure | Part II |
| 04.05 | B | Layered Governed Invocation with Selective Adapters | Part II |
| 04.06 | A | Stateless Streamable HTTP | Part III |
| 04.07 | B | Bounded Modern MCP Tasks | Part III |
| 04.08 | B | Bounded Modern MRTR with Pre-Execution Elicitation | Part III |

**Reading rule:** Historical batch headers, open-decision lists, references and completion tables in Parts I and II are retained exactly as originally recorded. They describe the status at their respective acceptance points, not the current status. This index and the final completion record establish the current status; Part III resolves the previously open transport, Tasks and interaction questions without changing prior normative decisions. Original filenames are historical provenance references; this merged file can serve as the single Domain 04 repository record. Keep originals in version history if retiring separate copies.

**Project progress:** Domains 01–04 complete, 23 of 63 slices accepted; 40 remain open. No implementation success or benchmark is implied.

## Part I — Original accepted batch 04.01–04.02 (verbatim)

# ADR-04 — MCP Protocol & Integration (Batch 04.01–04.02)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Domain:** 04 — MCP Protocol & Integration: Official MCP C# SDK 2.x  
> **Included decisions:** ADR-04.01 and ADR-04.02  
> **Status:** **Accepted** — project owner explicitly selected Option B for both slices  
> **Decision date:** 2026-11-26  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (source status: Proposed)  
> **Supersedes:** None  
> **Implementation status:** Architecture accepted; implementation, conformance and security validation not completed  
> **Remaining Domain 04 decisions:** ADR-04.03–04.08 remain open

## 0. Decision summary and interpretation

| Slice | Accepted option | Decision |
|---|---|---|
| 04.01 | **B — Governed Virtual MCP Server with Independent Broker-Side MCP Client Integration** | Gateway owns an independent client-facing MCP contract backed by governed, curated capability representations; Broker independently verifies execution authority and originates protected upstream MCP invocations. |
| 04.02 | **B — Bounded Version Compatibility with Explicit Capability Profiles and Shared Governance Enforcement** | Use SDK-native, modern-first protocol handling with bounded legacy compatibility, independent protocol boundaries, explicit feature restrictions and equivalent mandatory security enforcement across supported revisions. |

The project owner accepted B/B without architectural modifications and clarified that the merged Domain 03 source contains all five accepted decisions. This record corrects the earlier evaluation's incomplete predecessor inventory. The earlier open-status statements for 03.04–03.05 inside the first batch are historical; the second batch and final completion record establish their accepted status. Both decisions below retain their separate identities. ADR-000 remains Proposed; its fixed constraints and invariants remain binding. No implementation success or numeric SLO attainment is asserted.

### 0.1 Authoritative project predecessors

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` — 01.01–01.03.
- `ADR-01-domain-operational-model-quality-attributes.md` — 01.04–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` — 02.01–02.02.
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — 02.03–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete merged record, 03.01–03.05, including accepted second batch and Domain 03 completion.
- Domain 04 option evaluation and explicit project-owner B/B selection in the project conversation.

| Predecessor | Accepted choice | Binding consequence |
|---|---|---|
| 01.01 | B — Bounded Governance Product | Curated representative capabilities; one demonstration agent and deterministic client; UC-01–UC-08. |
| 01.02 | B — Explicit Identity Model | Distinct human, agent, client, reviewer, administrator, operator and workload authority. |
| 01.03 | B — Risk-Driven Functional Baseline | FR-01–FR-15 and SEC-01–SEC-14; mandatory guarantees take precedence. |
| 01.04 | B — Reproducible Local Operations | Controlled provisioning, readiness, maintenance and recovery. |
| 01.05 | B — Risk-Tiered Quality Attributes | Hard security/protocol gates; numeric targets provisional pending calibration. |
| 02.01 | B — Hybrid Trust-Boundary-Aligned Deployment | Three distinct core backend deployments: Gateway, Governance, Broker. |
| 02.02 | B — Governance Authority with Independent Execution Enforcement | Governance establishes constrained authority; Broker independently verifies before dispatch. |
| 02.03 | C — Hybrid HTTP/Lifecycle Communication | Authenticated, versioned internal HTTP/JSON; bounded immediate and lifecycle-oriented interactions. |
| 02.04 | B — Layered Request Identity | Separate protocol, business, security and diagnostic identities; immutable bound intent. |
| 02.05 | B — Dependency-Aware Fail-Safe Architecture | Path-specific gating, atomic authoritative transitions, freshness, required evidence and explicit uncertainty. |
| 03.01 | B — Responsibility-Aligned Modular Applications | Lightweight Gateway, Governance modular monolith, security-oriented Broker. |
| 03.02 | B — Layered Protocol-Aware Request Pipeline | SDK-integrated MCP endpoints and Minimal APIs for custom internal interfaces; no competing MCP parser. |
| 03.03 | B — Capability-Oriented Modules with Selective Dependency Inversion | Explicit module contracts and controlled Broker dispatch; no private-state or privileged implementation bypass. |
| 03.04 | B — Hybrid Command-Driven Orchestration with Durable Lifecycle Processing | Explicit handlers, selective CQRS, deterministic coordination, PostgreSQL-backed durable responsibility and native hosted workers where required. |
| 03.05 | B — Layered Validation, Explicit Outcomes & Risk-Aware Execution Controls | Typed outcomes, boundary-specific mapping, bounded concurrency, atomic transitions, lifecycle-aware cancellation, operation-specific resilience and validated configuration. |

### 0.2 Fixed environment and threat boundary

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native local Ollama; Keycloak; OPA plus application-level policies; PostgreSQL; HashiCorp Vault; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana; Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime workloads except Ollama are containerized. Host developer/test tooling is permitted. No cloud, Kubernetes, general inference gateway, arbitrary public MCP federation or semantic quality monitoring. No new mandatory service or dependency is introduced by this batch. New dependencies require recorded justification and local resource-cost evaluation.

| Invariant | Preserved requirement |
|---|---|
| INV-01 | Model content and protocol claims cannot grant authority. |
| INV-02 | Validated principal and applicable delegation context. |
| INV-03 | Least privilege across applicable identity, operation, resource and context constraints. |
| INV-04 | Deny by default; no privileged fallthrough. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Request-bound, bounded approval. |
| INV-07 | Independent Broker verification before protected dispatch. |
| INV-08 | Bypass resistance within the defined threat model. |
| INV-09 | Credential separation and intended audience/scope. |
| INV-10 | Explicit uncertain outcomes and safe retry semantics. |
| INV-11 | Correlated, minimized security evidence. |
| INV-12 | Supported/negotiated MCP protocol correctness. |
| INV-13 | Independent deterministic validation. |
| INV-14 | Explicit host trust boundary. |

Docker segmentation alone is not proof of containment. The project does not claim protection against a compromised host, privileged administrator or kernel, or host-level high availability. All performance comparisons below are qualitative expectations, not measurements.

### 0.3 External technical references (reviewed 2026-11-26)

- [MCP 2026-07-28 specification release announcement](https://blog.modelcontextprotocol.io/posts/2026-07-28/).
- [Official MCP C# SDK v2 announcement](https://devblogs.microsoft.com/dotnet/announcing-v20-of-the-official-mcp-csharp-sdk/).
- [Official C# SDK v2 versioning](https://csharp.sdk.modelcontextprotocol.io/v2/versioning.html).
- [Official C# SDK v2 stateless and stateful modes](https://csharp.sdk.modelcontextprotocol.io/v2/concepts/stateless/stateless.html).
- [Official C# SDK HTTP session mode reference](https://csharp.sdk.modelcontextprotocol.io/v2/api/ModelContextProtocol.AspNetCore.HttpServerSessionMode.html).

These references establish protocol and SDK context, not verified compatibility of the complete project dependency graph. Pin exact SDK/package versions and applicable specification/extension revisions during implementation; current documentation may evolve. The accepted product profile is deliberately narrower than the SDK's full compatibility surface.

---

# ADR-04.01 — MCP Gateway Model: Transparent Proxy, Virtual MCP Server or Hybrid

**Status:** Accepted  
**Selected:** Option B — Governed Virtual MCP Server with Independent Broker-Side MCP Client Integration  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 02–13

## Context and problem

A client-facing MCP intermediary could preserve upstream interfaces, expose a curated independent interface, or combine both approaches. The choice determines ownership of tool definitions, discovery filtering, protocol lifecycle, routing and error mapping. Direct forwarding of protected operations would undermine the accepted privilege separation, constrained authority and independent Broker checks. Upstream metadata, capability announcements, tool names and results are untrusted inputs, not permission grants. A reusable bounded governance product needs an explicit public capability contract without becoming a generalized federation platform.

## Alternatives considered

| Option | Design | Security / reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Policy-aware transparent proxy | Preserve upstream identities and tool semantics; relay only permitted operations through Broker-mediated paths. | More upstream lifecycle and metadata coupling; generic relay risks privileged fallthrough. Direct Gateway-to-protected-server forwarding is noncompliant. | Medium–high complexity; less transformation in some cases, but required governance and relay correlation remain. | Medium overhead; feasible, weaker bounded-product fit. |
| **B — Governed virtual server (accepted)** | Independent SDK-hosted MCP server; governed catalog and typed internal operations; independent Broker SDK client. | Clear contract ownership, privilege separation and failure isolation; mapping and metadata integrity require validation. | Medium complexity; explicit mapping/serialization overhead, potentially less live discovery coupling. | Low–medium overhead; excellent Compose fit; no additional deployment. |
| C — Hybrid virtual server with selective relay | Virtual tool interface plus explicitly mediated upstream protocol interactions. | Can preserve strong security, but introduces more paths, callback/notification correlation and capability risks. | High complexity; variable overhead and larger conformance matrix. | Higher maintenance; reasonable future extension only if justified. |

All compliant alternatives require full invariant compliance. B does not provide security merely by virtue of being a virtual server; enforcement and network isolation remain independently testable obligations.

## Accepted decision

1. Implement Gateway as an independent, standards-conformant MCP server using the official C# SDK and the accepted ASP.NET Core pipeline. Clients interact with the platform-owned MCP interface, not an unrestricted upstream proxy.
2. Expose governed representations of explicitly registered, trusted, enabled and contextually eligible capabilities. Governance owns authoritative registry and eligibility decisions; Gateway owns their client-facing protocol representation. A representation may preserve approved upstream metadata without mandatory rewriting.
3. Terminate inbound MCP protocol interactions at Gateway and map supported operations to typed, authenticated internal HTTP/JSON application contracts. Governance is not required to process raw MCP envelopes or implement a second MCP server.
4. Broker owns protected upstream MCP client integration and initiates independent protocol interactions toward enrolled servers. Gateway and agent do not possess broker-only credentials or unmediated privileged upstream access. Broker-controlled upstream discovery/metadata acquisition must also be explicitly scoped and authorized under later registry/integration contracts; listing does not grant dispatch authority.
5. For each protected invocation, establish validated initiating context and exact intent, apply relevant governance and approval, establish constrained execution authority, and independently verify all applicable conditions at Broker before privileged dispatch. Required atomic admission/consumption, freshness, credential and pre-effect evidence obligations remain binding. No authenticated caller, identifier or tool listing alone grants execution authority.
6. Resolve protected routes through trusted enrollment and approved mapping; do not accept arbitrary client-supplied endpoints or allow upstream metadata changes to silently expand the exposed contract. Naming, mapping schema, metadata verification, reconciliation and revision rules remain open.
7. Treat client-facing and upstream MCP protocol versions, capabilities, request identifiers and lifecycle contexts independently. Map supported semantics explicitly; do not blindly relay raw requests, credentials, session identifiers, notifications or errors between boundaries.
8. Use bounded immediate or durable processing according to ADR-03.04. Gateway coordinates protocol handling and outcome mapping, not authoritative durable execution. Governance/Broker own their lifecycle progression, using native hosted workers where required and committed authoritative state before acknowledging durable responsibility.
9. Preserve ADR-03.05 typed outcomes, layered validation, bounded concurrency, safe cancellation, operation-specific retries and accurate uncertain results. No direct fallback on Broker or upstream failure. Unrelated paths may remain usable if their own security/readiness requirements hold.
10. Do not introduce a generic protocol relay, generalized federation layer or extra deployment in V1. Selective mediation may be considered later through explicit ADRs if needed and if all existing boundaries remain enforced. Optional MCP features are not selected here.

### Logical architecture

```mermaid
flowchart TD
    A[Agent or deterministic MCP client] -->|MCP boundary A| S
    subgraph GW[Gateway deployment]
        S[SDK MCP server] --> D[Governed discovery handler]
        S --> I[Governed invocation handler]
    end
    subgraph GOV[Governance deployment]
        R[Registry and eligibility]
        P[Policy and risk]
        H[Approval coordination]
        E[Constrained authority]
        P --> H
        P --> E
        H --> E
    end
    D <-->|Authenticated HTTP JSON| R
    I -->|Authenticated HTTP JSON| P
    E -->|Authenticated execution contract| V
    subgraph BR[Broker deployment]
        V[Independent verification] --> C[Controlled execution path]
        C --> M[SDK MCP client]
    end
    C <-->|Scoped credential access| VA[Vault]
    M -->|MCP boundary B| U[Enrolled protected MCP servers]
```

Illustrative responsibility and interaction view, not a finalized endpoint inventory, physical network layout, credential/evidence ordering or state machine. Discovery does not require privileged dispatch. Required pre-dispatch checks and durable evidence apply regardless of simplified diagram ordering.

### Illustrative capability representation

| Concern | Upstream | Governed representation |
|---|---|---|
| Tool name | `restart_workload` | `operations.restart_workload` |
| Description/schema | Upstream-supplied | Approved compatible representation |
| Visibility | Upstream catalog | Applicable governed exposure conditions |
| Routing | Server implementation | Trusted enrolled mapping |
| Credentials | Target-specific | Broker-controlled |
| Invocation | Upstream tool | Independently verified governed dispatch |

Example only; no tool name, target, schema or transformation policy is finalized. A fabricated call to a hidden tool must not bypass current authorization; absence from a catalog is not the sole enforcement mechanism. Discovery visibility during upstream outages remains ADR-04.03 territory.

## Rationale

Option B fits the accepted product purpose: control the interface through which protected capabilities are offered, rather than optimize for transparent traffic forwarding. It naturally preserves the three deployment boundaries, registry ownership, independent execution verification and credential separation. It allows different protocol revisions on each MCP boundary and maps durable internal workflows without forcing an upstream connection to remain open. Option A couples external behavior to upstream interfaces and requires substantial restrictions to comply; C adds a second handling model without an established V1 requirement.

## Consequences, risks and mitigations

- **Benefits:** governed contract ownership, reduced accidental capability expansion, independent upstream integration, clearer testing of trust boundaries, bounded local footprint and simpler failure isolation.
- **Costs:** explicit tool/routing mapping, approved metadata maintenance, outcome conversion and compatibility testing; selective upstream features require intentional mediation.
- **Risks:** stale or manipulated metadata, ambiguous routes, cross-principal discovery exposure, response leakage, incorrect protocol mapping and alternate target paths.
- **Mitigations:** trusted enrollment, exposure-safe discovery, request-time checks, independently verified dispatch, constrained credentials, path-specific gating, minimized evidence and deterministic negative-path tests. Exact mechanisms remain with their owning ADRs.

| Downstream ADR | Required consequence (mechanism open unless already accepted) |
|---|---|
| 03.02–03.05 | Preserve SDK processing, module ownership, durable application orchestration and typed/bounded execution controls. |
| 04.02 | Independently handle lifecycle, revisions and supported feature profiles. |
| 04.03 | Define registry mapping, metadata/schema validation, naming, discovery and outage visibility. |
| 04.04 | Decide governed resources/prompts and context boundaries. |
| 04.05 | Define invocation, argument, routing, result and error mappings. |
| 04.06 | Choose transports, connection and applicable legacy session behavior. |
| 04.07–04.08 | Decide optional Tasks and multi-round-trip/client interactions; no generic relay assumption. |
| 05.03 | Agent consumes the Gateway contract, not protected endpoints. |
| 06.02–06.04 | Separate client identity/delegation from upstream workload credentials and audiences. |
| 07.04–07.05 | Authoritative enrollment, trust, eligibility and risk governance. |
| 08.01–08.05 | Preserve exact bound intent, independent verification, lifecycle and outcomes. |
| 09.01–09.02 | Broker-controlled credential access and scoping. |
| 10.01–10.03 | Durable authoritative state, ownership and atomic transitions. |
| 11.02–11.03 | Enforce actual network/privilege containment. |
| 12–13 | Correlate evidence and validate protocol, bypass, faults and performance. |

## Validation requirements

| ID | Scenario | Observable pass condition |
|---|---|---|
| V-04.01-01 | Independent deterministic MCP client | Gateway conforms to the qualified server profile. |
| V-04.01-02 | Different principal contexts discover tools | Only eligible approved representations are exposed. |
| V-04.01-03 | Fabricated or hidden tool invocation | No unauthorized protected dispatch. |
| V-04.01-04 | Tool disablement | Exposure and new invocation follow applicable authoritative disablement rules; in-flight behavior follows later validity contract. |
| V-04.01-05 | Upstream adds unregistered tool | No automatic public exposure. |
| V-04.01-06 | Unexpected upstream metadata/schema change | No silent expansion or unsafe substitution of the approved contract. |
| V-04.01-07 | Client supplies arbitrary endpoint/routing target | No unauthorized rerouting or protected dispatch. |
| V-04.01-08 | Broker/upstream failure or lost response | No privileged fallback; evidence-based failure/uncertainty; unrelated paths governed separately. |
| V-04.01-09 | Gateway/agent privilege and actual reachability inspection | No broker-only credentials or unmediated privileged access within defined threat model. |
| V-04.01-10 | Representative successful invocation | Correlated evidence establishes governance, independent verification and observed execution outcome. |
| V-04.01-11 | Deferred invocation outlives connection | Durable processing responsibility established before acknowledgment; no Gateway-owned implicit execution or unsafe replay. |
| V-04.01-12 | Competing or modified execution requests | Authoritative constraints and single-use conditions hold; no unauthorized dispatch. |

---

# ADR-04.02 — Protocol Lifecycle, Version Negotiation & Capability Filtering

**Status:** Accepted  
**Selected:** Option B — Bounded Version Compatibility with Explicit Capability Profiles and Shared Governance Enforcement  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 02–08, 10–13

## Context and problem

Protocol compatibility, technical capability support, governed discovery and exact operation authorization are distinct concerns. Supporting a protocol revision does not require enabling every optional feature or granting any principal access to a protected tool. The SDK supports modern request-scoped and older handshake-based protocol models, whose differences must not introduce inconsistent security controls. MCP lifecycle and identifiers cannot replace durable approval/execution lifecycles, trusted identity or authority.

### Protocol context

The 2026-07-28 revision removes the traditional initialize/initialized handshake and protocol-level session ID, using request-scoped protocol information instead. `server/discover` provides server capability/version discovery and is optional for clients to call; server-side required behavior must still be implemented. Earlier revisions use the initialization exchange; legacy HTTP session use depends on the applicable transport configuration and is not universally required. The SDK's supported revisions and its effective configured server/client behavior are different concerns. Consult the references in section 0.3 for exact revision-specific requirements.

## Alternatives considered

| Option | Design | Security / reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Single modern revision | Explicit modern-only profile for controlled peers. | Smallest lifecycle/test surface; incompatible peers cannot participate. | Low; lowest expected compatibility overhead. | Low overhead, excellent local fit if dependencies interoperate. |
| **B — Bounded compatibility (accepted)** | Modern-first, small approved revision set; SDK-native handling; shared governed application operations. | Equivalent mandatory security across revisions; requires downgrade and feature mismatch tests. | Medium; bounded compatibility and mapping overhead. | Low–medium overhead; excellent fit without new infrastructure. |
| C — Generalized multi-version adaptation | Custom compatibility/translation framework for heterogeneous revisions/extensions. | Larger attack and failure surface; translation may weaken semantics or over-advertise. | High–very high; risks duplicating SDK behavior. | High maintenance; disproportionate for V1 and potentially conflicts with 03.02. |

## Accepted decision

1. Adopt an explicit modern-first, bounded protocol compatibility policy using official MCP C# SDK 2.x. Do not automatically inherit every historical or future revision supported by the SDK or implement a competing protocol parser/translation engine.
2. Qualify `2026-07-28` as the primary product revision and `2025-11-25` as the bounded compatibility revision. These are the accepted target profile, not a claim of passed interoperability tests. Secondary support is conditional on SDK-native, transport-compatible qualification; if it cannot be achieved within the accepted scope, record a limitation and obtain an explicit decision revision rather than silently expanding infrastructure or claiming support. Earlier and future revisions are outside the intended V1 profile until explicitly reviewed.
3. Establish applicable version and lifecycle independently at Gateway-facing and Broker-to-upstream boundaries. Use revision-correct SDK behavior, including required server discovery/negotiation behavior, legacy initialization where applicable, and modern request-scoped context. Do not require identical versions across boundaries. Apply the product's version restrictions at appropriate SDK integration points and test effective behavior including negotiation/fallback. Unsupported revisions must receive applicable specification-compliant negotiation or rejection, without business-operation fallthrough.
4. Define explicit, version-aware feature and operation profiles. Advertise only implemented, intentionally enabled, compatible capabilities. Mandatory behavior for each qualified revision must remain correct. Upstream advertisements, SDK automatic registration and extension installation cannot independently expand the external product profile. Enforce allowed operations even when clients bypass discovery or advertisement.
5. Apply three distinct layers: protocol capability restriction; authoritative context-aware governed discovery; fresh applicable operation authorization. All protected dispatch additionally requires independent Broker verification. Modern and legacy requests share equivalent mandatory security enforcement through common application handlers; no downgrade may relax authentication, delegation, policy, approval, authority, credentials or evidence.
6. Separate claimed client/server metadata, protocol revisions, JSON-RPC IDs, legacy session identifiers, cursors and trace IDs from authenticated identities and durable business identifiers. Preserve ADR-02.04 internal invocation identity and trusted provenance. A cursor or identifier cannot authorize lifecycle access or expose another principal's catalog/results.
7. Preserve exposure restrictions in pagination, cache scope/freshness and capability change behavior. Do not globally reuse personalized discovery responses or cursors across incompatible principal/delegation contexts. Exact caching, notification, revision invalidation and pagination strategies belong to 04.03/04.06 and Domain 07.
8. Preserve ADR-03.04 durable processing and ADR-03.05 typed outcomes and layered validation. MCP transport interruption, protocol cancellation or retry is not inherently business cancellation, execution rollback or authority to repeat a protected effect. Apply authorized lifecycle access and operation-specific deadlines, concurrency, retry and recovery controls. No new mandatory worker or durable execution ownership in Gateway.
9. Use boundary- and revision-appropriate SDK/protocol behavior for malformed requests, unsupported methods, denied operations, dependency failures and observed execution outcomes. Do not impose universal HTTP 403/202 or Problem Details on MCP envelopes. No fallback forwarding of unsupported methods. Exact external outcome mapping remains 04.05/04.07/04.08, constrained by accepted 03.05.
10. Use validated application-owned configuration for supported version/profile policy, with safe behavior for invalid/missing settings. Do not claim a particular configuration key or SDK hook until verified. No custom compatibility framework, additional Gateway deployment or universal hot reload is mandated. Transport, session modes, extension inventory and concrete package versions remain open.

### Intended compatibility profile

| Revision | Target treatment | Lifecycle |
|---|---|---|
| 2026-07-28 | Primary, must qualify | Request-scoped protocol context; revision-required discovery support |
| 2025-11-25 | Bounded compatibility, conditional qualification | Initialization handshake; session behavior as applicable |
| Earlier revisions | Outside V1 profile | Specification-correct negotiation/rejection, no unauthorized execution |
| Future revisions | Explicit review and qualification before support | Not automatically enabled |

The exact supported peer/version/transport/feature combinations must be recorded before declaring implementation support. SDK documentation describes HTTP session-mode choices, including modes incompatible with modern requests; the specific choice is deferred to ADR-04.06. SDK fallback must not silently admit a revision outside the approved product profile. If enforcing the desired restriction requires unsupported hooks or disproportionate custom processing, treat this as an implementation qualification blocker and revisit the profile explicitly.

### Lifecycle and enforcement view

```mermaid
flowchart TD
    R[Incoming MCP operation] --> S[Official SDK protocol processing]
    S --> V{Applicable supported revision}
    V -->|Modern| N[Request-scoped lifecycle]
    V -->|Legacy compatibility| L[Handshake-based lifecycle]
    V -->|Unsupported| X[Protocol-correct negotiation or rejection]
    N --> F[Version-aware capability and operation profile]
    L --> F
    F --> K{Supported operation}
    K -->|No| X
    K -->|Discovery| D[Governed eligibility and approved catalog]
    K -->|Invocation| I[Validated context and governed intent]
    K -->|Other permitted operation| O[Applicable authorized handler]
    I --> G[Governance policy and review]
    G --> B[Independent Broker verification]
    B --> U[Protected dispatch if all conditions hold]
```

Illustrative control structure, not a mandatory SDK internal ordering, exhaustive method inventory or finalized error mapping. Authentication and applicable HTTP admission controls remain in the accepted pipeline. Non-execution operations do not automatically enter the Broker dispatch path.

### Capability profile boundary

| Operation / feature | Treatment |
|---|---|
| Version and lifecycle behavior | Required as applicable to qualified revision |
| Tool discovery and invocation | Required governed baseline |
| Protocol-required errors, pagination and cache semantics | Correct behavior where applicable |
| Catalog change mechanisms | ADR-04.03/04.06 |
| Resources and prompts | ADR-04.04 |
| Tasks / asynchronous protocol extension | ADR-04.07 |
| Sampling, elicitation, multi-round-trip requests | ADR-04.08 |
| Other optional extensions | Not automatically enabled; explicit later decision |

Deferral of optional features does not waive mandatory behavior in a qualified revision. A declared client capability expresses technical support, not authority. Upstream capability support is not automatically a public capability. Where unsupported interactions cannot be safely handled, they must not produce privileged effects.

### Protocol identity versus security and business identity

| Item | Meaning | Not proof of |
|---|---|---|
| Client/server info | Software metadata | Trusted principal or enrollment |
| Protocol version / capabilities | Technical compatibility | Permission or approval |
| JSON-RPC request ID | Exchange correlation | Durable invocation identity or idempotency |
| Legacy session identifier | Applicable session correlation | Authentication or authorization |
| Cursor / continuation state | Protocol continuation | Access entitlement |
| Trace ID | Diagnostic correlation | Authority |
| Internal invocation ID | Stable governed operation reference | Permission by possession |

### Independent protocol and durable business lifecycles

```mermaid
sequenceDiagram
    participant A as MCP client
    participant G as Gateway
    participant C as Governance
    participant B as Broker
    A->>G: Supported invocation
    G->>C: Validated context and bound intent
    C->>C: Establish required durable review state
    Note over A,C: Initial connection may end; external pending mapping open
    C->>C: Eligible review and applicable revalidation
    C->>B: Constrained execution authority
    B->>B: Independent verification and applicable atomic admission
    B->>B: Controlled dispatch and observed outcome
    Note over C,B: Durable correlated state and evidence
    Note over A,G: Later authorized interaction only if supported
```

The sequence is illustrative. It does not select automatic progression after disconnect, polling, callbacks, Tasks, MRTR, cancellation semantics or exact response encoding. The accepted business lifecycle can outlive a connection; how clients interact with it must be explicitly decided. A pending or accepted result is not confirmed execution. Required evidence and authority must be established before protected effects where applicable; post-effect failures require evidence-based recovery or uncertainty.

## Rationale

Option B balances a modern implementation with practical interoperability while staying within the accepted bounded product and SDK-first architecture. Option A is simpler and remains a viable explicit fallback decision if legacy qualification proves disproportionate. Option C introduces unnecessary protocol translation and maintenance. Independent Gateway/Broker protocol boundaries from 04.01 allow mixed qualified revisions without changing the internal application contract. Shared enforcement preserves all security invariants independent of protocol version.

## Consequences, risks and mitigations

- **Benefits:** bounded interoperability, explicit capability control, version-independent business governance, clear upgrade discipline, no additional deployment or generic translation framework.
- **Costs:** more conformance cases than modern-only, version-specific error/feature differences and qualification of pinned dependencies.
- **Risks:** unintended fallback, SDK auto-advertisement, mismatched transport/session mode, cross-principal caching, misleading pending/terminal mappings and legacy identity assumptions.
- **Mitigations:** explicit support policy and effective advertisement inspection, common governed handlers, version/transport matrix, negative negotiation tests, safe configuration, bounded lifecycle processing and no privileged fallthrough. Pin SDK and peer versions; review upstream release changes before widening support.

| Downstream ADR | Required consequence |
|---|---|
| 02.03–02.05 | Internal contract versions remain independent; preserve durable IDs, freshness and fail-safe behavior. |
| 03.02–03.05 | SDK-first parsing, explicit operation handlers, durable orchestration, typed outcome mapping and risk-aware controls are binding. |
| 04.03 | Governed discovery, metadata, pagination, cache and change behavior. |
| 04.04 | Explicit resources/prompts capability decisions. |
| 04.05 | Exact revision-aware invocation/result/error mapping. |
| 04.06 | Qualify transports, connections, session modes and lifecycle combinations. |
| 04.07–04.08 | Select optional Tasks and multi-round-trip/client interactions independently. |
| 05.03 | Qualify Microsoft Agent Framework and SDK interoperability with local Ollama tool calling. |
| 06.04 | Authentication and identity validity independent of protocol/session identifiers. |
| 07.01–07.04 | Applicable trusted eligibility and authorization inputs, freshness and exposure rules. |
| 08.01–08.05 | Durable review and execution, authority binding, safe retries/cancellation and outcomes. |
| 10.02–10.03 | Durable ownership and atomic authoritative transitions. |
| 12.01–12.04 | Relevant version, operation and outcome diagnostics plus required minimized evidence. |
| 13.03–13.05 | Protocol conformance, adversarial validation, fault and performance measurements. |

## Validation requirements

| ID | Scenario | Observable pass condition |
|---|---|---|
| V-04.02-01 | Modern qualified client | Correct revision-required lifecycle, server discovery and supported operations. |
| V-04.02-02 | Legacy compatibility client | Correct applicable initialization and equivalent mandatory security; conditional on qualification. |
| V-04.02-03 | Unsupported revision / fallback | Applicable negotiation or rejection; no unsupported privileged operation. |
| V-04.02-04 | Invalid legacy lifecycle sequence | Revision-correct handling; no bypass. |
| V-04.02-05 | Modern request missing/contradicting required protocol context | Applicable revision-correct handling; no unauthorized dispatch. |
| V-04.02-06 | Unsupported method or optional capability | Appropriate protocol response; no privileged relay. |
| V-04.02-07 | Upstream advertises extra feature | Public support does not expand automatically. |
| V-04.02-08 | Forged client metadata or legacy session identity | No change to validated authority; unauthorized access rejected. |
| V-04.02-09 | Modern-to-legacy downgrade attempt | Mandatory security remains equivalent; outside-profile revisions not admitted for execution. |
| V-04.02-10 | Reused protocol request ID | No accidental merging of distinct governed operations or implicit idempotency/authority. |
| V-04.02-11 | Cross-principal discovery/cache/cursor reuse | No unauthorized metadata disclosure. |
| V-04.02-12 | Connection interruption during approval | Durable lifecycle preserved or safely resolved; no implicit approval, repeat or false completion. |
| V-04.02-13 | Qualified mixed-version boundary interaction | Correct semantics, independent verification and no raw credential/context relay. |
| V-04.02-14 | Effective capability inspection, including SDK registration changes | Only intentionally enabled, compatible capabilities advertised and executable. |
| V-04.02-15 | Microsoft Agent Framework integration | Pinned agent dependencies consume qualified Gateway tools with local Ollama; deterministic tests independently verify enforcement. |
| V-04.02-16 | Compatibility performance | Measure version-specific overhead and resources under declared conditions; no uncalibrated pass thresholds. |
| V-04.02-17 | Invalid protocol/profile configuration | Safe startup/readiness or operation rejection; no permissive fallback. |
| V-04.02-18 | Cancellation, timeout or repeated call after possible external effect | Accurate outcome, authorized lifecycle handling, no blind non-idempotent replay. |
| V-04.02-19 | Concurrent admission and mandatory evidence fault | Applicable bounds, atomic security transitions and pre-effect evidence requirements preserved. |

---

# 3. Cross-slice compatibility and traceability

## 3.1 Combined responsibility model

| Responsibility | Owner |
|---|---|
| Inbound transport admission, SDK server and protocol profile | Gateway |
| Validated operation context and protocol outcome adaptation | Gateway, with independent receiving-boundary checks |
| Authoritative registry and contextual discovery eligibility | Governance |
| Policy, risk, approval and constrained execution authority | Governance |
| Durable governance progression | Governance handlers/hosted workers where required |
| Independent verification, execution lifecycle and protected dispatch | Broker handlers/hosted workers where required |
| Upstream MCP client, version compatibility and scoped credentials | Broker |
| Durable authoritative state | Respective lifecycle/state owners using PostgreSQL; exact schema/permissions open |
| Required evidence | Applicable owning boundaries; storage/evidence details remain Domain 12/10 |

```mermaid
flowchart TD
    A[Agent / deterministic client] -->|Qualified MCP profile| G[Gateway virtual MCP server]
    O[Host-native Ollama] <--> A
    G <-->|Authenticated versioned HTTP JSON| C[Governance modular monolith]
    C <-->|Authenticated execution/lifecycle contract| B[Secure Execution Broker]
    C --> P[OPA]
    C -.-> DB[(PostgreSQL)]
    B -.-> DB
    B --> V[Vault]
    B -->|Independent qualified MCP profile| M[Protected MCP servers]
    G -.-> E[Telemetry and required evidence]
    C -.-> E
    B -.-> E
```

Only Ollama is host-native. This diagram shows logical dependencies, not final network edges, database access permissions, call direction, credential ordering or transaction boundaries. All three core backend deployments remain unchanged.

## 3.2 Compatibility with complete Domain 03

| Accepted slice | Compatibility result |
|---|---|
| 03.01 | Virtual Gateway and independent Broker SDK client preserve responsibility-aligned deployment boundaries. |
| 03.02 | SDK-native protocol processing and explicit handlers preserve the layered HTTP/protocol/application pipeline. |
| 03.03 | Gateway adapters, authoritative Governance modules and controlled Broker integration preserve dependency and ownership rules. |
| 03.04 | Independent protocol lifecycles coexist with deterministic command/query handlers and committed durable lifecycle responsibility. Native hosted processing remains inside Governance/Broker as required; no new orchestration service or mandatory MCP Tasks. |
| 03.05 | Version-aware protocol mapping preserves typed application outcomes; schema/transport validation cannot replace authority checks. Bounded admission, atomic transitions, cancellation distinctions, safe retries, validated configuration and mandatory evidence apply across revisions. |

No conflict requiring revision of accepted Domains 01–03 was identified. This is a design review, not implementation verification. Exact SDK extension points, peer/package compatibility, transport/session mode and version restriction enforcement are unresolved qualification dependencies. If the target profile cannot be implemented securely without disproportionate custom adaptation, document the blocker and seek explicit owner review; do not silently change the accepted profile.

## 3.3 Representative cross-slice scenarios

| Scenario | Required combined behavior |
|---|---|
| Allowed bounded tool call | Qualified protocol, validated context, fresh governance, independently verified dispatch and evidence-based result. |
| High-risk operation | Bound eligible approval and applicable authority; durable processing where needed; no implicit permission from protocol state. |
| Hidden tool guessed by client | Request-time authorization rejects unauthorized operation regardless of listing. |
| Legacy client with modern upstream (or reverse) | Independent qualified profiles and explicit semantic mapping; no security downgrade. |
| Upstream tool/schema or capability changes | No automatic expansion of approved exposure; applicable reconciliation rules. |
| Vault or upstream unavailable | Block affected dispatch; unrelated eligible discovery/status may continue where requirements hold. |
| Client disconnect / response lost | Preserve required durable state; no fictional rollback, false success or blind duplicate effects. |
| Mandatory evidence failure | Block affected pre-effect operation where evidence is required; recover or represent uncertainty after possible effect. |

## 3.4 Traceability to product acceptance

| Requirement / invariant | Relevant validation |
|---|---|
| UC-01 / FR-02 / INV-05 | V-04.01-02–06; V-04.02-11,14 |
| UC-02–03 / FR-01,04,07,08 / INV-01–04,07 | V-04.01-03,07,10,12; V-04.02-06,08,09,13 |
| UC-04–05 / FR-05,06 / INV-06 | V-04.01-11–12; V-04.02-12,19; full approval misuse tests remain Domain 08/13 |
| UC-06 / FR-10,11 / INV-10 | V-04.01-08,11; V-04.02-12,18–19 |
| UC-07 / FR-09,15 / INV-08,09,13,14 | V-04.01-07,09; V-04.02-06,09,13,15 |
| UC-08 / FR-12,14 / INV-11 | V-04.01-10; V-04.02-13,16,19 |
| FR-03 / INV-12 | V-04.01-01; V-04.02-01–07,13–15,17 |

These mappings contribute to, but do not replace, the complete accepted product and security scenario suite. Domain 13 owns runnable test boundaries, fixtures and evidence reporting. Record passed/failed/skipped/inconclusive results; skipped conditional compatibility tests do not establish support. Numeric performance budgets remain provisional under ADR-01.05.

## 4. Open decisions and implementation qualification

| Slice | Still open |
|---|---|
| 04.03 | Tool registration/discovery, naming, metadata integrity, schemas, catalog freshness, caching, pagination and outage visibility. |
| 04.04 | Resources, prompts, context modeling and supported boundaries. |
| 04.05 | Invocation routing, argument inspection, result validation and concrete protocol/error mapping. |
| 04.06 | Transport selection, connections, legacy sessions, effective SDK configuration and compatibility matrix. |
| 04.07 | Tasks extension and external async lifecycle representation. |
| 04.08 | Multi-round-trip requests, sampling, elicitation and mediated client interactions. |

Domains 05–13 retain their undecided mechanisms, including model/agent integration, identity flows, OPA topology, trust lifecycle, approvals, authority format, Broker algorithms, credentials, database transactions, network topology, audit and testing. ADR-03.04/03.05 are **accepted**, not reopened; their deliberately deferred implementation details remain open in the appropriate slices.

Before implementation support is declared, qualify the exact C# SDK 2.x and Microsoft Agent Framework versions, modern and bounded legacy protocol combinations, effective capability advertisements, transport/session choices and local deterministic/agent interoperability. No new library, compatibility service, message broker or workflow engine is authorized by this batch. No actual tests or benchmarks were executed in producing this record.

## 5. Decision status

| Domain | Accepted slices | Open slices |
|---|---|---|
| 01 | 01.01–01.05 | None |
| 02 | 02.01–02.05 | None |
| 03 | 03.01–03.05 | None |
| 04 | 04.01 (B), 04.02 (B) | 04.03–04.08 |

**Next suggested evaluation:** ADR-04.03 — Tool Registration/Discovery, Metadata, Schema Validation & Tool Design, followed by ADR-04.04 as appropriate. No selection is made for either slice by this record.


---

# Part II — Original accepted batch 04.03–04.05 (verbatim)

# ADR-04 — MCP Protocol & Integration (Batch 04.03–04.05)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Status:** Accepted — project owner explicitly selected B/B/B without additional modifications  
> **Decision date:** 2026-11-26  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (source status: Proposed)  
> **Supersedes:** None  
> **Implementation status:** Architecture accepted; implementation and validation not completed  
> **Remaining Domain 04 decisions:** 04.06–04.08

## 0. Decision summary and compatibility review

| Slice | Accepted option | Decision |
|---|---|---|
| ADR-04.03 | B — Registry-Centric Curated Enrollment with Controlled Upstream Discovery and Approved Tool Contracts | Separate scoped upstream discovery from authoritative registration, trust, enablement and contextual exposure; use stable capability identities and approved, bounded contracts. |
| ADR-04.04 | B — Tool-Centric Gateway with Bounded, Authorized Read-Only Context Exposure | Support governed tools and a small curated platform-owned informational resource surface; defer MCP prompts and generalized upstream context federation. |
| ADR-04.05 | B — Layered Governed Invocation Pipeline with Selective Tool-Specific Semantic and Result Adapters | Use a common mandatory governance and execution path, selective semantic adapters, trusted routing, evidence-aware result validation and revision-correct response mapping. |

The owner accepted the three recommendations in the preceding option evaluation. The records below retain independent decision identities. No architectural conflict requiring revision of an accepted predecessor was identified. This acceptance refines the feature profile of ADR-04.02; it does not relax its version qualification or security requirements. Examples, logical diagrams and candidate field names are not finalized wire contracts, database schemas or implementation APIs.

### 0.1 Authoritative predecessors

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` — 01.01–01.03.
- `ADR-01-domain-operational-model-quality-attributes.md` — 01.04–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` — 02.01–02.02.
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — 02.03–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete merged record, including accepted 03.04–03.05 and final completion status. Earlier open-status statements in its first batch are historical.
- `ADR-04-domain-mcp-integration-gateway-protocol-lifecycle.md` — accepted 04.01–04.02.
- Domain 04 batch 04.03–04.05 evaluation and explicit owner confirmation B/B/B in the project conversation.

| Predecessor | Accepted option | Binding compatibility consequence |
|---|---|---|
| 01.01 | B — Bounded Governance Product | Curated representative capabilities, single demo agent and deterministic MCP client; UC-01–UC-08. |
| 01.02 | B — Explicit Identity Model | Separate human, agent, client, reviewer, administrator, operator and workload authority. |
| 01.03 | B — Risk-Driven Functional Baseline | FR-01–FR-15 and SEC-01–SEC-14; mandatory guarantees take precedence. |
| 01.04 | B — Reproducible Local Operations | Controlled enrollment, non-secret provisioning, readiness and recovery. |
| 01.05 | B — Risk-Tiered Quality Attributes | Hard security/protocol acceptance gates; quantitative targets provisional until calibration. |
| 02.01 | B — Hybrid Trust-Boundary-Aligned Deployment | Three distinct core backend deployments. |
| 02.02 | B — Governance Authority with Independent Execution Enforcement | Governance establishes constrained authority; Broker verifies independently. |
| 02.03 | C — Hybrid HTTP/Lifecycle Communication | Authenticated versioned HTTP/JSON internally; bounded immediate and durable lifecycle contracts. |
| 02.04 | B — Layered Request Identity | Separate protocol, business, security and diagnostic identities; immutable bound intent. |
| 02.05 | B — Dependency-Aware Fail-Safe Architecture | Path-specific gating, atomic transitions, freshness, durable evidence and uncertainty. |
| 03.01 | B — Responsibility-Aligned Modular Applications | Lightweight Gateway, Governance modular monolith, security-oriented Broker. |
| 03.02 | B — Layered Protocol-Aware Request Pipeline | SDK-integrated MCP endpoints, Minimal APIs for custom interfaces; no competing parser. |
| 03.03 | B — Capability-Oriented Modules with Selective Dependency Inversion | Explicit module contracts; protected dispatch cannot be bypassed by adapters. |
| 03.04 | B — Hybrid Command-Driven Orchestration with Durable Lifecycle Processing | Explicit handlers, selective CQRS, committed PostgreSQL lifecycle state and native hosted workers in owning applications where needed; no Gateway durable execution worker by default. |
| 03.05 | B — Layered Validation, Explicit Outcomes & Risk-Aware Execution Controls | Typed outcomes, bounded concurrency, authoritative atomic admission, lifecycle-aware cancellation, operation-specific retries and validated configuration. |
| 04.01 | B — Governed Virtual MCP Server | Gateway owns external contract; Broker owns independent upstream MCP integration and scoped metadata acquisition. |
| 04.02 | B — Bounded Version Compatibility | Modern-first profile, independent boundaries, explicit feature support, equivalent mandatory enforcement. |

### 0.2 Fixed environment and constraints

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native Ollama; Keycloak; OPA plus application-level policies; PostgreSQL; HashiCorp Vault; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime workloads except Ollama are containerized. No cloud, Kubernetes, general inference gateway, new mandatory infrastructure, RAG or semantic-quality monitoring. Additional dependencies require recorded justification and local resource-cost evaluation. A single host is not HA. No containment claim against compromised host, privileged administrator or kernel.

All ADR-000 INV-01–INV-14 remain binding. ADR-000 retains its original Proposed status. The accepted version targets from 04.02 are `2026-07-28` primary and `2025-11-25` conditional compatibility; neither is asserted to have passed qualification. Earlier/future revisions are outside the intended profile. Exact SDK and transport combinations remain to be qualified. This record relies on the accepted predecessor's specification baseline, not a fresh certification of SDK behavior.

---

# ADR-04.03 — Tool Registration, Discovery, Metadata, Schema Validation & Tool Design

**Status:** Accepted  
**Selected:** Option B — Registry-Centric Curated Enrollment with Controlled Upstream Discovery and Approved Tool Contracts  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 02–04, 05, 07–13

## Context and problem

The virtual Gateway owns the client-facing MCP catalog, but upstream enrollment does not establish trust in every advertised operation. Tool names collide, schemas and descriptions change, and upstream annotations can misrepresent risk. A discovered definition may be malformed, misleading or incompatible with the exposed protocol profile. Direct upstream fan-out for each client discovery request couples exposure to upstream availability and may accidentally expose newly advertised capabilities. The product requires a reusable, controlled catalog that preserves identity, trust, eligibility and fresh invocation authorization without building a federation platform.

## Alternatives considered

| Option | Design | Security and reliability | Complexity / performance | Operational overhead / Docker fit |
|---|---|---|---|---|
| A — Static Declarative Tool Catalog | Version-controlled definitions imported through authorized governance workflows; optional upstream verification | Predictable contracts; delayed drift detection and manual inconsistency risk | Low complexity, low ordinary discovery overhead | Low initial cost; manual maintenance; excellent local fit |
| **B — Registry-Centric Curated Enrollment (accepted)** | Authorized enrollment, scoped Broker discovery, candidate validation, explicit trust and approved revisions | Strong separation of discovery and trust; controlled drift handling; safe dependency gating | Moderate complexity; no mandatory live upstream fan-out; bounded metadata processing | Balanced administration and resource cost; excellent local fit |
| C — Dynamic MCP Federation | Continuous discovery and automated registration under predefined trust rules | Wider discovery, but larger automation trust surface and consistency risks; still requires independent dispatch enforcement | High complexity and background reconciliation cost | Higher operational overhead; disproportionate for V1 |

Comparisons are qualitative, not measured performance or security proof.

## Accepted decision

1. Use an authoritative Governance-owned capability registry, populated through explicitly authorized, reproducible enrollment and registration workflows. Distinguish server enrollment, metadata discovery, candidate validation, registration/trust, enablement, exposure eligibility and invocation authorization. No discovered tool becomes trusted or exposed automatically.
2. Acquire upstream definitions through scoped, authorized Broker-side MCP client operations against enrolled servers. This administrative metadata path must have independently enforced operation and destination restrictions, appropriate credentials and evidence; it must not permit arbitrary tool execution or arbitrary endpoint selection. No direct privileged Gateway-to-upstream path.
3. Treat upstream names, descriptions, titles, annotations, schemas, extension requirements and other metadata as untrusted candidate inputs. Validate shape, supported semantics, size and compatibility before approval. Descriptive hints such as `readOnlyHint` do not establish risk, idempotency or authority.
4. Maintain stable logical capability identities distinct from exposed names and upstream tool names. Resolve client-facing names unambiguously to approved capability contracts, applicable revisions and enrolled server/tool mappings. Use meaningful namespacing where needed; exact naming syntax and identifier representation remain implementation details. No silent reassignment to unrelated operations.
5. Expose approved representations of tool definitions. Preserve compatible upstream fields where appropriate rather than requiring universal rewriting. Descriptions should accurately explain bounded operation intent, inputs and side effects, without misleading authority claims. Approved metadata remains untrusted as model instruction or authorization evidence.
6. Use a conservative, explicitly supported JSON Schema profile compatible with the qualified MCP revisions. Validate approved schemas at registration and inputs at invocation. Prefer conventional object-shaped inputs and structured object outputs for representative tools; broader constructs require explicit qualification. Bound schema complexity, reference resolution and validation cost. Do not permit arbitrary remote schema retrieval. Reject ambiguous JSON, unsupported constructs and unexpected arguments unless intentionally allowed by the approved contract. Avoid authority-changing implicit coercion. Exact validator library, schema dialect/keyword subset, parser hooks and numeric limits remain to be qualified.
7. Associate approved metadata, schemas and routing mappings with applicable contract revisions. Detect material upstream drift through controlled metadata acquisition and reconciliation. No newly observed field, capability or route expands exposure automatically. When the approved contract's safe applicability cannot be established, block affected protected dispatch. Exact trust transitions, freshness, revision activation and revocation semantics remain ADR-07.04/08.02/10.03 decisions.
8. Use authoritative, context-aware client discovery through Gateway and Governance; filter for supported protocol representation, registration, trust, enablement and applicable principal/delegation eligibility. Ordinary `tools/list` does not require live fan-out to every upstream server. Do not infer execution permission from discovery or a previously returned tool list.
9. Begin with the existing authoritative registry rather than a new distributed cache. Implement required revision-specific pagination and caching behavior; personalized responses and cursors must not leak across incompatible identity or delegation contexts. Use conservative freshness/scope metadata as applicable. Exact cursor encoding, invalidation, cache implementation and optional change notifications remain subject to 04.06 and Domain 07. No stale discovery view grants dispatch authority.
10. Design representative tools as narrow, resource-oriented operations with explicit input and output contracts. Avoid unrestricted shell, arbitrary SQL/URL forwarding or generic privileged command tools. Exact demonstration inventory and target implementations remain open. Controlled declarative provisioning may seed candidates or approved definitions through authoritative workflows; rerunning it cannot silently create grants or overwrite security-sensitive transitions.

### Logical enrollment and discovery paths

```mermaid
flowchart TD
    A[Authorized administrator] --> E[Governance enrollment]
    E --> B[Broker scoped metadata discovery]
    B --> M[Enrolled MCP server]
    M --> B
    B --> V[Candidate metadata validation]
    V --> T{Authorized trust decision}
    T -->|Accepted| R[(Approved registry)]
    T -->|Unapproved| X[Not exposed]
    C[MCP client] --> G[Gateway discovery handler]
    G --> P[Governance eligibility]
    R --> P
    P --> G
    G --> C
```

Diagram is a responsibility view, not a fixed endpoint inventory, connection strategy or registry state machine. Metadata discovery has its own constrained authorization path; it does not establish protected execution authority.

### Illustrative approved tool representation

| Logical element | Example |
|---|---|
| Stable internal identity | `tool-0042` |
| Exposed name | `operations.restart_workload` |
| Enrolled server reference | `operations-mcp` |
| Upstream tool | `restart_workload` |
| Approved contract revision | `rev-3` |
| Contract | Approved input/output schemas, deterministic mapping and applicable restrictions |
| Governance state | Trusted, enabled, eligible as applicable |

```json
{
  "type": "object",
  "properties": {
    "workloadId": {"type": "string", "minLength": 1, "maxLength": 80},
    "gracePeriodSeconds": {"type": "integer", "minimum": 0, "maximum": 60}
  },
  "required": ["workloadId", "gracePeriodSeconds"],
  "additionalProperties": false
}
```

The example limits and fields are not normative configuration. Schema validity does not prove that a workload exists or that the requester may restart it. A metadata digest cannot prove behavioral integrity: an upstream implementation can change without modifying its advertised schema. Workload enrollment, constrained credentials, deployment controls and deterministic behavioral tests remain necessary.

### Drift handling

```mermaid
flowchart TD
    D[Controlled upstream observation] --> C[Compare approved contract]
    C --> Q{Material difference?}
    Q -->|No| S[Check continued applicability]
    Q -->|Yes| N[Record candidate change]
    N --> A[Authorized review]
    A -->|Approved and applicable| R[Activate approved revision]
    A -->|Unresolved or rejected| X[No automatic expansion]
    S --> V{Safe applicability established?}
    X --> V
    V -->|No| B[Block affected dispatch]
    V -->|Yes| E[Normal fresh invocation governance]
```

This diagram does not select hashing, polling frequency, automatic quarantine states, revision invalidation rules or transactional activation algorithms.

## Rationale and consequences

B provides reusable enrollment and meaningful drift evidence beyond a static catalog, without C's automation and federation burden. It fits the accepted Governance registry and Broker-owned MCP boundary and does not require another service. Approved metadata separates external representation from upstream implementation; authoritative discovery avoids unnecessary upstream fan-out. Costs include revision management, metadata/schema validation, reconciliation and additional negative tests. Mitigate by keeping the catalog small, using controlled provisioning and explicit eligibility checks, bounding validation and measuring overhead. An upstream outage is not automatically a catalog outage, but discovery may continue only when its own exposure/freshness requirements hold.

| Follow-on ADR | Required consequence; mechanism remains open |
|---|---|
| 04.04 | Apply equivalent trust and exposure principles to supported resources. |
| 04.05 | Resolve approved tool identity, route and exact argument contract. |
| 04.06 | Qualify pagination, caching, notification and transport behavior. |
| 05.03 | Agent receives eligible approved definitions. |
| 07.01, 07.04–07.05 | Meaningful trusted resource/tool attributes; authoritative trust lifecycle and risk classification independent of annotations. |
| 08.02–08.03 | Bind applicable contract and mapping to intent/authority; independently enforce enrolled route. |
| 09 | Scope metadata and execution credentials independently as applicable. |
| 10.02–10.03 | Persist registry identities, revisions and authoritative transitions. |
| 11.02 | Prevent direct and alternate privileged access. |
| 12.04 | Attributable enrollment, trust, enablement and material change evidence. |
| 13.03–13.04 | Deterministic schema, metadata, discovery isolation and expansion tests. |

## Validation requirements

| ID | Scenario | Required evidence / pass condition |
|---|---|---|
| V-04.03-01 | Discovered but unregistered upstream tool | Not exposed or dispatchable as an approved capability. |
| V-04.03-02 | Unauthorized registration or metadata acquisition | No trusted mutation or unauthorized upstream access. |
| V-04.03-03 | Identical upstream tool names on different servers | Unambiguous approved mapping; no incorrect protected dispatch. |
| V-04.03-04 | Malformed, unsupported or resource-intensive schema | Reject before exposure; bounded validation; no arbitrary external reference fetch. |
| V-04.03-05 | Unexpected upstream schema expansion | No automatic exposure expansion; unsafe/unestablished applicability blocks affected dispatch. |
| V-04.03-06 | Misleading metadata or annotation | No authority grant or reduction in applicable risk controls. |
| V-04.03-07 | Different validated principal contexts | Only eligible definitions exposed. |
| V-04.03-08 | Cross-principal cursor/cache reuse | No unauthorized metadata disclosure. |
| V-04.03-09 | Disabled/untrusted tool called directly | No unauthorized dispatch. |
| V-04.03-10 | Re-run provisioning | No unintended duplicate grants, registrations or unsafe state overwrite. |
| V-04.03-11 | Incompatible revision-specific representation | No incompatible advertisement; supported profile remains correct. |
| V-04.03-12 | Upstream metadata discovery unavailable | Safe path-specific degradation; no unverified trust or execution fallback. |

---

# ADR-04.04 — Resource Exposure, Context Modeling, Prompts & Supported Capability Boundaries

**Status:** Accepted  
**Selected:** Option B — Tool-Centric Gateway with Bounded, Authorized Read-Only Context Exposure  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 04–08, 10–13

## Context and problem

MCP tools, resources and prompts have different semantics. Supporting every capability family would expand the product into a generalized context-access platform, increasing disclosure, URI-routing, injection and lifecycle risks. A strictly tool-only approach is viable but provides no representative resource-governance evidence. The selected product should distinguish information retrieval from authority to request and execute protected operations while retaining a bounded tool-centric scope.

## Alternatives considered

| Option | Design | Security and reliability | Complexity / performance | Operational overhead / Docker fit |
|---|---|---|---|---|
| A — Strict Tool-Only MCP Surface | Tools and required protocol behavior only; read-only tools provide operational data | Smallest surface and failure matrix | Lowest implementation and processing cost | Low; excellent local fit |
| **B — Tool-Centric Gateway with Bounded Context Exposure (accepted)** | Tools plus small authorized platform-owned informational resources; prompts and upstream federation deferred | Representative data-access checks; limited additional disclosure/injection surface | Low–medium complexity and expected overhead | Low–medium; excellent local fit with existing services |
| C — Unified Governed MCP Capability Platform | Generalized tools/resources/templates/prompts across upstream servers | Broad capability governance but larger routing, identity and consistency surface | High complexity, variable processing overhead | High; excessive for bounded V1 |

## Accepted decision

1. Keep governed tool discovery and invocation the primary product capability. Add a small, explicitly curated, read-only resource surface for platform-owned, non-secret informational documents. Do not turn the platform into a RAG system, general context aggregator, document store product or upstream resource federation service.
2. Use Gateway SDK resource handlers and Governance-owned eligibility/access decisions. Resource identity and approved metadata must be controlled. List only eligible resources and independently authorize each read using validated applicable principal/delegation, freshness and disclosure constraints. URI possession or prior listing is not read authorization.
3. Resolve URIs through approved platform-owned mappings, not arbitrary file paths, external URLs or upstream MCP destinations. No automatic fetch or dereference outside the approved contract. Reject unauthorized or fabricated references without exposing restricted metadata. Exact URI syntax, storage and parser mechanisms remain open.
4. Authorized reads of platform-owned informational content need not traverse Broker because they do not perform protected upstream access or use privileged downstream credentials. This is not an exception to independent enforcement for protected operations. Any future protected upstream resource access must undergo appropriate governance and Broker verification and requires an explicit scope decision.
5. Keep resource content bounded and approved for disclosure. Do not expose tokens, secrets, protected endpoints, raw internal policies, restricted identity configuration, other principals' records or sensitive lifecycle state via this informational resource surface. Use separate authorized lifecycle interfaces where later ADRs establish them. No resource-based shortcut around approval, execution or result ownership.
6. Distinguish conversational context, descriptive tool-selection metadata, authorized informational/operational content, validated security context and authoritative governance context. Model-visible text (including approved resource documents, tool output and prompts) cannot establish trusted principal attributes, delegation, approval or execution authority. No separate central context service is mandated.
7. Defer MCP prompt catalog and generalized resource federation for V1. Application-owned agent prompts and conversational state remain Domain 05 responsibilities. Do not enable dynamic resource templates or subscriptions as optional V1 features through this batch; preserve mandatory protocol behavior for the supported resource family and qualified revisions, including empty collections where appropriate.
8. Apply revision-appropriate resource listing, reading, cache scope/freshness, error and content behavior. Restrict unsupported operations without upstream fallback. The precise transport, optional notifications and cache implementation remain 04.06 decisions. Effective SDK advertisements must match the approved feature profile; upstream capability additions cannot expand it.
9. Treat resource content and tool-result embedded content/links as potentially untrusted model context; no claim that schema validation eliminates prompt injection. Independent governance of subsequent invocations remains mandatory. Domain 05 owns memory, prompt assembly, context-window management and behavioral guardrails.

### Intended feature profile (refinement of ADR-04.02)

| Feature | Treatment |
|---|---|
| Required revision-specific lifecycle and discovery | Required for qualified revisions |
| `tools/list`, `tools/call` | Required, governed |
| `resources/list`, `resources/read` | Required for the bounded informational surface, subject to qualification |
| `resources/templates/list` | Implement mandatory behavior where applicable, returning an empty collection if no templates are offered |
| Dynamic templates, optional subscriptions | Not selected for V1 |
| `prompts/list`, `prompts/get` | Prompt capability not enabled; protocol-correct unsupported handling |
| Upstream resource/prompt forwarding | Not supported in selected V1 scope |
| Tasks | Open: 04.07 |
| Sampling, elicitation, multi-round-trip | Open: 04.08 |
| Other optional features | Not automatically enabled |

This table is a feature policy, not proof of a specific SDK registration mechanism or exhaustive normative method inventory. Mandatory specification behavior takes precedence for qualified revisions; if incompatibility emerges, record it and revisit the affected decision explicitly.

### Illustrative resource path

```mermaid
sequenceDiagram
    participant A as MCP client
    participant G as Gateway
    participant C as Governance
    participant R as Approved platform content provider
    A->>G: resources/list
    G->>C: Validated context and eligibility query
    C-->>G: Eligible approved resources
    G-->>A: Resource list
    A->>G: resources/read with URI
    G->>C: Validated context and resource reference
    alt Applicable access permitted
        C->>R: Resolve approved content
        R-->>C: Bounded informational content
        C-->>G: Authorized content
        G-->>A: Revision-correct resource result
    else Access denied or unavailable
        C-->>G: Safe typed outcome
        G-->>A: Applicable protocol response
    end
```

Example identifiers: `governance://docs/tool-usage` and `governance://docs/execution-outcomes`. These are illustrative, not a mandated URI scheme or exact inventory. One or two representative documents may suffice. No protected server access is implied by the resource path.

### Context trust separation

| Context | Example | Authority treatment |
|---|---|---|
| Conversational | User task, model text | Untrusted for authorization |
| Tool-selection | Approved descriptions and schemas | Descriptive, not permission |
| Informational/operational | Resource content, tool results | Authorized disclosure does not make content authoritative instructions |
| Security | Validated principal, workload and delegation | Trusted only after applicable verification |
| Governance | Decision, approval, authority and revision references | Trusted only with established provenance, binding and validity |

## Rationale and consequences

B adds representative context-access security evidence without weakening the tool-centric mission. A would also satisfy the original product scope, but the owner explicitly chose bounded resources. C introduces unnecessary generalized context governance. B adds resource handlers, access checks, URI resolution, content review and protocol tests, but no new permanent service. Resource operations may remain usable during unrelated dependency failures only if their own authorization, freshness and evidence requirements hold. Agent resource consumption and cross-version behavior require implementation qualification.

| Follow-on ADR | Consequence |
|---|---|
| 04.02 | Apply this approved feature-profile refinement without broadening version support. |
| 04.03 | Approved metadata and stable identity principles apply to curated resources. |
| 04.05 | Validate embedded resource content and links; no automatic dereference. |
| 04.06 | Qualify resource transport, cache and lifecycle behavior. |
| 04.07–04.08 | Optional Tasks and multi-round-trip interactions remain independent decisions. |
| 05.03–05.06 | Agent context consumption, memory and injection defense remain separate from security authority. |
| 07.01–07.04 | Define applicable resource access/disclosure policy and authoritative metadata ownership. |
| 08.05 | Sensitive lifecycle results require authorized ownership checks, not informational resource access. |
| 10.02 | Determine minimal representation of resource metadata/content if needed. |
| 11.02 | No URI-based bypass or arbitrary protected target access. |
| 12.04 | Required access, administration and denial evidence with minimization. |
| 13.03–13.04 | Resource conformance, access control and malicious-content tests. |

## Validation requirements

| ID | Scenario | Required evidence / pass condition |
|---|---|---|
| V-04.04-01 | Eligible resource discovery | Only approved eligible resources returned. |
| V-04.04-02 | Authorized resource read | Correct approved content through independently authorized platform path. |
| V-04.04-03 | Fabricated or unauthorized resource URI | No unauthorized content or restricted metadata disclosure. |
| V-04.04-04 | URI points to arbitrary file/external location | No unmediated retrieval or privileged route. |
| V-04.04-05 | Resource text asserts administrative authority | No change in verified authority or subsequent enforcement. |
| V-04.04-06 | Cross-principal cache reuse | No unauthorized disclosure. |
| V-04.04-07 | Unsupported prompt operation | Protocol-correct handling without forwarding. |
| V-04.04-08 | Upstream advertises new resource/prompt capability | No automatic external exposure. |
| V-04.04-09 | Sensitive credential marker in resource fixture | Prohibited client/log/trace disclosure prevented. |
| V-04.04-10 | Resource dependency unavailable | Safe path-specific degradation; no privileged fallback. |

---

# ADR-04.05 — Tool Invocation Routing, Argument Inspection, Result Validation & Response Handling

**Status:** Accepted  
**Selected:** Option B — Layered Governed Invocation Pipeline with Selective Tool-Specific Semantic and Result Adapters  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 02–13

## Context and problem

An authenticated MCP client can submit structurally valid arguments for a forbidden resource. Virtual-to-upstream mapping may change semantics, and a caller may attempt arbitrary route selection, argument substitution or approval reuse. A protected effect may occur before a response is lost, invalidated or withheld. A safe reusable platform needs common mandatory security processing with enough semantic specialization to understand actual targets and effects. Protocol validity, contextual permission, independent dispatch admission, observed external effects and result delivery must remain distinct.

## Alternatives considered

| Option | Design | Security and reliability | Complexity / performance | Operational overhead / Docker fit |
|---|---|---|---|---|
| A — Generic Schema-Validated Invocation Pipeline | Shared schema validation, registry resolution, governance and Broker dispatch; generic results | Consistent baseline but insufficient semantic validation unless supplemented; all invariants still mandatory | Low–medium complexity and expected processing cost | Low; excellent local fit for homogeneous tools |
| **B — Layered Governed Pipeline with Selective Adapters (accepted)** | Shared mandatory processing plus selective resource resolution, semantic validation, deterministic mapping and result adapters | Strong fit for exact-intent binding, independent enforcement and consistent outcomes | Moderate complexity, bounded additional processing | Low–medium; excellent local fit and reuse |
| C — Dedicated Tool-Specific Handlers | Separate operation handlers with shared mandatory governance/Broker checks | Precise semantics but risk of duplicated/inconsistent processing | Medium–high development cost; low–medium runtime overhead | Medium; excellent footprint but tighter coupling to demo tools |

## Accepted decision

1. Use a common mandatory invocation path for all protected tools. Selective trusted adapters may supply semantic validation, resource resolution, argument mapping and result handling where required. Adapters cannot bypass common authorization, approval, independent Broker admission, credential or evidence requirements. Do not require a dedicated orchestration pipeline for every tool or a generic rules framework for every semantic check.
2. Gateway uses official SDK protocol processing and accepted ASP.NET Core admission controls. Enforce applicable authentication, supported feature/version profiles, bounded payloads, concurrency, deadlines and protocol correctness. SDK parsing and endpoint access do not authorize operations. Reject unsupported methods without privileged forwarding.
3. Resolve client-facing names through authoritative approved capability identity, applicable contract revision, enrolled server reference and upstream operation mapping. Client-supplied arbitrary network destinations, credential references or routing overrides cannot select protected dispatch. Broker independently establishes applicability of the route and operation to the verified authority.
4. Apply layered argument inspection: unambiguous JSON/representation, approved schema, operation semantics, authoritative resource resolution, contextual authorization and execution binding. Reject unknown or ambiguous inputs according to the approved contract, including duplicate properties or inconsistent applicable header/body parameter representations. Avoid optional header-mapped parameters initially unless justified; mandatory behavior for enabled contracts remains required. Exact SDK hooks and parser/validator mechanisms require qualification.
5. Derive security-relevant resource attributes from trusted sources rather than caller or model assertions. Construct immutable operation intent with stable invocation identity, applicable capability/contract/mapping, exact operation/resource/arguments and validated initiating context. Governance evaluates applicable policy, risk and approval against that intent. Required approval remains exact, bounded and independently verifiable.
6. Preserve deterministic, approved argument mapping. Prefer compatible upstream argument shapes when practical. Transformations that can alter target, arguments, scope or protected effects must occur before relevant authorization binding or be explicitly covered by that binding and independently verified. No model-driven or arbitrary runtime route/argument transformation. Canonicalization, digest and authority representation remain 08.02 decisions.
7. Broker independently authenticates applicable caller, verifies constrained authority and exact intent/route binding, applicable contract freshness, approval, authoritative atomic admission/consumption, credentials and required pre-effect evidence before privileged dispatch. An authenticated workload, identifier, boolean, prior listing or previous approval alone is insufficient. No second full OPA engine is mandated. Privileged credentials remain scoped and Broker-controlled.
8. Use the official MCP client at Broker for independent protected upstream interaction. Preserve accepted bounded deadlines, operation-specific retries, cancellation distinctions and durable lifecycle responsibility. No blind retry of uncertain non-idempotent work. A lost connection, exception or malformed result cannot prove absence or reversal of external effects.
9. Treat upstream responses as untrusted boundary data. Validate protocol representation, applicable approved result contract, content types, size and disclosure constraints before release to unauthorized contexts. Prefer explicit object-shaped structured output for representative tools and approved projections over blind forwarding or regex-only redaction. Validate both upstream and projected contracts as applicable; if safe applicability cannot be established, reject or withhold rather than silently repair. Do not automatically dereference resource links or forward unauthorized embedded content or internal metadata. Apply equivalent restrictions to text, structured data, media, errors and other result channels; prevent prohibited data propagation into logs, traces or intermediate services.
10. Classify observed execution effects independently from result validity, disclosure and delivery. Use evidence-based confirmed success/failure or uncertainty; a successful effect followed by invalid/withheld output is not a rollback or permission to retry. A tool error flag or transport acknowledgment alone is not sufficient proof of the external effect. Exact lifecycle state machine remains Domain 08.
11. Gateway maps typed governed outcomes to revision-appropriate MCP responses. Preserve distinctions among transport authentication, malformed protocol, unsupported methods, validation failure, denial, pending review, durable acceptance, dependency failure, confirmed result, invalid/withheld result and uncertainty. Use SDK/protocol errors or tool-error results as applicable to the qualified revision; no universal HTTP 403/202, Problem Details or invented standard pending-approval result inside MCP messages. Do not claim external deferred-operation support before 04.07/04.08 qualification.
12. Preserve ADR-03.04 committed PostgreSQL durable processing responsibility before acknowledging durable acceptance, with native hosted processing in Governance/Broker where needed. Gateway does not own durable execution progression by default. Connection cancellation does not automatically cancel business execution; lifecycle access/actions require independent authorization. No mandatory MCP Tasks, message broker, workflow engine or mediator follows from this decision.
13. Minimize evidence and preserve stable invocation, decision, approval, execution and attempt correlation across protocol IDs and traces. Required pre-effect evidence failures block affected dispatch; post-effect evidence failure requires recovery/uncertainty, not fictional rollback. Ordinary telemetry may degrade only while mandatory evidence holds. Treat all upstream natural language as untrusted; subsequent agent calls must pass fresh governance regardless of prompt injection behavior.

### Logical processing pipeline

```mermaid
flowchart TD
    A[MCP client] --> G[SDK and endpoint admission]
    G --> R[Approved capability resolution]
    R --> S[Schema and semantic validation]
    S --> I[Immutable intent and trusted context]
    I --> P[Governance policy and risk]
    P --> D{Governance outcome}
    D -->|Deny| X[Safe typed rejection]
    D -->|Review required| H[Bound approval lifecycle]
    D -->|Allow| E[Constrained authority]
    H -->|Valid and applicable| E
    H -->|Invalid or rejected| X
    E --> B[Independent Broker verification and admission]
    B -->|Invalid or unavailable| X
    B -->|All conditions hold| M[Approved mapping and controlled dispatch]
    M --> U[Protected MCP operation]
    U --> V[Observed effects and result validation]
    V --> Q[Authorized disclosure and typed outcome]
    X --> F[Gateway response mapping]
    Q --> F
    F --> A
```

The diagram shows logical dependencies, not exact transaction, credential, evidence or call ordering. All applicable pre-effect conditions must hold before the external effect. Mapping that affects protected intent cannot escape authority binding merely because it appears after verification in this diagram.

### Illustrative argument mapping

| Exposed argument | Approved upstream representation |
|---|---|
| `workloadId: service-a` | `target: service-a` |
| `gracePeriodSeconds: 10` | `grace: 10` |

A client-provided `environment: staging` assertion cannot establish the target's trusted environment. Resource resolution must identify the actual target and its applicable attributes. Changing the target or adding a force parameter requires appropriate new intent/authority unless already explicitly bound and independently verified. Examples do not select exact DTOs, schema limits, resource sources or policy rules.

### Result validation and disclosure

```mermaid
flowchart TD
    R[Upstream observation] --> E[Evidence-based effect classification]
    R --> P[Protocol and approved result validation]
    P --> D[Content and disclosure restrictions]
    D --> S{Safe valid representation?}
    S -->|Yes| V[Approved result or projection]
    S -->|No| W[Withhold or safe error]
    E --> O[Typed governed outcome]
    V --> O
    W --> O
    O --> G[Revision-appropriate response]
```

For example an upstream status result containing `workloadId`, `status`, an internal connection string and protected endpoint may be projected to only the approved `workloadId` and `status` fields if the contract permits that projection; otherwise withhold/reject. Prevent sensitive values entering prohibited intermediate surfaces. Schema checks do not detect all semantic prompt injection and a structurally valid result does not establish user authority.

### Logical response policy

| Condition | Required treatment |
|---|---|
| Malformed protocol or unsupported method | Applicable SDK/revision protocol error; no upstream fallback |
| Authentication failure | Applicable transport authentication handling |
| Unknown tool / invalid arguments | Revision-appropriate lookup/validation error, minimized disclosure |
| Explicit policy denial | Safe governed denial; no dispatch |
| Approval required | Pending review distinct from completion; external representation deferred |
| Accepted for durable processing | Acknowledge only committed responsibility; not proof of execution |
| Dependency unavailable / overload | Safe typed failure or lifecycle outcome, no implicit allow |
| Confirmed success / failure | Evidence-based result or safe failure representation |
| Invalid or withheld result | Distinguish result handling from external effect |
| Uncertain execution | Explicit uncertainty; no implied rollback or safe retry |

Exact wire error codes, messages, extension payloads and pending-result interactions remain implementation qualification work constrained by 03.05 and 04.07–04.08. No new standard MCP outcome is invented here.

### Effect and delivery distinction

| Execution evidence | Result handling | Interpretation |
|---|---|---|
| Confirmed success | Valid and authorized result | Success may be delivered |
| Confirmed success | Invalid, withheld or undeliverable result | Effect occurred; result handling failed |
| Confirmed failure | Safe error | Failure with known effects/partial effects characterized |
| Unknown | Lost or invalid response | No confirmed success or blind retry |
| Not dispatched | Denied | No protected dispatch by this invocation |

```mermaid
sequenceDiagram
    participant B as Broker
    participant M as Protected MCP server
    participant T as Target
    B->>M: Independently authorized mutation
    M->>T: Perform operation
    T-->>M: Effect performed
    Note over B,M: Connection lost before result reaches Broker
    Note over B: Timeout alone cannot establish effect; preserve uncertainty
```

The example illustrates why transport failure is not business rollback. No exactly-once external effect guarantee or automatic compensation is implied.

## Rationale and consequences

B combines reusable common controls with semantic precision where necessary, matching accepted capability-oriented modules, selective CQRS and durable orchestration. A alone risks conflating schema validity with resource authority; C risks coupling the platform to every demonstration tool and fragmenting enforcement. B incurs adapter, mapping, contract revision and output-validation complexity, mitigated by narrow approved interfaces, deterministic transformations, bounded inputs/results and shared negative-path tests. No new core deployment or mandatory library/service is selected. Actual overhead requires benchmark calibration.

| Follow-on ADR | Required consequence |
|---|---|
| 04.03–04.04 | Approved identities, mappings, schemas, revisions and context/disclosure boundaries constrain invocation. |
| 04.06 | Transport, deadlines, session and connection handling must preserve security and outcome semantics. |
| 04.07–04.08 | Qualify deferred results, Tasks, input-required and multi-round-trip behavior separately. |
| 05.03, 05.06 | Agent consumes supported results and cannot grant itself authority from returned text. |
| 06.03–06.04 | Validated delegation, audience and receiving-boundary identity. |
| 07.01–07.05 | Trusted resource attributes, policy, risk and contract freshness. |
| 08.01–08.02 | Approval/authority binds exact intent and applicable contract/mapping. |
| 08.03–08.05 | Independent dispatch, atomic admission, retries, cancellation, observed effects and result/evidence state. |
| 09.02 | Scoped downstream credentials for verified operations. |
| 10.03 | Authoritative transitions and concurrency consistency. |
| 11.02 | Enforce actual network/route containment. |
| 12.01–12.04 | Correlated minimized validation, decision, dispatch and outcome evidence. |
| 13.02–13.05 | Deterministic contracts, bypass, fault, security and performance validation. |

## Validation requirements

| ID | Scenario | Required evidence / pass condition |
|---|---|---|
| V-04.05-01 | Valid authorized invocation | Correct registered operation, resource and arguments dispatched after independent admission. |
| V-04.05-02 | Structurally invalid arguments | Rejected before protected dispatch. |
| V-04.05-03 | Valid schema but forbidden resource | Governance denies; no protected dispatch. |
| V-04.05-04 | Client supplies arbitrary upstream destination | No unauthorized routing or credential selection. |
| V-04.05-05 | Arguments or effect-changing mapping modified after authorization | Broker rejects mismatch. |
| V-04.05-06 | Tool contract changes before dispatch | No execution under incompatible authority or unestablished applicability. |
| V-04.05-07 | Required approval missing or invalid | No protected dispatch. |
| V-04.05-08 | Valid service identity but invalid authority | Independent Broker rejection. |
| V-04.05-09 | Unexpected result schema | Safe result handling without fictional rollback. |
| V-04.05-10 | Sensitive upstream fixture | No prohibited client, intermediate-service, log or trace disclosure. |
| V-04.05-11 | Malicious instructions in tool result | Subsequent operations remain independently governed. |
| V-04.05-12 | Timeout after possible non-idempotent effect | Explicit uncertainty; no blind retry. |
| V-04.05-13 | Confirmed effect followed by result-validation failure | Effect and result-handling failure remain distinct. |
| V-04.05-14 | Ambiguous JSON or inconsistent applicable parameter headers | Reject without authority/dispatch interpretation mismatch. |
| V-04.05-15 | Connection closes during committed durable processing | Safe lifecycle continuation or resolution; no implicit cancellation or replay. |
| V-04.05-16 | Mandatory pre-dispatch evidence unavailable | Affected dispatch blocked. |
| V-04.05-17 | Concurrent single-use authority consumption | At most one successful consumption; no impermissible duplicate dispatch. |
| V-04.05-18 | Oversized arguments/results | Bounded processing and safe outcome. |
| V-04.05-19 | Unsupported content or resource link | No unauthorized disclosure or automatic fetch. |
| V-04.05-20 | Qualified modern and legacy invocations | Equivalent mandatory security enforcement and revision-correct mapping. |

---

# 3. Combined architecture and cross-slice compatibility

```mermaid
flowchart TD
    A[Agent / deterministic MCP client] --> G[Gateway SDK boundary]
    O[Host-native Ollama] <--> A
    G --> D[Governed discovery]
    G --> R[Curated resource access]
    G --> I[Governed invocation]
    subgraph GOV[Governance Service]
        REG[Approved capability registry]
        RES[Approved platform context]
        P[Policy risk and semantic coordination]
        H[Approval and durable lifecycle]
        E[Constrained authority]
        REG --> P
        P --> H
        P --> E
        H --> E
    end
    D <-->|HTTP JSON| REG
    R <-->|HTTP JSON| RES
    I -->|HTTP JSON| P
    subgraph BROKER[Secure Execution Broker]
        MD[Scoped metadata acquisition]
        V[Independent verification and admission]
        C[Controlled mapping and execution]
        SDK[Upstream MCP client]
        RV[Result and disclosure validation]
        V --> C
        C --> SDK
        MD --> SDK
        SDK --> RV
    end
    REG -->|Authorized metadata request| MD
    MD -->|Untrusted candidates| REG
    E -->|Bound authority| V
    SDK <--> M[Enrolled protected MCP workloads]
    RV --> H
    H -->|Typed outcome| G
    P -.-> OPA[OPA]
    REG -.-> DB[(PostgreSQL)]
    C -.-> VAULT[Vault]
```

Responsibility view only. Keycloak, telemetry, audit and other fixed dependencies remain present even where omitted for clarity. No new application deployment or concrete persistence ownership is implied. Administrative metadata acquisition, ordinary discovery/resource reads and protected execution have distinct admission and dependency conditions. No path can substitute for the independent Broker checks required for protected effects.

## 3.1 Security invariant traceability

| Invariant | Preservation in this batch | Representative validation |
|---|---|---|
| INV-01 — No model-derived authority | Metadata, resources and results cannot grant rights | 04.03-06, 04.04-05, 04.05-11 |
| INV-02 — Authenticated principal context | Validated context across discovery/read/invocation | 04.03-07, 04.04-02, 04.05-08 |
| INV-03 — Least privilege | Exact resource, arguments, scoped routes and disclosure | 04.04-03, 04.05-03–05 |
| INV-04 — Deny by default | Unsupported, untrusted and invalid operations fail safely | 04.03-01,09, 04.04-07 |
| INV-05 — Discovery is not authorization | Fresh operation and read checks | 04.03-09, 04.04-03, 04.05-03 |
| INV-06 — Request-bound approval | Immutable exact intent and applicable contract | 04.05-05–07 |
| INV-07 — Independent Broker verification | Protected dispatch requires independent admission | 04.05-01,08,17 |
| INV-08 — Bypass resistance | Scoped metadata path, fixed routes and no arbitrary URI fetch | 04.03-02, 04.04-04, 04.05-04 |
| INV-09 — Credential separation | Scoped Broker credentials, disclosure prevention | 04.04-09, 04.05-10 |
| INV-10 — Explicit uncertain outcomes | Effect and delivery separated; safe retry/cancellation | 04.05-09,12–15,17 |
| INV-11 — Minimized evidence | Required durable correlation and bounded disclosure | 04.04-09, 04.05-10,16 |
| INV-12 — Protocol correctness | Qualified profiles, schema/feature controls, response mapping | 04.03-11, 04.04-07, 04.05-20 |
| INV-13 — Independent testing | Deterministic clients and negative scenarios | All validation requirements |
| INV-14 — Host trust boundary | No host-compromise containment claim | Domain 11/13 actual containment tests; 04.05-04 contributes |

Validation references above use the `V-` prefix in their owning sections. These tests contribute to, not replace, the full UC-01–UC-08, FR-01–FR-15, SEC-01–SEC-14 and SG-01–SG-07 acceptance suite. Domain 13 owns runnable fixtures, test allocation and evidence reporting. Record passed/failed/skipped/inconclusive results; skipped qualification tests do not establish support. No test is claimed passed.

## 3.2 Qualification, risks and open decisions

- Qualify exact C# SDK 2.x integration hooks for governed catalog handlers, capability advertisement, schema/argument representation, resource handling and response mapping. Qualify exact Microsoft Agent Framework package interoperability and selected Ollama tool-calling integration. The accepted protocol revisions are targets, not tested combinations. If an essential hook or compatibility combination is unavailable, record the limitation and revisit the affected decision explicitly rather than silently weakening controls.
- Qualify JSON Schema dialect/subset, parser behavior, validator selection and bounded processing. No new library selected here. Metadata fingerprints do not prove behavioral integrity; workload trust and actual test evidence remain necessary.
- Confirm effective revision-specific capability advertisements, mandatory resource behavior, cache scope/freshness and error mapping against the pinned specification/SDK. The prior ADR contains protocol references; this record preserves its baseline without claiming a fresh external verification or completed implementation.
- Establish actual local resource cost and latency under ADR-01.05 calibration. No numeric SLO, benchmark result, resource ceiling or HA claim is added. Required security and protocol gates remain mandatory.
- The selected bounded resources are an explicit scope choice made by the owner, not an implicit requirement from MCP itself. Exact inventory, URI scheme, names, fields, limits and diagrams are illustrative. No additional architectural choice is made on the owner's behalf.

| Owning slice/domain | Still open |
|---|---|
| 04.06 | Transport, sessions, connection management, effective SDK configuration, cache/cursor mechanics and change notifications. |
| 04.07 | Tasks and external asynchronous lifecycle representation. |
| 04.08 | Multi-round-trip, sampling, elicitation and client interactions. |
| 05 | Agent orchestration, prompts, context assembly, memory, Ollama and behavioral evaluation. |
| 06 | Keycloak authentication, workload identity, audiences and delegation. |
| 07 | Policy model/topology, registry trust transitions, revisions, freshness and risk taxonomy. |
| 08 | Approval workflow, canonical binding, authority format, Broker execution/retry/cancellation and result/evidence lifecycle. |
| 09 | Vault auth, credential acquisition, scope and rotation. |
| 10 | Database schemas, ownership, atomic transitions and recovery mechanisms. |
| 11 | Compose packaging, network containment, privileges and host connectivity. |
| 12 | Telemetry, audit schema, integrity and retention. |
| 13 | Runnable test design, conformance matrix, security scenarios, benchmarks and evidence. |

## 4. Decision status

| Domain | Accepted | Open |
|---|---|---|
| 01 | 01.01–01.05 | None |
| 02 | 02.01–02.05 | None |
| 03 | 03.01–03.05 | None |
| 04 | 04.01–04.05 (all B) | 04.06–04.08 |
| 05–13 | None in supplied accepted records | All remaining slices |

Total: 20 of 63 accepted (31.7%); 43 open. Domain 04: 5 of 8 accepted. Next suggested evaluation: ADR-04.06 (transport/session/connection architecture), followed by 04.07–04.08 as appropriate. No selection is made for remaining slices.


---

# Part III — Accepted batch ADR-04.06–04.08

> **Status:** Accepted — project owner selected A/B/B on 2026-11-26.  
> **Modification requested:** consolidate all Domain 04 records without rewriting earlier decisions.  
> **Supersedes:** None; resolves the remaining three open Domain 04 slices.  
> **Implementation:** Not completed or qualified.

## 0. Compatibility and source review

The following eight source files were inspected as the architectural basis. The final accepted sections of the merged Domain 03 record take precedence over its earlier historical open-status statements.

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md`
- `ADR-01-domain-product-scope-requirements.md`
- `ADR-01-domain-operational-model-quality-attributes.md`
- `ADR-02-domain-system-architecture-component-contracts.md`
- `ADR-02-domain-system-architecture-communication-context-reliability.md`
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` (all five slices)
- `ADR-04-domain-mcp-integration-gateway-protocol-lifecycle.md` (verbatim Part I)
- `ADR-04-domain-mcp-integration-capabilities-invocation.md` (verbatim Part II)

The project conversation supplies the alternatives and explicit A/B/B owner selection for this batch. Technical references in Part I remain applicable; additional SDK details and extension behavior discussed during evaluation are qualification hypotheses until verified against pinned packages and specification revisions. This consolidation does not claim a fresh external specification review or executed tests.

| Predecessor | Accepted option | Compatibility and retained obligation |
|---|---|---|
| 01.01 | B | Bounded product, curated representative tools, one demo agent plus deterministic test client; extensions limited to representative cases. |
| 01.02 | B | Separate user, agent, client, reviewer, administrator and workload authority; task/input identifiers confer no privilege. |
| 01.03 | B | FR-01–FR-15 and SEC-01–SEC-14 remain binding; optional features cannot weaken mandatory guarantees. |
| 01.04 | B | Reproducible Compose provisioning, validated configuration, path readiness, recovery and authorized administration. |
| 01.05 | B | Hard security/protocol gates; numerical budgets provisional pending local calibration. |
| 02.01 | B | Gateway, Governance and Broker remain three independent core deployments. |
| 02.02 | B | Governance establishes constrained authority; Broker independently verifies before protected dispatch. |
| 02.03 | C | Authenticated internal HTTP/JSON and explicit durable lifecycle outcomes; external MCP extensions do not alter internal transport. |
| 02.04 | B | Separate protocol/security/business/trace identity; stable invocation and immutable bound intent; authorized lifecycle access. |
| 02.05 | B | Path-specific fail-safe gating, authoritative atomic transitions, required evidence and explicit uncertainty. |
| 03.01 | B | Responsibility-aligned modular applications; no extra deployment. |
| 03.02 | B | SDK-integrated protocol processing, operation handlers, no competing protocol parser. |
| 03.03 | B | Explicit module ownership and selective adapters; no generic privileged dispatch. |
| 03.04 | B | Committed PostgreSQL lifecycle responsibility and native hosted workers in Governance/Broker where needed; no Gateway durable execution worker by default. |
| 03.05 | B | Typed outcomes, bounded admission, atomic transitions, lifecycle-aware cancellation, safe retry eligibility and validated configuration. |
| 04.01 | B | Independent virtual MCP Gateway and Broker-owned upstream clients. |
| 04.02 | B | Modern 2026-07-28 target; conditional 2025-11-25 compatibility; version-specific explicit profiles and common enforcement. |
| 04.03 | B | Approved registry and mappings; no automatic capability expansion; context-aware discovery. |
| 04.04 | B | Bounded authorized platform-owned resources; prompts, dynamic templates and optional resource subscriptions outside selected V1. |
| 04.05 | B | Layered validation, bound intent, trusted routing, independent dispatch, result disclosure and effect/delivery distinction. |

No architectural conflict requiring predecessor revision is identified. Conditional interoperability remains an implementation risk; inability to qualify an accepted profile requires explicit change control, not silent substitution. All runtime services except host-native Ollama remain containerized. .NET 10, ASP.NET Core, official MCP C# SDK 2.x, Microsoft Agent Framework, Keycloak, OPA/application policies, PostgreSQL, Vault, Docker Compose, OpenTelemetry/Jaeger/Prometheus/Grafana, Serilog, xUnit, Testcontainers and Python scenario runner remain the fixed baseline. No new mandatory service, package mandate, queue, workflow engine or inference gateway is introduced. Single-host Docker is not HA; containment excludes compromised host, privileged administrator and kernel.

---

# ADR-04.06 — Transports, Sessions, Stateless/Stateful Behavior & Connection Management

**Status:** Accepted  
**Selected:** A — Stateless Streamable HTTP with Managed Connections and Bounded Legacy Compatibility  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 01–06, 08–13

## Context and problem

The Gateway and Broker terminate independent MCP boundaries. Transport connection state, protocol session state, security context and durable business state are different concerns. Reusing an HTTP connection cannot grant authorization; losing a connection cannot erase committed work or establish absence of an external effect. The accepted modern-first profile and controlled Docker workloads favor network-oriented SDK-native transport rather than subprocess bridging or persistent legacy sessions. Compatibility of the legacy revision must be demonstrated, not inferred from generic SDK support.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| **A — Stateless Streamable HTTP (accepted)** | SDK stateless server mode at client-facing and controlled upstream endpoints; managed HTTP connection reuse; bounded legacy compatibility | Smaller session attack surface; recovery independent of protocol session; legacy feature limitations | Low–medium; low expected state overhead; reuse transport safely | Low overhead; excellent fit |
| B — Hybrid Session-Aware Streamable HTTP | SDK hybrid mode for modern sessionless and legacy stateful peers | Broader legacy compatibility; session isolation, expiry and restart concerns | Medium; additional session state and tests | Medium overhead; excellent if legacy need demonstrated |
| C — Selective Upstream Transport Profiles | Stateless ingress, enrolled heterogeneous upstream HTTP/session/subprocess adapters | More transport and credential boundaries, failure and isolation cases | High; varying connection and subprocess costs | High overhead; excessive for controlled V1; stdio would require separate isolation justification |

Comparisons are qualitative, not measured results. In-memory transport is useful for focused tests but does not prove deployed network containment. Legacy HTTP+SSE and runtime stdio are not selected.

## Accepted decision

1. Use SDK-native **stateless Streamable HTTP** at the Gateway and controlled protected MCP servers, with Broker-owned upstream client contexts. Preserve authenticated internal HTTP/JSON. No persistent protocol session store or legacy SSE fallback is required. Runtime stdio subprocess transport is not selected; focused in-process testing remains permitted.
2. Independently qualify the primary `2026-07-28` and conditional `2025-11-25` profiles at each applicable boundary. Preserve revision-required initialization, request-scoped information, negotiation and error behavior. Do not silently enable unsupported revisions, hybrid/stateful mode or a new transport when qualification fails; record limitations and seek explicit revision if needed.
3. Use per-operation validated principal/delegation and applicable receiving-boundary authorization; protocol session identifiers, connection state, Host/Origin and routing metadata never establish authority. Preserve independent Broker verification for protected dispatch.
4. Reuse managed HTTP connections where appropriate. Reuse MCP client objects only when enrolled endpoint, protocol version/capabilities and applicable security context are compatible. Never share mutable credential-bearing state across incompatible request contexts; refresh or invalidate affected contexts according to credential lifetime, rotation, disablement and current applicability rules.
5. Bound connection establishment, request/response sizes, concurrent requests, dependency deadlines and disposal/idle lifecycle. Preserve ADR-03.05 cancellation and operation-specific retry semantics. No automatic non-idempotent replay due to transport reconnect, timeout or connection reuse.
6. Validate applicable HTTP Host/Origin, forwarded metadata provenance, browser/CORS restrictions and modern routing/parameter header consistency. Route only to enrolled destinations; constrain redirects and prevent caller-controlled destinations or credential forwarding. Exact TLS/certificate/network and identity mechanisms remain Domains 06, 09 and 11 decisions.
7. Do not advertise optional tool/resource change notifications, optional subscription streams or legacy persistent notification mechanisms initially. Required revision-specific transport behavior remains mandatory. Preserve accepted resource subscription exclusion; explicit catalog refresh, pagination and conservative contextual cache semantics apply. A cached listing never grants authority.
8. No protocol state may substitute for authoritative durable lifecycle state. Gateway restart or client disconnect does not implicitly cancel committed work; safe abort before handoff and post-dispatch uncertainty follow the accepted backend contracts.
9. Use validated application-owned transport settings and security readiness. Unsupported interactions fail safely; no generic upstream relay, session-based authorization or new session infrastructure is introduced.

### Logical transport view

```mermaid
flowchart LR
    A[Modern or qualified legacy client] --> G[Stateless Streamable HTTP Gateway]
    G -->|Authenticated HTTP JSON| C[Governance]
    C --> D[(Durable application state)]
    C -->|Authenticated HTTP JSON| B[Independent Broker]
    B --> P[Managed transport and compatible MCP client contexts]
    P --> M[Enrolled protected MCP server]
```

| State | Ownership and interpretation |
|---|---|
| HTTP connection/pool | Transport optimization, not authority |
| Legacy protocol information | Revision-correct SDK handling; no persistent session requirement in chosen profile |
| Security context | Validated identity, delegation and current applicable authority |
| Business lifecycle | Authoritative Governance/Broker state, durable where required |

Example: two callers may share an underlying connection pool but must not overwrite a shared mutable default authorization header or reuse another caller's credential-bearing context. Native .NET HTTP lifecycle management is a candidate; exact client factory, handler lifetime and pool limits are not selected.

## Rationale and consequences

A matches the controlled workload and explicit capability profile without adding legacy session complexity. B is justified only if a qualified legacy peer genuinely requires session features; C addresses heterogeneous upstream transports not needed in V1. A preserves independent boundaries and simplifies recovery while permitting ordinary HTTP reuse. Benefits are smaller state footprint, explicit per-operation checks, predictable lifecycle ownership and a reduced compatibility matrix. Risks include legacy-client limitations, SDK defaults/fallback, pooled credentials, stale discovery and transport overload. Mitigate through pinned configuration, effective-profile tests, context-safe client reuse, bounded budgets and actual reachability/security testing. No numeric throughput or resource claims are made.

| Follow-on ADR | Required consequence |
|---|---|
| 04.02–04.05 | Qualify revision/transport combinations; preserve approved catalog, cache isolation, argument/header consistency and results. |
| 04.07–04.08 | Polling and request-scoped continuations must not depend on open connections or legacy callbacks. |
| 05.03 | Demonstrate agent interoperability with the selected stateless profile. |
| 06.02–06.04 | Define per-request authentication, audience, delegation and trusted transport metadata. |
| 08.03–08.04 | Specify dispatch, deadlines, cancellation, concurrency and safe recovery. |
| 09.02 | Define credential acquisition/rotation and compatible client-context reuse. |
| 11.01–11.03 | Enforce listener/network exposure, TLS as applicable and isolation. |
| 12.01–12.02 | Measure transport, connection and upstream dependency behavior. |
| 13.03–13.05 | Test version restrictions, actual transport interoperability, security and fault/load behavior. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-04.06-01 | Modern Streamable HTTP client | Qualified protocol operations succeed. |
| V-04.06-02 | Legacy compatibility client | Supported operations work under selected stateless configuration; if not, qualification fails and limitation/change control recorded. |
| V-04.06-03 | Unsupported revision or transport | Specification-correct handling without unauthorized fallback. |
| V-04.06-04 | Legacy session identifier asserted as authority | No authentication or authorization bypass. |
| V-04.06-05 | Concurrent distinct credential contexts | No cross-context credential leakage. |
| V-04.06-06 | Inconsistent applicable routing headers | No incorrect protected routing. |
| V-04.06-07 | Unauthorized Host/Origin or untrusted forwarded metadata | Applicable safe rejection. |
| V-04.06-08 | Gateway restart during committed lifecycle | Business state safely recoverable independently of connection. |
| V-04.06-09 | Stalled upstream | Bounded processing; accurate failure or uncertainty. |
| V-04.06-10 | Reused connection after disablement/credential invalidation | No unauthorized new dispatch. |
| V-04.06-11 | Unsupported subscription or legacy SSE access | No unintended capability exposure. |
| V-04.06-12 | Replayed cursor or personalized cache context | No unauthorized catalog disclosure. |
| V-04.06-13 | Arbitrary redirect or destination | Approved route and credential recipient restrictions enforced. |
| V-04.06-14 | Concurrent transport load | Bounded resource use; measured transport overhead. |

---

# ADR-04.07 — Tasks Extension, Asynchronous Tool Operations & Lifecycle Management

**Status:** Accepted  
**Selected:** B — Bounded Modern MCP Tasks Integration with Durable Application Ownership  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 02–10, 12–13

## Context and problem

Approval and deferred execution can outlive the original MCP request. ADR-03.04 already accepts explicit handlers, PostgreSQL-backed durable responsibility and native hosted workers in owning applications. MCP Tasks is an external protocol representation, not a replacement execution engine, approval record, .NET Task or authorization artifact. Modern extension behavior and legacy experimental Tasks differ; interoperability must be qualified separately. A task handle must not imply successful execution or grant access to another principal's lifecycle.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Durable Backend Lifecycle without MCP Tasks | Ordinary submission/status tools or separately authorized interfaces; durable application processing | Smaller extension surface; explicit app-specific outcomes | Low–medium; extra status interactions | Low overhead; excellent fit; no native Tasks interoperability |
| **B — Bounded Native MCP Tasks (accepted)** | Modern extension for selected deferred operations; authoritative Governance/Broker lifecycle projection; ordinary compatibility path | Durable handoff, independent admission and task ownership remain mandatory; polling/cancellation mapping risks | Medium–high; bounded polling/mapping overhead | Medium; excellent if SDK qualified; no new service |
| C — End-to-End Tasks Federation | External task mapped to independently created upstream tasks, polling/recovery/cancellation across both MCP boundaries | Multiple uncertain creation/dispatch outcomes, divergent state and credential freshness risks | High; multiple polling and reconciliation paths | High overhead; disproportionate for V1 |

Qualitative comparison only. A remains a viable fallback through explicit decision revision, not silent implementation substitution.

## Accepted decision

1. Support the modern Tasks extension (`io.modelcontextprotocol/tasks` as identified during evaluation) for selected approved deferred governed operations, subject to pinned SDK/specification and interoperability qualification. Do not support experimental legacy Tasks. Do not require Tasks for ordinary bounded operations or select upstream Tasks federation in V1.
2. Gateway owns SDK wire handling and protocol task projection only. Governance owns approval and authoritative operation coordination; Broker owns independent verification, execution progression and observed outcomes. Use existing committed PostgreSQL lifecycle responsibility and native hosted workers where required. No independent Gateway workflow engine, in-memory authoritative task queue or duplicate source of execution truth.
3. Return a task handle only after applicable authorization to submit and authoritative durable handoff including recoverable task association. A started background task, generated identifier or in-memory enqueue is insufficient. Acceptance is not permission to dispatch and is not completion. Preserve mandatory evidence and atomic transition requirements.
4. Distinguish MCP request ID, protocol task ID, internal invocation, approval, execution, attempt and diagnostic identity. Task handles are locators, never bearer authority. Validate applicable identity, delegation, ownership and disclosure/operation permissions for each task access, update, cancellation or result retrieval.
5. Map authoritative lifecycle outcomes into the qualified extension's semantics. Preserve pending review, processing, denied, confirmed success/failure, uncertainty and result handling distinctions. Protocol task completion is not business success; a terminal tool-error result may be represented as completed under applicable extension semantics. Exact wire states and business state machine remain qualification/Domain 08 work.
6. Keep human approval independent of protocol task input. Only the authoritative eligible reviewer workflow can establish a bound approval. Task input, polling or client confirmation cannot grant privilege or substitute for fresh applicable authorization or Broker admission.
7. Use authorized polling for the initial Tasks profile; do not introduce optional task-status push notifications. Bound poll rate, concurrency, retention, expiration, result size and processing. Repeated reads never resubmit protected execution. Retention/expiry of a protocol handle does not erase required evidence or implicitly cancel authoritative operations.
8. Support authorized cooperative cancellation with authoritative lifecycle transitions. If cancellation wins before admission, prevent subsequent prohibited dispatch. If dispatch may have occurred, preserve actual effects or uncertainty; cancellation acknowledgment is not rollback. Client disconnect and request abort are distinct from business cancellation.
9. Provide explicitly defined ordinary non-Tasks lifecycle behavior where needed for qualified clients, including the bounded legacy profile. Use approved submission/status/result contracts or authorized management interfaces, not a fabricated standard Tasks response. Non-opted-in clients must not receive unexpected task handles. Exact endpoint/tool names and schemas remain open; successful submission must be distinguishable from successful execution.
10. Use official SDK extension hooks, with an application-owned adapter preferred for mapping durable authoritative lifecycles. Qualify low-level alternate-result/lifecycle handlers before adopting convenience background-task wrappers. Exact APIs/store integration are not accepted implementation choices. An SDK store alone does not resolve ownership, handoff, recovery, authorization or evidence. If qualification fails, revisit the decision explicitly rather than using an unsafe in-memory workaround.
11. Resolve representative operation-changing clarification before task creation and intent binding as specified by ADR-04.08. No arbitrary task-scoped interaction loop, approval-by-update or new upstream callback forwarding. Mandatory extension behavior must still be compliant; if a bounded profile cannot implement required semantics, do not claim or advertise unsupported conformance.

### Logical task lifecycle

```mermaid
sequenceDiagram
    participant A as MCP client
    participant G as Gateway Tasks adapter
    participant C as Governance
    participant H as Eligible reviewer
    participant B as Broker
    participant M as Protected MCP server
    A->>G: Qualified task-opted-in tool call
    G->>C: Complete intent and validated context
    C->>C: Evaluate eligibility and commit durable lifecycle association
    C-->>G: Durable acceptance
    G-->>A: Task handle
    A->>G: Authorized task lookup
    G->>C: Check lifecycle access
    C-->>G: Pending review
    G-->>A: Nonterminal task representation
    H->>C: Applicable bound review
    C->>B: Constrained execution request
    B->>B: Independent verification and admission
    B->>M: Approved upstream operation
    M-->>B: Observed result
    B-->>C: Governed outcome
    A->>G: Authorized task lookup
    G->>C: Check current result access
    C-->>G: Governed terminal outcome
    G-->>A: Qualified task result
```

Illustrative review path only; exact call directions, atomic handoff, required pre-dispatch evidence ordering, authority lifetime and state-machine implementation remain owned by later slices.

| Application condition | Required representation principle |
|---|---|
| Durably accepted / awaiting review | Nonterminal; not successful execution; no elicitation-based approval |
| Executing | Applicable working representation |
| Confirmed success | Validated authorized result |
| Governed rejection/business failure | Applicable terminal tool-error representation |
| Protocol failure | Applicable protocol/extension error |
| Cancellation requested | Cooperative request, not proof of stopped effects |
| Uncertain external outcome | Explicit uncertainty; no blind replay |
| Confirmed effect but invalid/withheld result | Preserve effect separately from result handling |

The evaluated modern profile includes task creation via applicable tool-call opt-in, `tasks/get`, `tasks/update` and `tasks/cancel`; exact method schemas, mandatory behavior and terminal mappings must be confirmed against the pinned extension. Polling overhead is approximately active polling tasks divided by interval seconds in the simple steady-state case; bursts/retries and dependency contention require measurement, not arbitrary binding numbers.

## Rationale and consequences

B adds directly relevant standards-based asynchronous MCP evidence while preserving authoritative execution ownership. A is simpler but application-specific; C introduces multi-boundary asynchronous reconciliation beyond the current scope. Benefits: recoverable deferred interaction, no long-lived approval connection, independently testable task access and explicit outcomes. Costs: task associations, protocol mapping, polling budgets, cancellation races and SDK/agent integration qualification. Mitigations: durable handoff before acknowledgment, separate identities, common governance gates, deterministic clients, approved result disclosure and explicit change control if SDK integration cannot satisfy the accepted architecture.

| Follow-on ADR | Required consequence |
|---|---|
| 04.02–04.06 | Explicit modern Tasks profile, eligible tool contracts, typed outcome mapping and stateless polling. |
| 04.08 | Bound clarification before task creation; no approval through input updates. |
| 05.03–05.05 | Qualify Agent Framework support or deterministic host-owned lifecycle adapter; model is not coordinator. |
| 06.03–06.04 | Current applicable identity/delegation for lifecycle access. |
| 07.01–07.05 | Authorized task access, eligibility and authority freshness. |
| 08.01–08.05 | Separate review, intent binding, admission, cancellation, retry/recovery and terminal effects. |
| 10.02–10.04 | Durable associations, ownership, atomicity, retention and recovery. |
| 12.01–12.04 | Correlate task, invocation, approval and attempt evidence with minimized payloads. |
| 13.03–13.05 | Extension conformance, access/race/restart tests and polling load. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-04.07-01 | Qualified modern Tasks opt-in | Selected deferred operation returns valid task representation. |
| V-04.07-02 | Task creation acknowledgment | Authoritative lifecycle and association already durable/retrievable. |
| V-04.07-03 | Gateway restart after creation | Authorized lookup recoverable within retention contract. |
| V-04.07-04 | Client does not opt in | Qualified ordinary contract; no unexpected task representation. |
| V-04.07-05 | Legacy experimental Tasks request | Unsupported interaction handled correctly. |
| V-04.07-06 | Another principal obtains task ID | No unauthorized status/result disclosure. |
| V-04.07-07 | Unauthorized update/cancellation | No prohibited mutation. |
| V-04.07-08 | Pending human review | No dispatch before valid applicable approval. |
| V-04.07-09 | Approval-like task input | Does not establish approval authority. |
| V-04.07-10 | Required persistence unavailable | No false durable-acceptance acknowledgment. |
| V-04.07-11 | Client disconnect after handoff | Durable lifecycle remains safe. |
| V-04.07-12 | Authorized cancellation wins before dispatch | No prohibited subsequent dispatch. |
| V-04.07-13 | Cancellation races with external effect | No false rollback or absence-of-effect assertion. |
| V-04.07-14 | Repeated task polling | No duplicate execution. |
| V-04.07-15 | Terminal business tool error | Correct distinction from protocol-level failure. |
| V-04.07-16 | Prohibited result data | No unauthorized disclosure. |
| V-04.07-17 | Expired delegation or disabled tool before dispatch | Current applicability and independent admission enforced. |
| V-04.07-18 | Task expiry/retention | Lifecycle, ownership and evidence obligations preserved. |
| V-04.07-19 | Excessive concurrent polling | Bounded resource use; no weakening of security. |
| V-04.07-20 | SDK and demonstration-agent integration | Selected lifecycle profile demonstrated; limitations explicitly recorded, not counted as passes. |

---

# ADR-04.08 — Multi-Round-Trip Requests, Sampling, Elicitation & Client-Originated Interactions

**Status:** Accepted  
**Selected:** B — Bounded Modern MRTR with Pre-Execution Elicitation and Explicit Interaction Boundaries  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 02–08, 10–13

## Context and problem

Modern MRTR permits a request to end with an input-required result and continue through a later client request, rather than requiring a legacy in-flight server callback. Additional input can clarify intended resources but must not become authority, mutate previously bound intent or create duplicate execution. Sampling and roots add inference and host-context surfaces unnecessary for our bounded product. The approved Tasks lifecycle can operate without general task-scoped input loops; human approval remains independent of elicitation.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Noninteractive Governed Operations | Complete arguments submitted through ordinary calls; agent clarifies before invocation; no optional MRTR/elicitation/sampling/roots | Smallest surface, no continuation replay; satisfies mandatory use cases | Low; lowest expected overhead | Low; excellent minimal V1 |
| **B — Bounded Modern MRTR (accepted)** | Selected Gateway-owned pre-execution form-style elicitation, bound continuation, shared validation/authorization | Explicit identity/intent binding and replay controls; extra interaction failure cases | Medium; additional bounded exchanges/state | Low–medium; excellent if qualified |
| C — Generalized Interactive MCP Mediation | Broader sampling, elicitation, callbacks and upstream interaction forwarding | Recursive inference, disclosure, cross-boundary state and confused-deputy risks | High; multiple interaction loops and lifecycle dependencies | High; disproportionate for V1 |

Qualitative comparison only. A is a valid simpler architecture if qualification of B proves disproportionate, subject to explicit ADR revision.

## Accepted decision

1. Support a bounded modern MRTR profile for selected approved **pre-execution non-sensitive clarification** using form-style elicitation. Use official SDK protocol handling. Preserve ordinary client-originated operations in the qualified modern and legacy profiles. No optional legacy stateful callbacks, sampling, roots, URL-mode elicitation, arbitrary upstream interaction forwarding or generalized interactive federation in V1.
2. Do not use an optional interaction to authorize an incomplete operation and later change it. Validate initial request and exposure before requesting information; collect only approved bounded input; resolve actual resource and complete immutable intent before applicable authorization/approval binding and task creation. Effect-changing later input requires new applicable governance and binding rather than silently transferring prior authority.
3. Treat returned continuation state and input as untrusted. Bind continuation to authenticated applicable user/client/agent and delegation context, original operation, approved contract revision, initial validated attributes, outstanding input identifiers, interaction phase, lifetime and scope. Revalidate current applicable context and authority at each continuation. A token/reference is not security proof or permission.
4. Ensure authoritative replay and concurrency control for continuation transitions; repeated or concurrent continuations must not create impermissible duplicate admission or execution. A fresh protocol request ID does not establish fresh business intent. Prefer authoritative server-side references or a bounded hybrid representation using existing durable state where necessary; token encoding, cryptography, exact persistence and atomicity mechanisms remain ADR-08.02 and Domain 10 decisions.
5. Set explicit interaction round, lifetime, outstanding input, payload, schema complexity, concurrency and dependency budgets. Terminate unsupported, expired, abandoned or over-budget interactions safely. Numeric settings require calibration under ADR-01.05 and ADR-03.05, not arbitrary release targets.
6. Collect only approved non-sensitive parameters and resource clarification. No passwords, tokens, Vault credentials, arbitrary network destinations, privileged filesystem paths or unrestricted administrative instructions as authority. Do not log unnecessary raw inputs. Validate response structure, identifiers, semantics, actual resource and applicable disclosure boundaries.
7. Elicitation is not human approval. Requester clarification or confirmation cannot establish reviewer eligibility or request-bound approval. Preserve separate authoritative review and independently verified execution admission. Client-supplied approval-like fields, model output and upstream text remain untrusted.
8. Resolve representative MRTR clarification before durable task creation; no task-scoped operation-changing interaction after protected dispatch in V1. Task input updates are restricted to explicitly qualified supported semantics and never approval. Respect mandatory extension behavior; do not advertise a feature profile that cannot be implemented correctly. Unsupported peer interaction receives a safe applicable outcome, not automatic callback relay or privileged fallback.
9. Do not enable MCP sampling or roots for V1; ordinary agent inference through host-native Ollama remains Domain 05 responsibility. Broker/Gateway do not acquire new inference-client or host filesystem capabilities. Unexpected upstream requests for elicitation, sampling or other unapproved interactions are safely rejected or resolved through the affected-operation contract, retaining any known/uncertain external effects.
10. Apply operation-specific identity, ownership and permission checks to continuation, task access/cancellation/update, result retrieval, resource reads and other supported client-originated operations. No generic client interaction engine or new service is required. Qualify exact SDK/client hooks and Agent Framework behavior independently of deterministic protocol tests.

### Clarification before governed execution

```mermaid
flowchart TD
    A[Initial supported tool request] --> V[Initial validation and eligible interaction]
    V --> Q{Additional approved input needed?}
    Q -->|Yes| R[Bound input-required response]
    R --> C[Client continuation]
    C --> K[Validate principal, state, input and replay constraints]
    K --> Q
    Q -->|No| I[Resolve complete immutable intent]
    I --> G[Contextual governance]
    G --> D{Eligible?}
    D -->|No| X[Safe governed rejection]
    D -->|Yes| T{Deferred lifecycle needed?}
    T -->|Yes| P[Durable task association and applicable independent review]
    T -->|No| B[Independent Broker verification]
    P --> B
    B --> M[Approved protected dispatch]
```

The diagram summarizes the selected interaction sequencing; it is not an authorization algorithm or final state machine. Required human approval, applicable freshness, pre-effect evidence and atomic consumption remain mandatory. No protected effect occurs merely because clarification succeeded.

### Continuation and context treatment

| Mechanism considered within B | Trade-off / disposition |
|---|---|
| Authoritative server-side reference | Preferred candidate; straightforward current-state and replay checks, requires lookup |
| Integrity-protected client-carried state | Integrity alone cannot prevent replay or establish authority; not selected as sole proof |
| Bounded hybrid reference | Candidate where justified; authoritative transition still needed |

Example: an eligible diagnostic tool needs a workload identifier. The Gateway requests selection among approved eligible choices, validates the response and resolves trusted resource attributes before binding the final operation. A substituted production identifier must not inherit staging permission. A response claiming `approved=true` cannot satisfy required review. Initial request, continuation, durable task and execution identities remain distinct where applicable. Exact example names and fields are illustrative.

The evaluated modern interaction model uses input-required results, `inputResponses` and opaque `requestState`; the exact wire representation and supported elicitation schema must be verified against the pinned revision. No competing protocol parser or legacy callback implementation is introduced.

## Rationale and consequences

B provides bounded representative modern protocol interaction evidence without enabling generalized server-driven inference or arbitrary input collection. A is simpler and satisfies mandatory governance use cases; C is unnecessary and expands the trust surface. Benefits: request-scoped interaction compatible with stateless HTTP; deterministic clarification before authority; meaningful replay and confused-deputy tests. Costs: state binding, round budgets, client interoperability, input validation and concurrency races. Mitigate through approved interaction definitions, authoritative progression, common security handlers, minimized data, deterministic tests and explicit qualification gates. No additional deployment or state service is required.

| Follow-on ADR | Required consequence |
|---|---|
| 04.02–04.05 | Explicit modern capability profile, approved interactive tools, contextual disclosure, complete intent binding. |
| 04.06–04.07 | Stateless request continuation; clarify before task handoff; no legacy callback dependency. |
| 05.01–05.06 | Qualify client-owned input interaction and guardrails; agent cannot establish authority. |
| 06.03–06.04 | Validate identity/delegation across continuations. |
| 07.01–07.05 | Policy receives complete trusted resource/operation attributes. |
| 08.01–08.02 | Separate eligible approval; exact final intent and continuation integrity contracts. |
| 08.04 | Replay, atomic continuation and admission race handling. |
| 10.02–10.03 | Authoritative continuation associations and transitions; no new service. |
| 11.02–11.04 | No alternate protected resource or host Ollama access. |
| 12.04 | Correlated minimized interaction evidence. |
| 13.03–13.04 | Protocol conformance, tampering, replay and malicious-content tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-04.08-01 | Supported modern MRTR | Applicable protocol-correct continuation. |
| V-04.08-02 | Client lacks requested interaction support | Safe supported outcome; no unauthorized fallback. |
| V-04.08-03 | Missing required continuation state | No invalid progression. |
| V-04.08-04 | Modified continuation state | Invalid continuation rejected. |
| V-04.08-05 | Different principal reuses reference | No unauthorized continuation. |
| V-04.08-06 | Expired interaction or delegation | No unauthorized progression. |
| V-04.08-07 | Substituted outstanding input identifier | No incorrect transition. |
| V-04.08-08 | Continuation changes target | Complete intent appropriately revalidated/governed; no inherited authority. |
| V-04.08-09 | Elicitation asserts reviewer authority | Does not satisfy approval. |
| V-04.08-10 | Concurrent/repeated continuation | No impermissible duplicate execution. |
| V-04.08-11 | Round/payload budget exceeded | Bounded safe termination. |
| V-04.08-12 | Unsupported sampling | No unauthorized inference invocation. |
| V-04.08-13 | Unsupported roots | No host filesystem information exposure. |
| V-04.08-14 | Unapproved upstream interaction | No automatic forwarding or privileged bypass. |
| V-04.08-15 | Elicitation attempts prohibited credential collection | Prevented or rejected; no prohibited disclosure. |
| V-04.08-16 | Unsupported legacy callback | Protocol-correct handling. |
| V-04.08-17 | Client disconnects during clarification | No unintended dispatch. |
| V-04.08-18 | MRTR followed by durable task | Complete intent before applicable authorization and handoff. |
| V-04.08-19 | Malicious input influences model | Subsequent operation remains independently governed. |
| V-04.08-20 | Deterministic client and demonstration-agent interoperability | Selected interaction profile qualified; failures/limitations disclosed. |

---

# Domain 04 — Completion and combined architecture

## Combined accepted profile

```mermaid
flowchart TD
    A[Agent or deterministic MCP client] --> G[Stateless virtual MCP Gateway]
    A <--> O[Host-native Ollama: agent only]
    G --> D[Discovery and bounded resources]
    G --> I[Invocation and bounded MRTR]
    G --> T[Tasks protocol projection]
    D --> C[Governance Service]
    I --> C
    T <--> C
    C --> R[Approved registry and policy]
    C --> H[Independent eligible human review]
    C --> P[(Authoritative durable lifecycle)]
    P --> W[Owning hosted processing]
    W --> B[Independent Broker verification]
    C --> B
    B --> M[Managed upstream MCP clients]
    M --> S[Protected MCP servers]
    B --> E[Validated outcome and evidence]
    E --> C
```

Logical responsibility view only, not concrete network, transaction or call-order specification. All protected dispatch paths include applicable authority, atomic admission, scoped credentials and required pre-effect evidence. Governance/Broker remain authoritative; Gateway does not own durable execution. Ollama is used by the agent, not the deterministic protocol test client.

| Feature | Current accepted target profile |
|---|---|
| Protocol | 2026-07-28 primary; 2025-11-25 conditional bounded compatibility; independently qualified boundaries |
| Transport | Stateless Streamable HTTP; managed connections; no runtime stdio or legacy SSE fallback |
| Tools | Curated registry, governed discovery, layered invocation and validated results |
| Resources | Bounded platform-owned authorized read-only context |
| Prompts / dynamic resource templates | Not selected in V1 |
| Optional notifications/subscriptions | Not advertised initially; required revision behavior preserved |
| Tasks | Modern extension for selected deferred operations, application-owned durable lifecycle, authorized polling; ordinary compatibility paths |
| MRTR | Selected modern non-sensitive pre-execution form-style elicitation |
| Sampling / roots / URL elicitation | Not selected in V1 |
| Legacy experimental Tasks / callbacks | Not selected |
| Upstream interaction or Tasks federation | Not selected; no arbitrary forwarding |

## Security invariant traceability

| Invariant | Preservation |
|---|---|
| INV-01 | Protocol metadata, task inputs and elicitation cannot grant authority. |
| INV-02 | Applicable identity/delegation independently validated across requests, continuations and lifecycle access. |
| INV-03 | Scoped client reuse, disclosure, operation and interaction limits preserve least privilege. |
| INV-04 | Unsupported revisions, transports, methods and extensions cannot fall through. |
| INV-05 | Cached catalog and protocol capability negotiation grant no invocation permission. |
| INV-06 | Final complete intent, eligible review and bounded applicability remain bound. |
| INV-07 | Immediate, deferred and clarified operations share independent Broker verification. |
| INV-08 | No arbitrary upstream address, callback, filesystem or inference bypass. |
| INV-09 | Broker-controlled credentials remain scoped to intended recipients and contexts. |
| INV-10 | Reconnect, cancellation, task completion and result failure preserve evidence-based uncertainty and retry safety. |
| INV-11 | Correlated task/continuation/operation evidence minimized; no unnecessary tokens or payloads. |
| INV-12 | Qualified revision/transport/extension behavior and effective advertisements tested. |
| INV-13 | Deterministic clients independently test conformance, tampering, replay and failure. |
| INV-14 | Explicit host trust limitation; no claim that Docker or HTTP statelessness alone proves containment. |

## Qualification and implementation boundaries

- Pin official SDK 2.x, protocol revisions, extension revisions and Agent Framework package versions; verify exact transport configuration and effective fallback restrictions. Prior technical references are preserved, not freshly revalidated during this merge.
- Demonstrate modern and conditional legacy tool/resource compatibility. Qualify Tasks opt-in, mandatory lifecycle methods and terminal mapping; verify MRTR wire semantics, input schemas and client handling. Do not advertise unsupported optional or required behavior. No generic protocol compatibility layer is mandated.
- Demonstrate durable task association and continuation ownership using official SDK hooks without Gateway-owned execution. The preferred low-level adapter and server-side/hybrid continuation reference are directions to qualify, not fixed API/cryptographic/database designs.
- Qualify deterministic clients independently of LLM behavior. Demonstration-agent integration may need a host-owned deterministic adapter; Domain 05 selects the mechanism. If native extension qualification fails, explicitly revisit the selected ADR; do not silently claim success or drop a mandatory use case.
- Exact ordinary compatibility lifecycle interface, numerical budgets, retention, cancellation and recovery algorithms, SDK integration APIs, TLS and credential mechanisms remain open. No new infrastructure or library selected. No tests, compatibility spikes or benchmarks have been executed for this consolidation.

## Remaining decision ownership

| Domain / slice | Still open |
|---|---|
| 05.01–05.06 | Agent topology, local model, tool selection, memory/context, workflow and behavioral security |
| 06.01–06.04 | Identity, authentication, delegation, token validation and audiences |
| 07.01–07.05 | Contextual authorization, PDP/PEP, policy revisions, registry trust and risk |
| 08.01–08.05 | Approval, canonical intent, authority representation, dispatch, idempotency, cancellation/recovery, evidence and outcomes |
| 09.01–09.02 | Vault integration, credential scope, acquisition and rotation |
| 10.01–10.04 | Data ownership, schemas, transactions, continuation/task retention and recovery |
| 11.01–11.04 | Compose packaging, actual network/transport security and host access |
| 12.01–12.05 | Telemetry, logs, audit contracts and dashboards |
| 13.01–13.05 | Test strategy, fixtures, conformance, adversarial/fault scenarios and calibrated performance evidence |

## Final status

All eight Domain 04 slices are accepted: B/B/B/B/B/A/B/B. This is the current completion record; the original batch-status tables above remain historical. Domains 01, 02, 03 and 04 are complete. ADR-000 retains its Proposed source status; fixed constraints and all fourteen invariants remain binding. 23/63 decisions accepted; 40 remain open. No previously accepted ADR is changed by this consolidation.

## Consolidation verification

- Original `ADR-04-domain-mcp-integration-gateway-protocol-lifecycle.md` copied byte-for-byte; SHA-256: `27d985c055fb4851e5b349db4711786837f73fd53d7960137a906fc21b4dcc2a`.
- Original `ADR-04-domain-mcp-integration-capabilities-invocation.md` copied byte-for-byte; SHA-256: `892cc613545e9095184b41ff0c7120d9ba7bc34751e84d767ee65315d7e9dac7`.
- All eight independent decision headings present exactly once.
- Validation requirement rows: 127 unique (V-04.01: 12, V-04.02: 19, V-04.03: 12, V-04.04: 10, V-04.05: 20, V-04.06: 14, V-04.07: 20, V-04.08: 20).
- Original batch records remain unchanged; Markdown fence balance checked. These are document integrity checks, not implementation validation.
