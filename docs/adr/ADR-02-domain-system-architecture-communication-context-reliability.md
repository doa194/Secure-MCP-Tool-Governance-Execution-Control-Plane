# ADR-02 — System Architecture & Component Contracts (Batch 02.03–02.05)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Domain:** 02 — System Architecture & Component Contracts  
> **Included decisions:** ADR-02.03, ADR-02.04, ADR-02.05  
> **Status:** **Accepted** — project owner explicitly selected C, B, B respectively  
> **Decision date:** 2026-11-24  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (2026-11-22; source status: Proposed)  
> **Supersedes:** None  
> **Implementation status:** Architectural decisions only; implementation and validation not completed  
> **Domain 02 status:** All five slice decisions accepted

## 0. Decision summary and compatibility review

| Slice | Accepted option | Decision |
|---|---|---|
| ADR-02.03 | **C — Hybrid Request–Response Communication with Lifecycle-Oriented Contracts** | Use authenticated, versioned internal HTTP/JSON contracts with bounded immediate interactions and explicit lifecycle-oriented outcomes for operations that outlive a connection. |
| ADR-02.04 | **B — Layered Request Identity with Explicit Trusted Context** | Separate security identity, business operation identity and observability identity; propagate only relevant, verifiable context and preserve immutable intent, lifecycle ownership and durable correlation. |
| ADR-02.05 | **B — Dependency-Aware Fail-Safe Architecture with Risk-Tiered Consistency** | Apply path-specific dependency gating, fail-safe authority verification, authoritative security-critical transitions, explicit uncertainty and controlled degradation. |

The project owner's selection matches the recommended options without modifications. **No unresolved architectural conflict with previously accepted decisions was identified.** The choices are complementary: HTTP transports do not determine workflow durability; identifiers do not confer authority; and dependency-aware availability does not relax security invariants. Concrete cross-domain implementation contracts remain open, as enumerated below. Consolidation does not merge the three decision identities.

### 0.1 Source documents and accepted predecessors

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000, fixed constraints, INV-01–INV-14, domain index and decision discipline.
- `ADR-01-domain-product-scope-requirements.md` — accepted ADR-01.01–01.03.
- `ADR-01-domain-operational-model-quality-attributes.md` — accepted ADR-01.04–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` — accepted ADR-02.01–02.02.

| Prior slice | Accepted option | Binding consequence |
|---|---|---|
| 01.01 | B — Bounded Governance Product with Representative Workflows | Curated capabilities, single demonstration agent plus deterministic MCP test client, UC-01–UC-08. |
| 01.02 | B — Explicit Human, Agent, Client and Workload Identity Model | Preserve distinct requester, agent, client, reviewer, administrator, operator, gateway, broker and target responsibilities. |
| 01.03 | B — Risk-Driven Functional Capability Baseline | Preserve FR-01–FR-15 and SEC-01–SEC-14; optional protocol features remain open. |
| 01.04 | B — Declarative, Reproducible Local Operations with Controlled Administrative Workflows | Reproducible provisioning, startup/operational/security readiness, safe recovery and explicit destructive reset. |
| 01.05 | B — Risk-Tiered Quality Attributes with Security Gates and Measurable Local SLOs | Security/protocol correctness are hard gates; numeric targets remain provisional pending calibration. |
| 02.01 | B — Hybrid Trust-Boundary-Aligned Deployment | Three distinct application deployments: MCP Gateway, consolidated Governance Service, Secure Execution Broker. |
| 02.02 | B — Explicit Governance Authority with Independent Execution Enforcement | Governance establishes constrained authority; broker independently verifies it before privileged dispatch. |

### 0.2 Fixed environment and invariants

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native local Ollama; Keycloak; OPA + application policies; PostgreSQL; HashiCorp Vault; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana; Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. Every runtime service and representative workload except Ollama is containerized. Host development/test tooling is permitted. No cloud, Kubernetes, general model gateway or semantic-quality monitoring. Additional runtime infrastructure requires explicit ADR justification. One local host is not a high-availability cluster.

All ADR-000 invariants remain binding:

| ID | Preserved guarantee |
|---|---|
| INV-01 | No model-derived authority |
| INV-02 | Authenticated principal and applicable delegated context |
| INV-03 | Least privilege across applicable constraints |
| INV-04 | Deny by default; no privileged fallthrough |
| INV-05 | Discovery is not invocation authorization |
| INV-06 | Request-bound, bounded human approval |
| INV-07 | Independent broker-side authority verification |
| INV-08 | Bypass resistance within defined threat boundary |
| INV-09 | Downstream credential separation and intended audience |
| INV-10 | Explicit uncertain outcomes and safe retry semantics |
| INV-11 | Correlated, minimized security evidence |
| INV-12 | Supported/negotiated MCP protocol correctness |
| INV-13 | Independent deterministic security validation |
| INV-14 | Explicit local host trust boundary |

The project does not claim containment of a compromised host, privileged administrator or kernel. Docker networking alone does not prove bypass resistance. ADR-000 retains its original Proposed status; this record does not silently amend it or earlier accepted ADRs.

---

# ADR-02.03 — Component Communication, Internal APIs & Contract Versioning

**Status:** Accepted  
**Selected:** Option C — Hybrid Request–Response Communication with Lifecycle-Oriented Contracts  
**Date / owner:** 2026-11-24 / Project owner  
**Affected domains:** 02–04, 06–08, 10–13

## Context and problem

Three independently deployed applications require explicit communication contracts for capability discovery, authorization, approval, constrained execution authority, execution results, status and errors. Client-facing and protected-server MCP semantics are distinct from internal application communication. Long-running approval or execution cannot safely depend on indefinitely open network connections. Communication must be authenticated, bounded and independently validated without introducing unnecessary infrastructure or coupling.

## Alternatives considered

| Option | Design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Synchronous HTTP/JSON | Typed HTTP APIs; operations normally complete within the initiating request | Clear contracts; synchronous availability coupling and poor fit for long-lived review | Low complexity; human-readable payloads; bounded operations efficient | Low overhead; excellent Compose fit but limited lifecycle flexibility |
| B — gRPC | Protobuf schema-first RPC, generated clients, deadlines and optional streaming | Strong typing; still requires caller/authority validation and durable state for long operations | Medium complexity, efficient binary encoding; arbitrary MCP JSON arguments require representation | HTTP/2 tooling/configuration; very good local fit, unproven need |
| **C — Hybrid HTTP/lifecycle (accepted)** | Authenticated HTTP/JSON with immediate and lifecycle-oriented contracts | Explicit pending/terminal/uncertain outcomes; supports durable operations, independent verification and controlled recovery | Moderate contract complexity; bounded ordinary path; extra status interactions possible | Low–medium overhead; excellent local fit, no new messaging service required |
| D — Event-driven backbone | Asynchronous commands/events through a message broker | Temporal decoupling; delayed authority, replay, delivery and message trust need controls | High implementation complexity and coordination; can absorb bursts | Extra service/resource/operational burden; disproportionate for V1 |

All comparisons are qualitative expectations, not measurements. Transport choice alone does not establish security, reliability or durability.

## Accepted decision

1. Use **authenticated HTTP/JSON as the default transport for custom internal application-to-application APIs**. MCP remains the protocol at supported client-facing and upstream MCP boundaries. Existing infrastructure uses its appropriate interfaces (Keycloak, OPA, Vault, PostgreSQL); this decision does not replace them with custom HTTP APIs.
2. Separate bounded immediate request–response operations (eligibility, lookups, policy coordination, status retrieval, short execution interactions) from lifecycle-oriented operations (human review, longer execution, interrupted processing, result retrieval and recovery).
3. Design lifecycle contracts that can represent pending review, acceptance for processing, rejection, confirmed result, failure and uncertainty as applicable. A network acknowledgment is not proof of protected execution or completion. A lifecycle may outlive an HTTP connection; the mechanism for progressing it remains open.
4. Preserve independent workload authentication and applicable operation authorization at receiving boundaries. Private Docker networking is not proof of caller identity; authenticated service identity is not sufficient execution authority.
5. Define explicit typed request/response DTOs rather than exposing private domain entities. Validate required fields, supported outcomes, argument shapes and relevant semantics; bound payloads, processing and error exposure.
6. Components own their published interfaces and compatibility obligations. No caller manipulates another component's private state as a substitute for a legitimate contract. Exact database ownership and allowed direct infrastructure dependencies remain open.
7. Use lightweight major-version-based internal contracts, compatible additions where safe, coordinated breaking changes and compatibility tests. Unknown authorization outcomes, unsupported mandatory constraints and incompatible security contracts must fail safely rather than silently allow.
8. Propagate only information necessary for the receiving operation. Do not distribute downstream privileged secrets, raw tokens unnecessarily, or arbitrary model prompts as internal context. Preserve ADR-02.04 identity and ADR-02.05 failure guarantees.
9. No new message broker or workflow engine is mandated. This choice does not establish the exact endpoint inventory, individual call direction, background processing, callbacks versus polling, durable queue implementation or external MCP Tasks support.

### Interface ownership

| Owner | Logical interface responsibilities |
|---|---|
| MCP Gateway | Supported client-facing MCP lifecycle, discovery, invocation and protocol response mapping |
| Governance Service | Capability eligibility, policy and risk coordination, approval coordination, administration and constrained authority establishment |
| Secure Execution Broker | Execution submission, independent verification, privileged dispatch, outcome/status reporting |
| Keycloak | Identity and token interfaces |
| OPA | Policy evaluation interface |
| Vault | Authorized credential acquisition interface |
| Protected MCP servers | Enrolled upstream MCP capabilities |

### Illustrative communication model

```mermaid
flowchart TD
    A[Agent / MCP client] -->|MCP| G[MCP Gateway]
    G -->|Authenticated HTTP JSON| C[Governance Service]
    C --> D{Governance outcome}
    D -->|Deny| R[Governed rejection]
    D -->|Review needed| P[Pending governed lifecycle]
    D -->|Eligible authority| E[Constrained execution request]
    P -->|Eligible review and valid authority| E
    E -->|Authenticated HTTP JSON| B[Execution Broker]
    B --> V{Independent verification}
    V -->|Invalid| R
    V -->|Valid| M[Protected MCP server]
    M --> L[Execution outcome and lifecycle contract]
```

Illustrative direction and sequencing only. External MCP response mapping, review delivery and verification interactions remain open. A pending outcome does not commit to HTTP 202, polling, or an MCP extension.

### Illustrative internal contract (not normative wire schema)

```http
POST /internal/v1/executions
Content-Type: application/json
```

```json
{
  "requestId": "req-001",
  "toolId": "workload.restart",
  "resourceId": "staging-service-a",
  "arguments": { "gracePeriodSeconds": 10 },
  "authorityReference": "authz-001"
}
```

The reference is not proof of authority. The recipient must independently establish validity and request binding. No endpoint, field name, identifier encoding or credential mechanism is finalized by this example.

### Versioning policy

| Change | Compatibility treatment |
|---|---|
| Optional informational field addition | Normally compatible if semantics preserved |
| Removal of required request field | Explicit compatibility assessment; breaking changes require new major contract |
| Changed meaning of authorization outcome | Breaking change |
| New mandatory security constraint | Coordinated compatibility review; old callers cannot bypass constraint |
| Changed identity or execution authority semantics | Explicit version change and coordinated rollout |
| Unknown authorization outcome or unsupported required field | Safe rejection; no implicit allow |

Illustrative major-version routes: `/internal/v1/governance/...`, `/internal/v1/executions/...`, `/internal/v1/approvals/...`. No complex negotiation platform or indefinite simultaneous major-version support is required for one coherent local product. Contract versioning is separate from MCP protocol negotiation and policy revisioning.

## Rationale and consequences

Option C preserves the simple internal HTTP approach while supporting the actual time-spanning business lifecycle. Unlike A, it does not impose one blocking connection for human review or interrupted execution. B provides useful typed RPC features but no demonstrated need for specialized transport; D adds infrastructure, delayed-message authority and delivery complexity beyond bounded V1. C fits the accepted deployment split, independent broker verification and local resource constraints.

**Benefits:** straightforward ASP.NET Core integration; explicit interfaces; bounded calls; lifecycle flexibility; compatibility testing; no required additional infrastructure.

**Costs/risks:** lifecycle contracts require stable identity and ownership; HTTP call chains still have partial failure and availability coupling; semantic version drift may weaken security; extra status interactions add load.

**Mitigations:** explicit contract ownership and safe incompatibility behavior; ADR-02.04 identity model; ADR-02.05 deadline/failure rules; deterministic integration tests; measured overhead.

| Downstream ADR | Consequence, mechanism remains open |
|---|---|
| 02.04–02.05 | Verifiable context, stable identities, bounded calls and safe outcomes |
| 03.02–03.05 | Concrete endpoints, typed clients, DTOs, middleware, orchestration, errors and resilience |
| 04.01–04.08 | MCP mapping, negotiation, transports and optional lifecycle capabilities |
| 06.02–06.04 | Workload identity, audience and delegation transport |
| 07.02–07.03 | Policy evaluation and verification communication edges |
| 08.01–08.05 | Review, authority, dispatch, status and recovery implementation |
| 10.01–10.03 | Durable lifecycle and state ownership |
| 11.02 | Actual allowed network edges and transport protection |
| 12.01 | Intercomponent spans and latency measurement |
| 13.02–13.03 | Contract compatibility and MCP interoperability tests |

## Validation requirements

| ID | Scenario | Required evidence / pass condition |
|---|---|---|
| V-02.03-01 | Unauthenticated internal request | Rejected without privileged effects |
| V-02.03-02 | Authenticated but unauthorized caller | Independent rejection; no privileged dispatch |
| V-02.03-03 | Invalid/incompatible contract, unknown decision or unsupported required constraint | Explicit safe error; no privileged fallthrough |
| V-02.03-04 | Pending approval outlives original connection | Lifecycle preserved without implicit authorization |
| V-02.03-05 | Downstream timeout | Accurate failure or uncertainty classification |
| V-02.03-06 | Compatible evolution and coordinated breaking change | Supported callers work; incompatible security contracts safely rejected |
| V-02.03-07 | Cross-service performance measurement | Communication overhead separated from upstream tool, review and inference processing |

---

# ADR-02.04 — Request Identity, Correlation, Context Propagation & Ownership

**Status:** Accepted  
**Selected:** Option B — Layered Request Identity with Explicit Trusted Context  
**Date / owner:** 2026-11-24 / Project owner  
**Affected domains:** 02–08, 10, 12–13

## Context and problem

A human task can generate multiple independently governed MCP invocations, each with different intent, risk, approval and execution status. An invocation can span multiple service calls, decisions, dispatch attempts, restarts and traces. A single correlation ID does not adequately express these relationships. Client-supplied roles, identifiers or trace metadata cannot establish authority. The architecture must preserve validated principal/delegation context, immutable operation intent and access control over lifecycle records.

## Alternatives considered

| Option | Design | Security and reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Minimal request context | Shared correlation identifier plus required credentials and operation data; separate local records as needed | Can comply with invariants if supplemented, but weaker explicit lifecycle/ownership model | Low initial cost; complex reconstruction as flows grow | Low overhead; excellent local footprint, moderate project fit |
| **B — Layered identity (accepted)** | Distinct business, security and tracing identities; explicit provenance and lifecycle relationships | Strong ownership and request-binding fit; durable correlation across restart and separate traces | Moderate modeling/validation overhead; no mandatory central lookup | Low–medium overhead; excellent Compose fit |
| C — Centralized durable context | Trusted context module/store, primarily reference-based lookups | Central consistency; lookup outage and mutable-reference risks; still requires broker verification | Medium–high complexity; added runtime lookups | Can use existing governance/PostgreSQL, but stronger coupling than needed |

All options must meet independent verification and approval integrity. None treats correlation as authority. Option B can still use selected durable lookups; it does not prohibit centralized storage of particular records.

## Accepted decision

1. Separate **security identity** (who), **business operation identity** (which operation and lifecycle records), and **observability identity** (which processing activity). Relate them explicitly but never treat them as interchangeable.
2. Establish a stable internal invocation identity for each independently governed operation. MCP protocol request IDs are separate and must not serve as globally unique durable governance identifiers. The exact MCP mapping remains a Domain 04 decision.
3. Support explicit logical references for optional parent agent tasks, governance decisions, approvals, execution lifecycles and individual dispatch attempts. Not every invocation requires review or reaches execution; decisions/attempts may be multiple. Do not require a new table, deployment or field in every message for each concept.
4. Propagate relevant trusted principal and delegation context with established provenance, operation intent and applicable governance/execution references. A JSON field, identifier, unverified role assertion or workload identity alone never establishes execution authority.
5. Distinguish immutable bound intent from mutable lifecycle state. Changes to bound tool, target, arguments, initiating authority or constraints require new intent and applicable governance; existing approval/authority cannot silently transfer. Freshness and changing effective permission remain subject to ADR-02.05 and later identity/policy/authority ADRs.
6. Receiving services validate applicable context provenance and authority at their trust boundaries; broker independently verifies the exact operation against applicable constrained authority before dispatch.
7. Enforce authorization for lifecycle access and actions (read results, cancel, approve, submit execution, administer) independently of identifier possession. Distinguish logical record ownership from access privileges; approver/administrator authority is not implicit requester authority.
8. Use OpenTelemetry-compatible W3C Trace Context for internal HTTP tracing. Trace IDs, span IDs, baggage and parent task references are diagnostic, not authority. Treat externally supplied trace/correlation information as untrusted for security purposes; minimize propagated sensitive data.
9. Preserve stable invocation/lifecycle references across multiple traces and supported restarts. Mandatory audit reconstruction cannot rely solely on sampled, delayed or missing traces.
10. No additional request-context service is required. Exact identifier format, DTO schema, cryptographic representation, canonicalization, persistence schema, span attributes and propagation allowlists remain open.

### Logical identity and ownership model

| Identity | Logical owner | Purpose |
|---|---|---|
| Task ID (optional) | Agent application / initiating client | Group related activity; informational unless independently established |
| Invocation ID | Governance entry boundary, normally Gateway | One independently governed operation |
| Decision ID | Governance Service | Specific governance decision, including later revalidation decisions |
| Approval ID | Governance approval function | Human review lifecycle when required |
| Execution ID | Execution lifecycle owner; generation/persistence refined in Domain 08 | Stable protected execution lifecycle |
| Attempt ID | Secure Execution Broker | Individual dispatch attempt |
| MCP protocol request ID | Applicable MCP protocol endpoint/exchange | Protocol-level request/response correlation |
| Trace / Span ID | Tracing instrumentation | Diagnostic processing correlation |

```mermaid
flowchart TD
    T[Optional agent task] --> I1[Invocation A]
    T --> I2[Invocation B]
    T --> I3[Invocation C]
    I1 --> D1[Decision: allow]
    I2 --> D2[Decision: deny]
    I3 --> D3[Decision: review required]
    D3 --> P[Approval]
    P --> D4[Applicable revalidation]
    D1 --> E1[Execution A]
    D4 --> E2[Execution C]
    E1 --> A1[Dispatch attempt]
    E2 --> A2[Dispatch attempt]
    I3 -.-> TR1[Initial trace]
    P -.-> TR2[Review trace]
    E2 -.-> TR3[Execution trace]
```

Relationships are illustrative, not a database cardinality or lifecycle state-machine specification. Revalidation does not imply every policy revision invalidates every prior decision; validity rules are defined later.

### Context categories and trust

| Context | Examples | Trust requirement |
|---|---|---|
| Principal | Human, agent, MCP client, calling workload references | Validated security identity |
| Delegation | On-behalf-of relationship, authority constraints | Independently established and applicable |
| Operation | Tool, target, resource, arguments | Untrusted until validated and bound |
| Governance | Decision, approval, risk, policy/capability revisions | Trusted only with established provenance and validity |
| Execution | Authority and lifecycle references | Broker independently verifies applicable authority |
| Observability | Trace/span/correlation references | Diagnostic only |
| Agent task | Parent task/session/workflow reference | Informational; no authority by itself |

Illustrative context envelope, not a final DTO, JWT, signed artifact or database schema:

```json
{
  "requestIdentity": {"invocationId":"inv-2003","parentTaskId":"task-1001"},
  "principalContext": {
    "userReference":"user-123", "agentReference":"agent-demo",
    "clientReference":"mcp-client-demo", "delegationReference":"delegation-001"
  },
  "operationContext": {
    "toolReference":"workload.restart", "resourceReference":"staging-service-a",
    "arguments":{"gracePeriodSeconds":10}
  },
  "governanceContext": {
    "decisionReference":"dec-3001", "approvalReference":"apr-4001",
    "policyRevision":"policy-42"
  },
  "executionContext":{"authorityReference":"authz-7001"}
}
```

### Immutable intent versus mutable lifecycle

| Bound intent | Controlled lifecycle state |
|---|---|
| Requested operation, selected target, bound arguments, initiating principal/delegation references and request constraints | Decisions/revalidation, review status, execution status, attempt history and observed outcome evidence |

Example: approval to restart `staging-service-a` cannot be reused to restart `production-service-a`. A different target or modified bound arguments require new intent and the appropriate governance process. Canonical intent representation, digest/signature and single-use mechanisms remain ADR-08.02 decisions.

### Illustrative trusted context flow

```mermaid
sequenceDiagram
    participant A as Agent / client
    participant G as Gateway
    participant C as Governance
    participant B as Broker
    participant M as Protected MCP
    A->>G: MCP request and applicable credentials
    Note over G: Validate incoming identity and request
    G->>C: Invocation identity, intent, verifiable context
    Note over C: Validate context and establish applicable authority
    C->>B: Bound intent and constrained authority
    Note over B: Authenticate caller and independently verify authority
    B->>M: Protected invocation
    M-->>B: Observed result
    B-->>C: Correlated execution outcome
    C-->>G: Governed outcome
    G-->>A: Protocol-correct response
```

No-approval path shown for clarity. Exact call direction, token flows, authority encoding, audit ordering and MCP response patterns remain open.

### Trace correlation and lifecycle ownership

A W3C `traceparent` header propagates diagnostic context on internal HTTP calls. One invocation can span an initial authorization trace, later approval trace, execution trace and result retrieval trace. A stable invocation reference links durable audit records across those traces; no permanently open trace is necessary. Trace metadata cannot authorize any action. The telemetry design in Domain 12 defines span links, naming, sampling and minimized fields.

Knowing an invocation ID does not entitle another requester to view sensitive results, cancel, approve, resubmit or modify that invocation. Each operation enforces applicable access rules. This requirement addresses object-level authorization independently of identifier entropy.

## Rationale and consequences

B best supports the accepted multi-principal model and independent broker verification while permitting durable lifecycle reconstruction. A is too narrow for multi-operation tasks and approval spanning time. C centralizes lookup unnecessarily; useful selected lookups remain available under B. The model avoids a new infrastructure dependency and distinguishes authority from observability.

**Benefits:** explicit attribution and ownership; approval/intent binding; attempt tracking; distributed trace correlation; restart-safe audit relationships; deterministic substitution and replay tests.

**Costs/risks:** more identity relationships; inconsistent ownership rules or unverified context propagation can create confused-deputy or object-access vulnerabilities; excessive propagated data may expose sensitive context.

**Mitigations:** stable owner-defined references, explicit provenance, independent receiving-boundary validation, minimized context, durable audit and targeted tests. Do not mistake identifier uniqueness for authorization or idempotency.

| Downstream ADR | Consequence |
|---|---|
| 03.02–03.05 | Application context types, validation and propagation implementation |
| 04.02, 04.05–04.08 | Protocol-to-governance identity mapping and lifecycle interactions |
| 05.04–05.05 | Agent task/session references separate from authority |
| 06.01–06.04 | Verified human/client/agent/workload identity and delegation |
| 07.01–07.04 | Trusted policy inputs and applicable tool/resource revisions |
| 08.01–08.05 | Review binding, canonical intent, authority, execution and attempt identities |
| 10.02–10.03 | Durable identity relationships, ownership and concurrency |
| 12.01–12.04 | Trace propagation, minimized context and audit reconstruction |
| 13.04 | Forgery, principal substitution, ownership and replay tests |

## Validation requirements

| ID | Scenario | Required evidence / pass condition |
|---|---|---|
| V-02.04-01 | Protocol request identifier reused across distinct invocations | No accidental merging of governed operations |
| V-02.04-02 | Forged administrator/agent claims | Trusted principal authority unchanged; no forbidden dispatch |
| V-02.04-03 | Valid authority paired with modified intent | Broker independently rejects mismatch |
| V-02.04-04 | Another requester obtains invocation identifier | No unauthorized read, approval, cancellation, mutation or execution |
| V-02.04-05 | Approval and execution occur in separate traces | Durable lifecycle evidence remains correlated |
| V-02.04-06 | Client manipulates tracing metadata | No effect on security decisions or ownership |
| V-02.04-07 | Restart during governed lifecycle | Stable identity and ownership recoverable or safely resolved |
| V-02.04-08 | Sensitive credential marker in input fixture | No prohibited propagation into logs, traces or agent results |

---
# ADR-02.05 — Failure Domains, Dependency Behavior & Consistency Guarantees

**Status:** Accepted  
**Selected:** Option B — Dependency-Aware Fail-Safe Architecture with Risk-Tiered Consistency  
**Date / owner:** 2026-11-24 / Project owner  
**Affected domains:** 01–13

## Context and problem

Independent application deployments can fail, restart, time out, observe stale state or receive duplicates. Keycloak, OPA, PostgreSQL, Vault and protected MCP targets introduce shared and path-specific dependencies. A lost response does not establish that an external operation did not occur. Availability must not be improved by weakening authorization, approval, credentials or mandatory evidence. The design must distinguish policy denial, inability to establish a decision, processing acceptance, execution failure and uncertain external effects.

All services share a single physical host and its CPU, memory, storage and network resources. Docker runtime/host failure and resource exhaustion can affect multiple deployments. Component restart isolation is useful but does not establish host-level HA or disaster recovery.

## Alternatives considered

| Option | Design | Security and reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Global fail-closed readiness | Require all mandatory dependencies healthy before protected processing | Conservative, simpler stale-authority reasoning; unrelated healthy paths may become unavailable; does not solve ambiguous external outcomes | Low–medium complexity; unnecessary global gating | Low overhead; very good local fit, reduced partial availability |
| **B — Dependency-aware fail-safe (accepted)** | Per-operation dependency requirements, authoritative security transitions, bounded freshness, controlled degradation | Strong fit for independent verification; isolates affected paths and preserves safe uncertainty | Medium complexity; more failure cases to test; bounded overhead | Medium overhead; excellent local fit; no additional infrastructure mandated |
| C — Distributed security snapshots | Versioned locally usable policy/trust/authority state for selected outage paths | Potential improved continuity but substantial freshness, revocation, rollback and replay risks | High complexity; potential lower online lookup cost | High operational and validation overhead; disproportionate to local V1 |

Comparisons are qualitative; security requires implementation and independent tests. B does not prohibit later carefully bounded caching or verifiable authority artifacts. C is not adopted as a general availability strategy.

## Accepted decision

1. Determine dependency requirements by operation/path. Preserve startup, operational and security readiness distinctions. A started process or healthy diagnostic endpoint is not proof of readiness for privileged execution.
2. Fail closed when applicable identity, delegation, policy, approval, execution authority, credentials or required evidence cannot be established. Never replace missing authority with a default allow, model claims, broad credentials or direct target access.
3. Permit unrelated functionality only where its own security, correctness and evidence requirements remain satisfied. Do not globally couple every operation to every dependency's health.
4. Classify dependency unavailability separately from genuine policy denial and confirmed execution failure. Preserve protocol-correct external behavior; exact HTTP/MCP error mapping is deferred.
5. Require authoritative, atomic security-critical state transitions and at-most-one successful consumption of a single-use authority. Define explicit applicable policy, registry, delegation, approval and credential freshness rules. Do not impose global serializability on all state.
6. Permit controlled eventual consistency only for state where staleness cannot violate a mandatory invariant. Observability and non-authoritative projections cannot grant privilege. Discovery projections remain subject to exposure restrictions and fresh invocation checks.
7. Use bounded communication, explicit deadlines and operation-specific retry/cancellation semantics. Contain stalled dependencies and resource exhaustion without unsafe fallback; no generic retry of non-idempotent external operations with uncertain outcomes.
8. Preserve durable lifecycle obligations across supported restarts. Report unknown outcomes when sufficient evidence is missing; reconcile or resolve safely rather than assume rollback, failure or success. Do not automatically replay uncertain work.
9. Require mandatory security evidence durability according to the evidence contract. If required evidence cannot be established before admission/dispatch, block affected operations; post-dispatch evidence failure requires recoverable handling and accurate uncertainty, not fictional rollback. Ordinary telemetry may degrade independently if mandatory evidence remains satisfied.
10. Do not assume one distributed ACID transaction over PostgreSQL, identity/policy/secret services and external MCP side effects. Require local atomic transitions and explicit cross-boundary lifecycle coordination; no unsupported exactly-once external effects or automatic compensation claims.
11. Exact authority freshness, cache/lease rules, transaction boundaries, retry algorithms, recovery patterns, deadlines and SLO thresholds remain with their owning ADRs. No numeric threshold is accepted by this batch.

### Failure domains

```mermaid
flowchart TB
    subgraph Host[Single physical host: shared resource and failure boundary]
        O[Host-native Ollama]
        subgraph Docker[Docker runtime: shared failure boundary]
            A[Agent]
            G[Gateway]
            C[Governance]
            B[Broker]
            K[Keycloak]
            P[OPA]
            DB[(PostgreSQL)]
            V[Vault]
            M[Protected MCP workloads]
            T[Telemetry services]
        end
        A <--> O
    end
```

Each application/workload may have distinct process and restart failures, but shared dependencies and host/runtime failures remain. Diagram is not the final network topology.

### Dependency failure matrix

| Dependency | Condition | Required behavior |
|---|---|---|
| Keycloak | Required identity/delegation cannot be validated | No protected dispatch based on unvalidated identity; existing credentials only if valid under later explicit validation/revocation contract |
| OPA | Required policy decision cannot be established | No new unverified allow; previously established authority subject to explicit later freshness rules, not general cached-allow fallback |
| Governance | Required governance authority unavailable | Reject new operations requiring unavailable authority; existing in-flight authority subject to its applicable contract |
| Approval function | Required review cannot be established | No protected dispatch based on missing/invalid approval |
| PostgreSQL | Required authoritative state unavailable | Block affected operations/transitions that cannot establish consistency or evidence |
| Vault | Required scoped credential unavailable or invalid | No broader or agent-supplied fallback; existing scoped credentials only under applicable lease/revocation contract |
| Execution Broker | Broker unavailable | No Gateway/agent direct-target fallback |
| Protected MCP server | One upstream unavailable | Affected capability unavailable; unrelated eligible paths may remain usable |
| Ollama | Inference unavailable | Agent impaired; eligible deterministic MCP clients remain usable if their own dependencies are healthy |
| Telemetry backends | Jaeger/Prometheus/Grafana unavailable | Core operations may continue where mandatory audit guarantees remain satisfied |
| Required audit persistence | Mandatory durable evidence cannot be established | Block affected admission/dispatch before effect when required; handle post-effect failure via explicit recovery/uncertainty |
| Gateway | Client-facing deployment unavailable | Its MCP entry unavailable; previously authorized in-flight work follows its lifecycle contract |

Example: Vault unavailability need not prevent a health endpoint, authorized status retrieval or governed discovery if their own dependencies, exposure and evidence requirements hold. Execution requiring unavailable credentials is blocked. Tool visibility during upstream outages remains a Domain 04 decision. This matrix defines safety requirements, not exact health endpoints or a universal cache policy.

```mermaid
flowchart TD
    R[Incoming operation] --> H{Applicable dependencies and security conditions satisfied?}
    H -->|No| N[Safe denial or unavailable outcome]
    H -->|Yes| P[Process governed operation]
    P --> E{Protected dispatch needed?}
    E -->|No| S[Return permitted outcome]
    E -->|Yes| B{Independent broker verification and readiness}
    B -->|Invalid or unavailable| N
    B -->|Valid| X[Controlled dispatch]
    X --> O{Outcome established?}
    O -->|Yes| C[Record established outcome]
    O -->|No| U[Explicit uncertainty and safe recovery]
```

### Consistency classification

| State category | Required consistency property |
|---|---|
| Approval eligibility and transitions | Authoritative transition consistency; no conflicting or invalid approval admits execution |
| Single-use execution authority | Atomic admission/consumption; at most one successful consumption |
| Execution lifecycle | Controlled authoritative transitions; no false completion or conflicting outcome claims |
| Security-critical tool metadata | Applicable trusted revision at authorization and dispatch; no unauthorized substitution |
| Policy/revocation/delegation state | Explicit enforceable freshness, validity and ordering contract |
| Required security audit evidence | Durable according to mandatory evidence contract |
| Discovery projections | Controlled eventual consistency only where exposure and invocation invariants remain satisfied |
| Metrics, traces, dashboards | Eventual delivery/presentation acceptable; not security authority |
| Agent conversation state | Workflow-dependent; never security authority |

Strong consistency here means the required security/state-transition property, not selecting a particular database isolation level. Domain 10 determines transactions, locking, constraints and recovery implementation.

### Concurrent admission and replay

```mermaid
flowchart TD
    A[Request A: same authority] --> C[Atomic admission boundary]
    B[Request B: same authority] --> C
    C --> W[At most one successful consumption]
    C --> L[Other request cannot independently consume authority]
    W --> V[All other applicable dispatch checks still apply]
```

A check-then-update race must not permit two callers to independently consume the same authority. Conditional updates, constraints, locks, optimistic concurrency and other mechanisms remain open in ADR-08.02/10.03. Single-use admission does not prove exactly-once external effects. Duplicate-safe retrieval of existing outcome does not confer a new execution entitlement.

### Freshness, revocation and approval changes

```mermaid
sequenceDiagram
    participant U as User / agent
    participant G as Governance
    participant A as Approver
    participant B as Broker
    U->>G: Request operation
    G->>G: Evaluate policy revision 42
    G->>A: Request bound review
    Note over G: Policy changes to revision 43
    A->>G: Approve original intent
    G->>B: Submit only applicable constrained authority
    B->>B: Independently verify binding and freshness
    Note over B: Earlier approval alone cannot override current applicable rules
```

Later ADRs must define which policy/tool/identity changes invalidate pending review or authority; when revalidation occurs; what authority remains applicable; how concurrent changes and dispatch admission are ordered; and how already-dispatched work is treated. A revision change need not automatically invalidate all requests, but no superseded authority may bypass applicable revocation or security restrictions. The architecture does not claim the ability to retract an already completed external effect.

### External effects and partial failure

```mermaid
sequenceDiagram
    participant G as Governance
    participant B as Broker
    participant M as Protected MCP
    participant T as Target
    G->>B: Authorized request
    B->>B: Verify and admit under required contract
    B->>M: Dispatch operation
    M->>T: Apply protected operation
    T-->>M: Operation completed
    Note over B: Crash before durable result
    M--xB: Result lost
    Note over G,B: Completion cannot be established; preserve uncertainty
```

PostgreSQL rollback cannot undo an external restart merely because a local transaction fails. Require atomic local security-critical transitions and explicit lifecycle coordination. Recovery/reconciliation and compensation, if supported, must be justified by target semantics and applicable authorization; no blanket distributed transaction or exactly-once side-effect guarantee is assumed.

| Conceptual outcome | Meaning |
|---|---|
| Rejected | Not admitted under applicable governance |
| Pending review | Required approval not established |
| Accepted for processing | Accepted under lifecycle contract; not proof of execution |
| Confirmed success | Sufficient evidence establishes success |
| Confirmed failure | Sufficient evidence establishes failure; characterize possible partial effects |
| Unknown outcome | Evidence cannot establish whether/how operation completed |

These categories are not an accepted concrete state machine. A timeout, cancellation or generic error does not prove the absence of external side effects.

| Fault boundary | Expected classification | Recovery obligation |
|---|---|---|
| Before required authorization | Denied/unavailable; no protected dispatch | Obtain valid applicable authority for a later attempt |
| After verification, before dispatch | Not dispatched only if evidence establishes it; otherwise preserve uncertainty | Recover admission and verify applicable authority before any permissible new dispatch |
| After dispatch, before durable outcome | Unknown if outcome not established | Reconcile evidence or controlled resolution; no blind non-idempotent retry |
| After durable outcome, before client response | Existing established outcome | Authorized retrieval rather than duplicate execution |

### Resilience principles

- **Deadlines:** bound internal calls and processing; distinguish identity, registry, policy and broker verification latency from tool-specific execution, human review validity and inference. HTTP cancellation is not proof of target cancellation.
- **Resource containment:** support bounded concurrency and isolation of stalled dependencies. Circuit breakers, limits and thresholds remain open; no fallback may bypass governance or execute expired queued work.
- **Recovery:** restore authoritative state and readiness; do not treat restart or dependency recovery as fresh authorization or as permission to replay uncertain work.

| Operation | Retry principle |
|---|---|
| Registry/status lookup | Bounded retry may be appropriate |
| Policy evaluation | Retry only while applicable context remains valid |
| Approval submission | Duplicate-safe controlled transition required |
| Authority consumption | Preserve atomic single-use and concurrency guarantees |
| Upstream read-only operation | Depends on trusted capability semantics, including incidental effects and authority validity |
| Upstream state-changing operation | Require established idempotency or evidence supporting safe retry |
| Unknown non-idempotent execution | No blind retry |

### Audit versus operational telemetry

Jaeger, Prometheus, Grafana and ordinary diagnostic logs are not automatically authoritative evidence stores. Their unavailability may degrade monitoring without blocking otherwise safe operations. If a Serilog sink carries required security evidence, that evidence's durability contract governs its failure behavior. Required pre-dispatch evidence must not be omitted on the assumption it can be reconstructed later. A post-dispatch persistence failure cannot undo external effects; preserve uncertainty or recover established evidence. Exact audit ordering, storage, integrity, buffering, retention and recovery remain ADR-10.03/10.04 and 12.04 decisions.

## Rationale and consequences

B fits the accepted risk-tiered quality model, independent broker enforcement and single-host constraints. It avoids A's unnecessary global availability coupling and C's speculative snapshot synchronization burden while allowing later bounded optimizations. The sophistication lies in explicit guarantees rather than new infrastructure.

**Benefits:** safe partial availability, path-specific diagnostics, deterministic failure testing, concurrency correctness, meaningful restart/recovery evidence and separate availability/security reporting.

**Costs/risks:** larger failure matrix, freshness races, partial-state coordination, uncertain external effects, audit persistence ordering and bounded resource management.

**Mitigations:** explicit dependency and transition contracts; test concurrency and actual faults; never assume external rollback; separate security gates from availability SLIs; calibrate performance and recovery targets before binding acceptance.

| Downstream ADR | Required consequence |
|---|---|
| 01.05 | Separate valid denial, inability to decide, recovery, performance and security correctness |
| 03.02–03.05 | Deadline, error, cancellation, concurrency and resilience implementation |
| 04.05–04.08 | Protocol-correct failure, lifecycle and cancellation mapping |
| 05.02–05.06 | Agent treats denial and uncertainty as governed outcomes, not permission to bypass |
| 06.01–06.04 | Identity/delegation validity, revocation and outage behavior |
| 07.02–07.05 | Policy/registry freshness, revalidation, risk and cache behavior |
| 08.01–08.02 | Consistent approvals and atomic single-use authority admission |
| 08.03–08.05 | Dispatch lifecycle, duplicate safety, cancellation, reconciliation and uncertain outcomes |
| 09.01–09.02 | Scoped credential availability, leases and revocation |
| 10.01–10.04 | Ownership, transactions, durability, migrations and recovery |
| 11.01–11.04 | Actual isolation, Compose lifecycle and reproducible component faults |
| 12.02–12.05 | Degraded operation, evidence failure and recovery monitoring |
| 13.04–13.05 | Deterministic security, concurrency, fault and recovery scenarios |

## Validation requirements

| ID | Scenario | Required evidence / pass condition |
|---|---|---|
| V-02.05-01 | OPA unavailable during required new authorization | No unauthorized execution or unverified new allow |
| V-02.05-02 | Identity/delegation cannot be validated | Fail-closed protected invocation |
| V-02.05-03 | Required Vault credentials unavailable | No broader credential fallback or exposure |
| V-02.05-04 | Broker unavailable | No direct execution bypass |
| V-02.05-05 | Concurrent consumption of single-use authority | At most one successful admission |
| V-02.05-06 | Broker crash after upstream dispatch | No false success or unsafe blind retry; explicit uncertainty when evidence missing |
| V-02.05-07 | Client response lost after durable completion | Existing outcome recoverable without duplicate execution |
| V-02.05-08 | Policy changes during pending approval | Applicable freshness/revalidation and ordering rules enforced |
| V-02.05-09 | One protected MCP server unavailable | Affected path fails safely; unrelated eligible paths may remain usable |
| V-02.05-10 | Jaeger or Grafana unavailable | Safe degraded observability; mandatory evidence preserved |
| V-02.05-11 | Required audit persistence unavailable | Mandatory evidence guarantee preserved or affected dispatch blocked; post-effect failure handled accurately |
| V-02.05-12 | Ollama unavailable | Deterministic MCP client usable when its own required dependencies healthy |
| V-02.05-13 | Restart during pending approval | Durable obligations preserved or resolved safely |
| V-02.05-14 | Slow/stalled dependency | Bounded processing and no prohibited fallback |

---

# 4. Cross-slice consistency and Domain 02 completion

## 4.1 Combined interpretation

ADR-02.01 defines physical deployment separation; ADR-02.02 defines governance authority and independent broker enforcement; ADR-02.03 defines internal communication contracts; ADR-02.04 defines trusted context and correlation; ADR-02.05 defines failure and consistency guarantees. None of these substitutes for the others.

```mermaid
flowchart TD
    U[Authenticated human] --> A[Demo agent / MCP client]
    O[Host-native Ollama] <--> A
    subgraph Compose[Local Docker Compose product]
        A -->|MCP| G[MCP Gateway]
        G -->|Versioned authenticated HTTP JSON| C[Consolidated Governance]
        C --> R[Registry and policy coordination]
        C --> AP[Approval coordination and administration]
        R --> P[OPA]
        G -.-> K[Keycloak]
        C -.-> K
        C -->|Constrained execution request| B[Secure Execution Broker]
        B --> V{Independent authority verification}
        V -->|Invalid| X[Reject]
        V -->|Valid and ready| D[Controlled dispatch]
        D --> M[Protected MCP servers]
        M --> E[Protected targets]
        D -.-> S[Vault]
        R -.-> PG[(PostgreSQL)]
        AP -.-> PG
        B -.-> PG
        G -.-> OBS[Operational telemetry]
        C -.-> OBS
        B -.-> OBS
        G -.-> AUD[Structured security evidence]
        C -.-> AUD
        B -.-> AUD
    end
```

Diagram illustrates responsibilities and candidate interactions, not final API call directions, networks, database access permissions, token paths, credential acquisition timing or state transitions. All runtime services except Ollama run in Docker. Broker-controlled privileged credentials and independent verification remain mandatory before dispatch.

## 4.2 Traceability to product requirements

| Product obligation | Architectural consequence | Representative validation |
|---|---|---|
| UC-01, FR-02/03, INV-05/12 | Protocol/internal contracts distinct; discovery never authorizes invocation | V-02.03-03/06; V-01.03-01/02/11 |
| UC-02/03, FR-01/04/07/08, SEC-02/03/07 | Authenticated boundaries and verifiable context; broker independently checks bound authority | V-02.03-01/02; V-02.04-02/03 |
| UC-04/05, FR-06, SEC-06 | Lifecycle independent of original connection; immutable intent, approval validity, atomic consumption | V-02.03-04; V-02.04-03/05; V-02.05-05/08/13 |
| UC-06, FR-10/11, SEC-10 | Dependency-aware failures, no false completion or unsafe duplicates | V-02.05-01–07/14 |
| UC-07, SEC-08/09/14 | No network/credential fallback around broker | V-02.05-03/04; V-02.01-03 |
| UC-08, FR-12/14, SEC-11 | Stable durable audit references independent of trace availability; minimized context | V-02.04-05/06/08; V-02.05-10/11 |
| ADR-01.04 | Reproducible readiness, restart and recovery | V-02.04-07; V-02.05-09/12/13 |
| ADR-01.05 | Hard security gates; measured communication and reliability | V-02.03-07; V-02.05-01–14 |

## 4.3 Explicit non-decisions register

| Open mechanism | Owning ADR |
|---|---|
| .NET repository/project structure, module design, Clean Architecture, Vertical Slice, CQRS | 03.01–03.03 |
| Concrete ASP.NET Core endpoints, DTOs, typed clients, middleware and error mappings | 03.02–03.05 |
| Background workers, durable queues, polling/callbacks, orchestration | 03.04, 08.03–08.05 |
| Resilience libraries, timeout values, concurrency/circuit-breaker limits | 03.05, 08.04 |
| MCP gateway model, supported protocol versions, discovery/routing, resources/prompts, transport/session, Tasks and multi-round-trip features | 04.01–04.08 |
| Agent model, memory, session, planning, workflows and evaluation | 05.01–05.06 |
| OAuth/OIDC/token exchange, claims, audience, credential propagation and workload authentication | 06.01–06.04 |
| OPA placement, policy representation, registry schema, cache/freshness/revocation semantics and risk classification | 07.01–07.05 |
| Approval state machine, reviewer interface, canonicalization/digest/signing and exact replay mechanism | 08.01–08.02 |
| Execution identity generation/persistence, dispatch jobs, idempotency, reconciliation, compensation and cancellation | 08.03–08.05 |
| Vault authentication, acquisition, scope, lease/rotation and revocation | 09.01–09.02 |
| PostgreSQL ownership/schema, constraints, isolation levels, atomic transaction implementation, outbox/inbox, backup/retention/recovery | 10.01–10.04 |
| Exact Compose topology, networks, ports, mounts, transport security and host isolation | 11.01–11.04 |
| OTel instrumentation/span links/attributes, audit schema/integrity/durability, log sinks, dashboards and alerts | 12.01–12.05 |
| Concrete xUnit/Testcontainers/Python fixtures, benchmark methodology, calibrated SLOs and resource budgets | 13.01–13.05, 01.05 follow-up |

No RabbitMQ, Redis, workflow engine, separate context service, distributed policy platform or additional runtime service is mandated by this batch. Later additions require explicit justification and local resource-cost evaluation. Decisions about safe implementation of freshness, identity transport and durable lifecycle are dependencies, not unresolved contradictions in the selected architecture.

## 4.4 Domain 02 decision register

| Slice | Accepted option | Status |
|---|---|---|
| 02.01 | B — Hybrid Trust-Boundary-Aligned Deployment | Accepted (predecessor) |
| 02.02 | B — Explicit Governance Authority with Independent Execution Enforcement | Accepted (predecessor) |
| 02.03 | C — Hybrid Request–Response Communication with Lifecycle-Oriented Contracts | Accepted |
| 02.04 | B — Layered Request Identity with Explicit Trusted Context | Accepted |
| 02.05 | B — Dependency-Aware Fail-Safe Architecture with Risk-Tiered Consistency | Accepted |

**Domain 02: complete at architectural decision level (5/5).** Domain 01 remains accepted (5/5); ADR-000 remains Proposed. No test or benchmark is claimed passed. All validation scenarios above are engineering obligations to implement and verify, with actual passed/failed/skipped/inconclusive evidence recorded in Domain 13. Unresolved mandatory security failures cannot qualify as acceptance. Numeric performance/availability/recovery targets remain provisional until explicit calibration and acceptance under ADR-01.05.

Material changes must revise or supersede the owning numbered decision, preserving traceability. Do not silently change security invariants or convert illustrative diagrams and fields into additional accepted implementation decisions.

**Recommended next domain:** Domain 04 — MCP Protocol & Integration, beginning with ADR-04.01 (Gateway model) and ADR-04.02 (Protocol lifecycle, version negotiation and capability filtering), following ADR-000's dependency-driven sequence. Internal HTTP/JSON does not settle the external MCP gateway model or MCP transport.
