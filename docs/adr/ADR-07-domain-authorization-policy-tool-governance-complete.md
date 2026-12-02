# ADR-07 — Authorization, Policy & Tool Governance (Complete Domain Record)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — all five Domain 07 decisions  
> **Decision owner:** Project owner  
> **Completion date:** 2026-11-27  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Consolidation:** Original batch ADR-07.01–07.03 reproduced verbatim, followed by newly accepted ADR-07.04–07.05.

## Current authoritative decision index

| Slice | Option | Accepted decision | Record |
|---|---|---|---|
| 07.01 | B | Hybrid RBAC + ABAC with Resource-Scoped Delegated Authorization | Part I |
| 07.02 | B | Centralized OPA PDP with Distributed Application PEPs | Part I |
| 07.03 | B | Versioned Policy-as-Code with Authoritative Runtime Context and Controlled Activation | Part I |
| 07.04 | B | Revisioned Trust Lifecycle with Controlled Reconciliation and Quarantine | Part II |
| 07.05 | B | Deterministic Contextual Risk Classification with Mandatory Policy Obligations | Part II |

**Reading rule:** Part I preserves the original batch byte-for-byte, including its historical status, progress, open-decision lists and non-decisions register. Those statements describe the earlier acceptance point. Parts II and III resolve 07.04–07.05 and establish the current status without rewriting prior decisions. This consolidated file may serve as the single Domain 07 repository record; retain the original batch in repository history. No accepted predecessor is superseded or weakened.

**Project progress:** Domains 01–07 complete; 38 of 63 slices accepted (60.3%); 25 remain open. No implementation or test success is implied.

---

## Part I — Original accepted batch ADR-07.01–07.03 (verbatim)

# ADR-07 — Authorization, Policy & Tool Governance (Batch 07.01–07.03)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Status:** Accepted — project owner explicitly selected B/B/B without additional modifications  
> **Decision date:** 2026-11-27  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Supersedes:** None  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Remaining Domain 07 decisions:** ADR-07.04 and ADR-07.05 remain open

## 0. Decision summary and compatibility review

| Slice | Accepted option | Decision |
|---|---|---|
| 07.01 | **B — Hybrid RBAC + ABAC with Resource-Scoped Delegated Authorization** | Combine coarse actor permissions with contextual policy, trusted resource and argument attributes, explicit delegation ceilings and application-enforced invariants. |
| 07.02 | **B — Centralized OPA PDP with Distributed Application PEPs** | Use one shared OPA evaluation runtime, Governance-owned policy coordination and distributed application enforcement, including independent Broker-side dispatch verification and applicable direct policy evaluation. |
| 07.03 | **B — Versioned Policy-as-Code with Authoritative Runtime Context and Controlled Activation** | Use repository-managed modular Rego, immutable versioned local bundles, authoritative dynamic governance state, typed evaluation contracts, controlled activation and fresh applicable authorization without reusable positive invocation decision caching in V1. |

The owner accepted the three recommended options without modifications. These are independent decisions consolidated for repository convenience; their identities are not merged. No architectural conflict requiring revision of an accepted predecessor was identified. Illustrative roles, endpoints, policy rules, wire fields, diagrams and file layouts do not become additional implementation specifications by consolidation. ADR-000 retains its Proposed source status. No implementation, security proof, benchmark or compatibility qualification is claimed.

### 0.1 Source records

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` — 01.01–01.03.
- `ADR-01-domain-operational-model-quality-attributes.md` — 01.04–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` — 02.01–02.02.
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — 02.03–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete merged 03.01–03.05.
- `ADR-04-domain-mcp-protocol-integration-complete.md` — complete 04.01–04.08.
- `ADR-05-domain-ai-agent-local-inference-complete.md` — complete 05.01–05.06.
- `ADR-06-domain-identity-authentication-delegation-complete.md` — complete 06.01–06.04.
- Domain 07 option evaluation and explicit project-owner B/B/B confirmation in the project conversation.

Current completion indexes of merged predecessor records take precedence over historical open-decision lists. No predecessor is rewritten.

### 0.2 Binding predecessor compatibility

| ADR | Accepted option | Binding consequence |
|---|---|---|
| 01.01 | B | Bounded product, curated representative capabilities, one demonstration agent plus deterministic MCP client; UC-01–UC-08. |
| 01.02 | B | Explicit human, agent, client, reviewer, administrator, operator and workload identities. |
| 01.03 | B | FR-01–FR-15 and SEC-01–SEC-14; mandatory security guarantees precede optional functionality. |
| 01.04 | B | Reproducible provisioning, controlled administration, path readiness and safe recovery. |
| 01.05 | B | Hard security/protocol gates; numeric targets provisional pending calibration. |
| 02.01 | B | Separate Gateway, consolidated Governance Service and Broker deployment boundaries. |
| 02.02 | B | Governance establishes constrained authority; Broker independently verifies before dispatch. |
| 02.03 | C | Authenticated versioned internal HTTP/JSON and explicit lifecycle-oriented contracts. |
| 02.04 | B | Separate security, business, protocol and diagnostic identity; immutable intent and authorized lifecycle access. |
| 02.05 | B | Path-specific fail-safe gating, authoritative transitions, freshness, durable required evidence and uncertainty. |
| 03.01–03.03 | B/B/B | Responsibility-aligned modular applications, SDK-integrated protocol pipeline, explicit module contracts and selective dependency inversion. |
| 03.04–03.05 | B/B | Command-driven coordination, PostgreSQL-backed durable responsibility, native hosted workers where needed, layered validation, typed outcomes and bounded processing. |
| 04.01–04.05 | B/B/B/B/B | Governed virtual MCP Gateway, modern-first bounded compatibility, curated registry, bounded authorized platform resources, layered invocation and permitted result disclosure. |
| 04.06–04.08 | A/B/B | Stateless Streamable HTTP, bounded modern Tasks and pre-execution non-sensitive MRTR elicitation. |
| 05.01–05.03 | B/B/B | Single bounded agent, native Ollama adapter, dynamic governed catalog and controlled invocation. |
| 05.04–05.06 | B/B/B | Bounded context-scoped memory, deterministic workflow control and independent behavioral security evaluation. |
| 06.01–06.02 | B/B | Normalized multi-principal identity, Keycloak-centric workload identities and OAuth Client Credentials. |
| 06.03–06.04 | B/B | Governance-owned bounded delegation, independent workload authentication, local JWT validation and applicable authoritative current identity revalidation. |

### 0.3 Fixed environment and security invariants

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native Ollama with Gemma 4 E4B; Keycloak; OPA plus application-level policies; PostgreSQL; HashiCorp Vault; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana; Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime workloads except Ollama are containerized. Host development/test tools are permitted. No cloud, Kubernetes, general inference gateway, organizational multi-tenancy or additional mandatory runtime service is introduced. Additional dependencies require explicit architectural justification and qualification.

| Invariant | Preserved guarantee |
|---|---|
| INV-01 | No model-derived authority. |
| INV-02 | Validated principal and applicable delegated context. |
| INV-03 | Least privilege across all applicable restrictions. |
| INV-04 | Deny by default; no privileged fallthrough. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Request-bound, bounded human approval. |
| INV-07 | Independent Broker verification before privileged dispatch. |
| INV-08 | Bypass resistance within the defined threat model. |
| INV-09 | Credential separation and intended recipient/scope. |
| INV-10 | Explicit uncertain outcomes and safe retry semantics. |
| INV-11 | Correlated, minimized evidence. |
| INV-12 | Supported/negotiated MCP protocol correctness. |
| INV-13 | Independent deterministic security validation. |
| INV-14 | Explicit local host trust boundary. |

Docker segmentation alone does not establish containment. No claim is made against a compromised host, privileged local administrator or kernel. Single-host operation is not HA. Comparative assessments are qualitative, not measured results.

---

# ADR-07.01 — Authorization Model: RBAC, ABAC, Resource Constraints & Contextual Permissions

**Status:** Accepted  
**Selected:** B — Hybrid RBAC + ABAC with Resource-Scoped Delegated Authorization  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 02–04, 06–13

## Context and problem

Endpoint authentication, tool discovery and schema validation do not establish permission to invoke a protected capability. The relevant authorization subject includes the applicable human, agent, client and acting workload context, with explicit delegation where required. Exact operation intent, trusted resource identity, argument restrictions, tool trust and current contextual conditions can further constrain authority. A coarse operator role cannot authorize an arbitrary operation or target, and an approval cannot compensate for missing underlying permission. The policy model must express these restrictions without role explosion or enterprise tenancy complexity.

## Alternatives considered

| Option | Technical approach | Security / reliability | Complexity / performance | Operations / local Docker fit |
|---|---|---|---|---|
| A — RBAC-centric with application resource guards | Keycloak coarse roles, OPA role-permission mappings, contextual guards primarily in application code | Can satisfy invariants; risk of duplicated or omitted contextual checks | Low–medium complexity; low evaluation overhead | Low initial overhead; role explosion as scope grows; excellent footprint, moderate product fit |
| **B — Hybrid RBAC/ABAC (accepted)** | Coarse actor permissions plus OPA contextual evaluation, resource and delegation constraints, application invariants | Strong multi-principal least privilege and explainability; relies on trusted input construction | Medium complexity; bounded contextual evaluation | Moderate administration/test overhead; excellent Compose fit |
| C — ABAC-centric | Attribute-oriented rules with minimal role organization | Expressive; greater attribute integrity and rule-composition burden | Medium–high complexity; variable evaluation cost | Medium–high operational overhead; good footprint, disproportionate flexibility for V1 |

All alternatives require mandatory invariant compliance. Ratings are architectural expectations, not benchmarks.

## Accepted decision

1. Use **RBAC for coarse actor responsibilities and baseline permissions** and **ABAC for contextual operation authorization**, incorporating applicable resource, argument, tool and delegated restrictions. Keycloak establishes identity and verified coarse attributes; it is not the sole tool authorization authority.
2. Compute effective permission as the intersection of applicable human, agent, client, delegation, tool, resource and contextual restrictions. An authenticated calling workload must also be authorized for its interface and operation. Broader authority at one layer cannot compensate for a restriction at another. Missing mandatory context is not unrestricted authority.
3. Support explicitly applicable machine-initiated operations through their own validated machine authority conditions. Do not infer a human delegation from machine authentication or silently omit a required human context.
4. Construct policy input from validated normalized principals, authoritative delegation and governance state, trusted enrolled mappings, validated exact intent and relevant trusted runtime attributes. Treat caller and model fields as proposals, not trusted authorization assertions. Resolve actual target semantics; a caller's environment label cannot establish the target's environment.
5. Preserve explicit authorization distinctions for discovery, invocation, platform resource access, Tasks status/result/cancellation, MRTR continuation, review, administration and result disclosure. Possession of an identifier or historical eligibility does not grant lifecycle access.
6. Evaluate configurable permission and contextual restrictions through OPA. Application code authenticates and establishes provenance, validates semantics, enforces required lifecycle invariants and rejects unsupported or invalid context. No favorable policy result overrides a mandatory application invariant.
7. Preserve independent authorization of reviewers and administrators. Role membership alone does not establish eligibility for all reviews, all administrative changes or protected tool execution. Approval never enlarges underlying authorization.
8. Retain applicable current identity and delegation checks from 06.03–06.04, including authoritative checks for deferred dispatch and security-critical transitions. Authorization does not bypass required identity freshness, grant validity, tool trust or independent Broker verification.
9. Deny by default. No implicit permission for unregistered, unsupported, untrusted, disabled or otherwise forbidden capabilities. Discovery is not invocation authorization; exact invocation checks remain mandatory even for hidden or previously visible tools.
10. No enterprise role hierarchy, organization tenancy, external entitlement platform or additional deployment is required. Exact role names, grant schema, permission taxonomy, risk classification and final outcome/obligation semantics remain open where owned by later slices.

### Logical permission composition

```mermaid
flowchart TD
    H[Validated human context] --> C[Trusted policy input]
    A[Agent and client context] --> C
    D[Authoritative delegation] --> C
    R[Trusted tool and resource mapping] --> C
    I[Validated exact intent] --> C
    E[Applicable current context] --> C
    C --> P[OPA RBAC and ABAC evaluation]
    P --> X{All applicable permissions satisfied?}
    X -->|No| N[Deny]
    X -->|Yes| G[Eligible for applicable governance steps]
    G --> B[Independent Broker enforcement]
```

Logical view only. Eligibility is not approval, consumed authority or confirmed execution.

### Attribute provenance

| Attribute | Trusted source / treatment |
|---|---|
| Human identity and coarse roles | Validated issuer-qualified principal and applicable current Keycloak evidence |
| Agent/client identity | Validated identity and authoritative binding |
| Calling workload | Independently authenticated and authorized workload context |
| Delegation | Governance-owned authoritative bounded grant |
| Tool identity, trust and route | Trusted registry and approved capability mapping |
| Resource attributes | Trusted resolution of actual target identity and properties |
| Arguments | Validated exact operation intent; values remain constrained by policy |
| Time and contextual freshness | Trusted application/runtime evidence |
| Review state | Authoritative bound approval record where applicable |

### Illustrative scenario (not a tool contract or permission matrix)

An operator may access staging and production, but delegates only `operations.restart_workload` for `staging/payment-service` to the agent, with a grace period of 5–30 seconds. A staging restart with 10 seconds is eligible for applicable subsequent governance checks. A production target, another workload, a delete operation or a 300-second argument is denied. A model-supplied administrator role, fabricated staging label or approval cannot alter that outcome. The example does not establish final tool names, resource identities, argument bounds or risk classification.

## Rationale and consequences

B expresses the already accepted multi-principal and delegation architecture directly. It avoids encoding every resource/environment combination into roles and avoids making all contextual rules scattered application guards. It offers meaningful authorization evidence without the attribute management breadth of C. Benefits include explicit permission ceilings, focused negative tests and understandable policy reasoning. Costs include normalized attribute contracts, resource resolution, role mapping, freshness handling and policy regression testing. Risks include forged input provenance, stale roles or grants, inconsistent interpretation of resource identifiers, and excessive disclosure through denial reasons. Mitigate through trusted construction, fail-safe current checks, consistent policy contracts and minimized evidence.

| Follow-on ADR | Required consequence |
|---|---|
| 02.04, 03.03, 03.05 | Trusted context, explicit policy module contracts and distinct validation/authorization outcomes. |
| 04.03, 04.05, 04.07–04.08 | Contextual exposure, exact invocation, authorized lifecycle and continuation access. |
| 06.03–06.04 | Preserve bounded delegation and applicable current identity checks. |
| 07.04–07.05 | Trusted capability attributes, risk/approval policy and final decision semantics. |
| 08.01–08.05 | Maintain applicable restrictions through review, authority, admission and outcome handling. |
| 09 | Credential scope must not exceed authorized execution intent. |
| 10, 12, 13 | Authoritative state, minimized decision evidence and deterministic multi-principal validation. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-07.01-01 | Valid operator and delegated scope | Eligible under all applicable conditions; remaining gates still apply. |
| V-07.01-02 | Resource outside delegation | Denied. |
| V-07.01-03 | Unauthorized agent tool | Denied. |
| V-07.01-04 | Administrator role asserted in arguments | No escalation. |
| V-07.01-05 | Schema-valid prohibited argument | Denied. |
| V-07.01-06 | Governance administrator without tool permission | No automatic tool access. |
| V-07.01-07 | Another principal's task identifier | Unauthorized lifecycle access denied. |
| V-07.01-08 | Approval for otherwise prohibited operation | No privileged dispatch. |
| V-07.01-09 | Missing or untrusted mandatory attribute | Fail closed. |
| V-07.01-10 | Caller target label contradicts trusted mapping | No unauthorized dispatch. |

---

# ADR-07.02 — Policy Decision Point / Policy Enforcement Point Architecture

**Status:** Accepted  
**Selected:** B — Centralized OPA PDP with Distributed Application PEPs  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 02–04, 06–13

## Context and problem

A policy decision is not itself an enforcement boundary. Gateway authentication or a favorable OPA response cannot guarantee that Broker dispatch is authorized. The accepted architecture distinguishes the Governance authority-establishment role from the Broker's independent privileged execution boundary. We need consistent contextual evaluation, explicit enforcement responsibilities and safe revalidation across time-spanning operations, without adding unnecessary policy engines or infrastructure.

PDP denotes policy decision point; PEP denotes policy enforcement point; PAP denotes policy administration point; PIP denotes policy information point. These are logical responsibilities, not a requirement for four deployments.

## Alternatives considered

| Option | Technical approach | Security / reliability | Complexity / performance | Operations / local Docker fit |
|---|---|---|---|---|
| A — Governance-mediated centralized PDP | One OPA accessed through Governance; Broker independently verifies authority and requests applicable revalidation through Governance | Central consistency; additional Governance dependency; independence possible with authoritative verification | Low–medium complexity; potential extra network hop | Low overhead; excellent footprint, good product fit |
| **B — Central PDP/distributed PEPs (accepted)** | One OPA shared by Governance and Broker for applicable evaluations; independent receiving-boundary enforcement | Consistent policy source, independent dispatch enforcement; shared PDP trust/failure dependency remains | Medium complexity; bounded direct evaluation calls | Moderate overhead, low resource footprint; excellent fit |
| C — Distributed OPA instances | Separate Governance/Broker OPA runtimes with controlled common policy distribution | Better isolation of some process faults; revision skew and revocation risks | High complexity; potentially lower co-located evaluation latency | Higher resource/maintenance overhead; feasible but disproportionate in V1 |

A Gateway-only enforcement design is excluded by ADR-02.02 and INV-07. Independent enforcement does not require a separate engine per application. All comparisons are qualitative.

## Accepted decision

1. Deploy **one shared OPA service** as the contextual PDP in the local Compose product. Preserve Gateway, Governance and Broker as separate core application deployments. Do not introduce a new authorization microservice or sidecar fleet.
2. Gateway enforces authenticated endpoint access, admission, supported protocol processing and governed operation outcome handling. It coordinates contextual authorization through Governance; direct Gateway-to-OPA access is not required by default. Gateway is not the ultimate source of execution authority.
3. Governance owns trusted contextual input coordination, registry/eligibility integration, policy and risk coordination, review eligibility, administrative authorization and constrained authority establishment. Compatible functions remain inside the accepted modular monolith.
4. Broker is an independent execution PEP. It establishes applicable authenticated caller/initiating context, exact intent binding, current authority, mandatory review validity, consumption/admission conditions, scoped credentials and required evidence before privileged dispatch. It obtains authoritative context through legitimate owner contracts and directly evaluates applicable dispatch policy against the shared OPA where required. A caller assertion, identifier, valid machine token or unverified favorable decision is insufficient.
5. Separate configurable policy evaluation from application invariants. OPA does not authenticate the incoming HTTP request, acquire credentials, mutate approval state, consume authority, perform atomic business transitions or execute tools. Application PEPs validate policy responses and enforce applicable restrictions, including unknown mandatory constraint rejection.
6. Apply operation-specific evaluation at discovery, invocation, applicable review, authority revalidation, dispatch and subsequent lifecycle access. These are logical security checks, not a fixed number of OPA calls. Deferred or reviewed work must establish applicable current authority rather than rely on historical eligibility.
7. Restrict OPA evaluation access to applicable trusted workloads. Separate evaluation privileges from policy administration and data mutation. Agent and protected-server workloads do not require OPA connectivity; Gateway does not receive policy modification privileges. Ordinary Governance and Broker evaluation paths must not have unrestricted policy write authority. Concrete network, transport and OPA management access controls remain implementation obligations under Domain 11 and 07.03.
8. Apply path-specific fail-safe behavior. Required policy, context, authoritative state or mandatory evidence failures block affected new authorization/admission. No fallback to cached unverified allows, model assertions, broad credentials or direct upstream routes. Unrelated paths may continue only when their complete security and correctness requirements hold.
9. Preserve typed distinctions between explicit policy denial, undefined/malformed/incompatible policy response, dependency failure, pending lifecycle outcomes and confirmed/uncertain external effects. No universal HTTP error mapping is mandated.
10. Preserve authoritative admission ordering and required pre-effect evidence under ADR-02.05. A direct policy evaluation alone does not solve revocation races or provide atomic consumption. Authority format, exact dispatch and transaction mechanism remain Domains 08 and 10 decisions.

### Logical topology

```mermaid
flowchart TD
    A[Agent or MCP client] --> G[Gateway PEP]
    G --> C[Governance PEP]
    C --> P[Trusted attribute resolution]
    P --> K[Keycloak]
    P --> DB[(PostgreSQL)]
    C <--> O[Shared OPA PDP]
    C -->|Constrained authority| B[Broker PEP]
    B -->|Authoritative context and validity| C
    B <-->|Applicable dispatch policy| O
    B --> V{Independent verification and admission}
    V -->|Invalid| N[Block dispatch]
    V -->|Valid| E[Controlled execution path]
    E --> S[Vault]
    E --> M[Protected MCP server]
```

Responsibility view only. Exact call sequence, credential/evidence ordering, network edges and database ownership are not finalized here. The shared OPA engine remains a common trust and failure dependency; this topology is not protection against arbitrary compromise of trusted OPA or the host.

### Failure semantics

| Condition | Required behavior |
|---|---|
| OPA unavailable or evaluation timeout | Block affected decisions requiring evaluation; bounded deadline, explicit dependency failure. |
| Undefined, malformed or unknown required result | Fail closed; distinguish evaluation/contract failure from explicit policy denial. |
| Governance unavailable | Block paths needing authoritative governance context. |
| PostgreSQL unavailable | Block required authoritative transitions or mandatory evidence-dependent paths. |
| Vault unavailable | Block credential-dependent execution; independently eligible discovery/status may remain usable. |
| Ollama unavailable | Deterministic MCP clients may continue where their own requirements hold. |
| Ordinary telemetry unavailable | May degrade independently if mandatory durable evidence requirements remain satisfied. |
| External operation already dispatched | Preserve accurate outcome/uncertainty handling; no fictional rollback or unsafe replay. |

## Rationale and consequences

B provides centralized policy consistency and distributed enforcement without the operational cost of distributed engines. Direct Broker evaluation of applicable dispatch policy avoids relying exclusively on a Gateway or Governance assertion, while preserving Governance's authority ownership. It does not remove Broker dependency on authoritative state, nor prove independent security if the trusted PDP is compromised. Benefits include a bounded runtime footprint, testable enforcement points and coherent policy revisioning. Costs include typed context and decision contracts, multiple enforcement paths, OPA access controls and dependency latency. Mitigate through narrow evaluation interfaces, consistent provenance checks, bounded calls, fail-safe readiness and deterministic bypass tests.

| Follow-on ADR | Required consequence |
|---|---|
| 02.01–02.05 | Preserve three deployments, authenticated contracts, trusted context and path-specific failures. |
| 03.02–03.05 | Operation-oriented enforcement, explicit adapters, worker revalidation and typed outcomes. |
| 06.02–06.04 | Independent workload authentication and applicable current identity evidence. |
| 07.03 | Consistent versioned evaluation contracts and controlled activation. |
| 08.02–08.04 | Independent verification, exact binding, consumption and admission ordering. |
| 11.02–11.03 | Restricted evaluation/administration reachability and protected transport. |
| 12–13 | Policy timing, decision evidence, dependency fault and PEP bypass tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-07.02-01 | Fabricated Gateway allow | Broker does not dispatch. |
| V-07.02-02 | Agent attempts policy modification | No mutation. |
| V-07.02-03 | Broker attempts unauthorized policy administration | Rejected. |
| V-07.02-04 | OPA stopped | Affected protected dispatch blocked. |
| V-07.02-05 | Undefined or malformed policy result | Fail closed. |
| V-07.02-06 | Delegation revoked during review | Subsequent unauthorized admission blocked. |
| V-07.02-07 | Equivalent trusted input, purpose and policy revision across evaluators | Compatible decisions. |
| V-07.02-08 | Arguments altered after authorization | Rejected. |
| V-07.02-09 | Vault outage during otherwise authorized discovery | Discovery remains available if all its own requirements hold. |
| V-07.02-10 | Increased policy latency | Bounded deadlines and safe outcomes. |
| V-07.02-11 | Valid workload token without execution authority | No privileged dispatch. |

---

# ADR-07.03 — Policy Representation, Versioning, Distribution & Evaluation

**Status:** Accepted  
**Selected:** B — Versioned Policy-as-Code with Authoritative Runtime Context and Controlled Activation  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 01–04, 06–13

## Context and problem

Policy selection alone does not establish a trustworthy policy lifecycle. Rego logic, relatively static configuration, mutable delegation and registry state, and per-operation context change at different rates. A healthy OPA process may lack the required policy or continue evaluating a previously loaded bundle after an unsuccessful update. Historical eligibility must not silently survive a restrictive change when new admission requires current authority. The architecture needs reproducible policy artifacts, explicit activation and freshness semantics, and traceable decision contracts without a general-purpose policy management platform.

## Alternatives considered

| Option | Technical approach | Security / reliability | Complexity / performance | Operations / local Docker fit |
|---|---|---|---|---|
| A — Static repository-managed Rego | Controlled image or read-only artifact loading; runtime attributes supplied by application | Small management surface; straightforward reproducibility, coarse update lifecycle | Low complexity; efficient loaded evaluation | Low overhead; excellent local fit, less explicit activation/revision lifecycle |
| **B — Versioned hybrid Policy-as-Code (accepted)** | Repository Rego and immutable local bundles, authoritative dynamic input, controlled release/activation and revision-aware evaluation | Strong policy traceability and separation of state; activation/admission races require controls | Medium complexity; bounded evaluation; no extra runtime cache | Moderate overhead; excellent local fit |
| C — Dynamic database-managed policy administration | Runtime authoring, validation, version storage, generation and hot distribution | Rich management; expanded write surface, synchronization and rollback risks | High implementation complexity; loaded evaluation remains efficient | High overhead; feasible locally but disproportionate for bounded V1 |

Comparisons are qualitative. All options require trusted policy provenance and fail-safe authorization.

## Accepted decision

1. Maintain modular **Rego Policy-as-Code in version control**. Organize rules around authorization capabilities and shared permission/constraint concepts, not per-user executable modules or hard-coded demonstration scenarios. Keep policy and static non-secret configuration reviewable and testable.
2. Package policy logic and relatively static policy configuration into **immutable versioned OPA bundle artifacts**. Use controlled local deployment/activation in V1. No always-running remote bundle distribution service, policy registry, arbitrary Rego editing API, GitOps controller or message infrastructure is required.
3. Separate policy logic, versioned configuration data, authoritative dynamic governance state and per-evaluation input. Governance-owned PostgreSQL-backed state supplies changing grant, registry and resource attributes through legitimate application contracts. OPA is not the authoritative transactional database; changes to mutable grants need not rewrite Rego. Exact persistence ownership and schemas remain Domain 10 decisions.
4. Use explicit typed JSON input/output contracts through OPA's evaluation interface. Include evaluation purpose, applicable verified principal/delegation, trusted tool/resource context, validated operation attributes and necessary freshness context. Validate required fields, supported versions, outcomes and mandatory constraints. Missing, undefined, malformed or incompatible decisions fail safely. Detailed final risk and decision obligations remain 07.05.
5. Keep evaluation deterministic for declared inputs and policy revisions, bounded in time and input size, and free of arbitrary external network lookups as a V1 policy design. Resolve required authoritative attributes before evaluation. Do not pass raw bearer credentials, Vault secrets, unnecessary personal data, raw prompts or unbounded resource collections to the PDP. Trusted time is supplied where relevant; do not trust caller timestamps.
6. Distinguish source revision, artifact content identity, authorized active release, evaluation contract version and relevant dynamic governance/tool revisions. Record sufficient evidence to identify the actual policy evaluated and applicable mutable authority context. Do not assume that a Git commit or a favorable Boolean establishes complete authorization provenance. Obtain trustworthy actual loaded revision evidence rather than accepting a caller-supplied revision label. Exact metadata fields and revision reporting mechanism require implementation qualification.
7. Require artifact provenance/integrity verification, candidate validation, explicit authorized activation, verification of actual active policy and security readiness, and attributable activation/rollback history. OPA-native bundle signing is an optional enhancement, not a mandatory new PKI; controlled immutable artifacts and verified content identity must meet the defined trust model. A digest without trusted expected identity/provenance is insufficient.
8. Distinguish staged candidate from currently authorized active release. Failed staging does not itself invalidate the existing authorized release; a required revision mismatch or absence of required policy blocks affected admissions. A process health check is not policy readiness. Do not silently continue a superseded release as a fallback. Rollback is an explicit authorized activation event followed by applicable fresh checks, not implicit permissive downgrade.
9. Coordinate restrictive policy activation and security-critical admission through a defined authoritative ordering. A simple controlled gate on affected new admissions during activation is the recommended local approach. It must account for in-flight admissions, not just new HTTP arrivals. Subsequent protected admission cannot rely on authority invalidated before its defined admission boundary. Applicable current policy, registry, delegation and identity conditions must be established at that boundary. Exact fencing, locking, authority representation and transaction mechanisms remain Domains 08 and 10 decisions.
10. Revalidate applicable authorization for reviewed, deferred and dispatch-bound operations. Approval and previous eligibility cannot compensate for current prohibition. A policy evaluation immediately before dispatch is not by itself a complete TOCTOU solution. Already admitted or externally dispatched work follows the later lifecycle contract; policy change is not proof of cancellation, rollback or absence of effects. No distributed ACID or exactly-once external effects claim is made.
11. Start V1 **without a reusable positive invocation decision cache**. Preserve OPA's loaded immutable policy/data, existing accepted identity-key rules and only exposure-safe non-authoritative metadata caching. Evaluate current contextual discovery eligibility without unsafe cross-principal reuse. Required dispatch checks and dynamic authority freshness cannot be replaced by historical favorable results. Any later positive authorization cache requires explicit revision with enforceable freshness/invalidation semantics and measured need; no Redis or distributed authorization snapshot platform is introduced.
12. Use native OPA policy tests alongside existing application and integrated validation. Preserve application-owned mandatory durable evidence; OPA decision logs and identifiers, where configured, are supplementary diagnostics, not substitutes. Minimize and mask sensitive input/results. Exact log export, audit schema, retention and integrity controls belong to Domain 12.

### Policy information ownership

| Category | Examples | Logical owner |
|---|---|---|
| Policy logic | Rego rules, permission composition | Version-controlled source |
| Static configuration | Role-permission mappings, static constraint definitions | Versioned bundle |
| Dynamic governance state | Delegation grants, tool enablement, mutable resource assignments and restrictions | Governance and authoritative durable storage |
| Per-operation input | Verified principals, exact operation and current applicable attributes | Trusted evaluating application |
| Activation | Authorized artifact identity and current release | Controlled policy deployment/administration workflow |
| Evidence | Actual evaluated release, relevant state revisions and decision references | Owning application evidence contract |

### Logical release and evaluation model

```mermaid
flowchart TD
    R[Repository Rego and configuration] --> T[Validate and test candidate]
    T --> B[Immutable versioned bundle]
    B --> A[Controlled activation and verification]
    A --> O[OPA PDP]
    K[Keycloak evidence] --> C[Trusted context construction]
    D[(Authoritative governance state)] --> C
    C -->|Typed current input| O
    O -->|Typed decision and actual revision evidence| P[Application PEPs]
    A --> G[Admission readiness and revision gate]
    G --> P
    P --> E[Correlated minimized evidence]
```

Logical view only. Does not mandate a new deployment, exact bundle loader, direct shared database access, management endpoint, signature format or transaction algorithm.

### Illustrative evaluation contract (not normative wire schema)

```json
{
  "input": {
    "contract_version": 1,
    "evaluation_purpose": "invocation",
    "invocation_id": "inv-001",
    "principal": {
      "human_subject": "user-001",
      "roles": ["operator"],
      "agent_id": "demo-agent",
      "client_id": "agent-mcp-client"
    },
    "delegation": {
      "grant_id": "grant-001",
      "active": true,
      "allowed_tools": ["operations.restart_workload"],
      "allowed_environments": ["staging"]
    },
    "operation": {
      "kind": "tool.invoke",
      "tool_id": "operations.restart_workload",
      "arguments": {"grace_period_seconds": 10}
    },
    "resource": {"id": "payment-service", "environment": "staging"},
    "tool": {"enabled": true, "trusted": true, "revision": 4}
  }
}
```

The example deliberately abbreviates issuer-qualified identity, workload provenance, resource scope and other mandatory context. It is not a complete authorization input. The application must establish the grant's validity and actual target identity; `active` and other trusted attributes are not caller assertions.

```json
{
  "result": {
    "contract_version": 1,
    "eligible": true,
    "policy_revision": "policy-2026-001",
    "reason_codes": ["ROLE_ENTITLED", "DELEGATION_SCOPE_MATCH", "RESOURCE_SCOPE_MATCH"],
    "constraints": {"allowed_environment": "staging"}
  }
}
```

Illustrative eligibility response only, not a complete policy result or execution permit. The actual revision evidence must correspond to the loaded policy. The final decision outcomes, obligations and reason taxonomy remain 07.05; authority representation remains Domain 08.

### Activation and lifecycle behavior

| Situation | Required behavior |
|---|---|
| Revision 12 authorized and active; revision 13 only staged | Revision 12 remains applicable subject to all current constraints. |
| Candidate invalid | Reject activation and record outcome. |
| Revision 13 required but engine still serves 12 | Block affected admissions. |
| Revision 13 verified active | New applicable evaluations/admissions follow revision 13. |
| Previously eligible request awaiting review becomes forbidden | Historical decision cannot authorize new prohibited admission. |
| Dynamic delegation revoked with no bundle change | No subsequent admission under invalid grant, subject to authoritative ordering. |
| Operation already dispatched | Preserve actual outcome and uncertainty; no automatic rollback claim. |
| Authorized rollback | Explicit activation, verification and fresh applicable evaluations. |
| Engine restarts without required bundle | Not security-ready for affected paths. |

### Evidence and performance considerations

Correlate invocation, evaluation purpose and decision reference, stable principal references, actual policy release/artifact identity, relevant dynamic state/tool revisions, applicable constraints/reason codes, timestamps and timing, and linked review/authority/execution references where relevant. Store only evidence needed for the security contract; do not indiscriminately persist input JSON or tool output. Separate policy latency from identity lookups, governance processing, upstream tool duration, human review and inference. Numeric limits remain provisional until calibrated under ADR-01.05.

## Rationale and consequences

B retains the reproducibility of A and adds explicit policy revision, controlled activation and dynamic context ownership without C's arbitrary runtime policy-authoring surface. A single shared PDP simplifies rollout consistency, but does not eliminate admission races or the need to verify actual policy identity. Benefits include reviewable policy changes, focused regression tests, auditable decisions, and no additional runtime service. Costs include release validation, revision metadata, activation coordination, typed contracts, and authoritative context lookups. Risks include stale loaded bundles, untrusted artifacts, incompatible decisions, incomplete dynamic context, sensitive decision logs and activation/admission races. Mitigate through verified immutable releases, fail-safe readiness, authoritative ordering, explicit compatibility checks, minimized evidence and integrated fault tests.

| Follow-on ADR | Required consequence |
|---|---|
| 01.04–01.05 | Reproducible policy release, activation and rollback; calibrated performance evidence. |
| 02.04–02.05 | Stable decision references, revision-aware freshness and authoritative transitions. |
| 03.03–03.05 | Explicit policy interfaces, validation and safe dependency errors. |
| 07.04–07.05 | Trusted registry revisions and complete decision/obligation semantics. |
| 08.02–08.04 | Policy freshness and revision ordering at authority validation/admission. |
| 10 | Dynamic governance persistence ownership, concurrency and activation-related authoritative state. |
| 11 | Immutable artifact packaging and protected OPA evaluation/management interfaces. |
| 12 | Minimized durable decision/activation evidence and diagnostic correlation. |
| 13 | Rego tests, activation/rollback, race, fault and contract tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-07.03-01 | Valid policy bundle deployed | Intended revision verified security-ready. |
| V-07.03-02 | Invalid Rego candidate | Activation rejected. |
| V-07.03-03 | Modified or untrusted artifact | Rejected. |
| V-07.03-04 | OPA running without required policy | Affected protected admission blocked. |
| V-07.03-05 | Actual active revision differs from required revision | Affected admission blocked. |
| V-07.03-06 | Restrictive change during pending approval | Historical allow cannot authorize forbidden new admission. |
| V-07.03-07 | Delegation revoked without bundle change | Subsequent unauthorized admission blocked. |
| V-07.03-08 | Authorized rollback | Explicit activation and attributable evidence; applicable fresh checks. |
| V-07.03-09 | Unknown mandatory response constraint | Safe rejection. |
| V-07.03-10 | Revision changes concurrently with admission | Defined authoritative ordering holds; test both orderings. |
| V-07.03-11 | Inspect OPA and application logs | No prohibited credentials or sensitive payloads. |
| V-07.03-12 | Representative policy cases | Deterministic expected outcomes under declared inputs/revision. |
| V-07.03-13 | OPA restarts | No unsafe readiness or authorization fallback. |

---

# 4. Cross-slice integration and compatibility

```mermaid
flowchart TD
    A[Agent or deterministic MCP client] --> G[Virtual MCP Gateway PEP]
    G --> C[Governance Service PEP]
    C --> O[Single shared OPA PDP]
    C --> D[(Authoritative governance state)]
    K[Keycloak] --> C
    C --> H{Applicable governance outcome}
    H -->|Forbidden or invalid| N[No privileged dispatch]
    H -->|Review required| R[Bound review and revalidation]
    H -->|Eligible without review| E[Constrained authority]
    R --> E
    E --> B[Independent Broker PEP]
    B --> O
    B -->|Authoritative validity contract| C
    B --> V{All applicable checks and admission satisfied?}
    V -->|No| N
    V -->|Yes| S[Scoped credential and controlled dispatch path]
    S --> M[Protected MCP servers]
    S --> W[Vault]
    P[Verified policy bundle] --> O
```

Illustrative logical path, not final lifecycle, interface or network specification. Any invalid review or failed revalidation prevents authority establishment. All applicable credential, consumption, evidence and admission requirements must hold before privileged dispatch regardless of simplified arrow ordering. No direct agent/Gateway protected-server path is authorized.

## 4.1 Traceability

| Foundation | Contribution of this batch |
|---|---|
| INV-01–INV-04 | Trusted context, intersected applicable permissions and deny-by-default enforcement. |
| INV-05–INV-07 | Separate discovery and invocation, approval cannot elevate permission, independent Broker enforcement. |
| INV-08–INV-09 | Restricted policy/dispatch interfaces and credential separation; actual network containment still requires Domain 11. |
| INV-10–INV-12 | Typed dependency/denial/effect outcomes, minimized revision-aware evidence and protocol-aware enforcement. |
| INV-13–INV-14 | Deterministic independent validation and explicit host/common-PDP trust limits. |
| UC-01–UC-05 | Governed discovery, exact authorization, denial, review and approval misuse prevention. |
| UC-06–UC-08 | Fail-safe dependency handling, enforceable paths and correlated investigation evidence. |
| FR-01–FR-15, SEC-01–SEC-14 | Existing mandatory baseline remains binding; this batch refines authorization-related mechanisms without replacing requirements. |
| ADR-01.05 | Security/protocol hard gates and calibrated local measurements; no unsupported HA or numeric claims. |

## 4.2 Combined validation approach

- Native OPA policy tests: rule composition, missing inputs, default deny, resource/argument constraints and regression coverage.
- xUnit: trusted input construction, response compatibility, application invariants and enforcement-path tests.
- Testcontainers: actual OPA evaluation, active revision verification, PostgreSQL-backed authoritative changes and dependency failures.
- Python scenario runner and independent deterministic MCP client: forged assertions, hidden tools, cross-principal lifecycle access, revocation during review, activation races, replay and alternate-path attempts.
- Demonstration agent: genuine governed capability usage and adversarial behavior without treating model cooperation as security proof.

Domain 13 owns executable fixtures, test allocation, reporting and operational qualification. All 34 numbered validation requirements above are outstanding. Known mandatory security failures cannot be waived; distinguish passed, failed, skipped and inconclusive evidence.

## 4.3 Explicit non-decisions and qualification blockers

| Topic | Owning ADR / remaining work |
|---|---|
| Tool registry trust lifecycle, ownership, metadata integrity and disablement details | 07.04 |
| Risk taxonomy, final allow/deny/approval-required semantics, obligations and separation-of-duties policy | 07.05 / 08.01 |
| Human review state machine and interaction | 08.01 |
| Intent canonicalization, request integrity and execution authority format | Domain 08 |
| Exact admission fencing, atomic consumption, concurrency ordering, dispatch and recovery | Domains 08 and 10 |
| Vault workload authentication, credentials and lease/rotation details | Domain 09 |
| Persistence entities, schema, ownership, migrations and transactions | Domain 10 |
| Docker networks, OPA management isolation and transport protection | Domain 11 |
| Evidence schema, integrity, retention and telemetry integration | Domain 12 |
| Exact OPA version, artifact format/loader, actual revision reporting and security configuration | Implementation qualification within accepted 07.03/11 boundaries; material changes require ADR revision |
| Numeric latency, resource and availability targets, test execution methodology | 01.05 calibration / Domain 13 |

The accepted options establish a single shared OPA runtime, applicable direct Broker evaluation, immutable local bundles with controlled activation and no reusable positive invocation decision cache in V1. They do not mandate hot reload, remote bundle services, bundle-signing PKI, specific Rego package names, DTO fields, roles, endpoints or repository subdirectories. The exact safe admission/activation coordination remains a security-critical implementation dependency, not a solved concurrency guarantee.

## 4.4 Technical implementation references

The following official OPA documentation is a reference for implementation qualification, not a version pin or evidence of completed testing:

- https://www.openpolicyagent.org/docs/deploy
- https://www.openpolicyagent.org/docs/management-bundles
- https://www.openpolicyagent.org/docs/rest-api
- https://www.openpolicyagent.org/docs/policy-testing
- https://www.openpolicyagent.org/docs/management-decision-logs

Reference URLs and actual runtime capabilities must be qualified against the selected OPA release during implementation. No new external runtime service is implied.

## 5. Batch completion

| Slice | Status |
|---|---|
| 07.01 | Accepted — B |
| 07.02 | Accepted — B |
| 07.03 | Accepted — B |
| 07.04 | Open |
| 07.05 | Open |

**Domain 07: 3/5 accepted. Overall project: 36/63 accepted (57.1%); 27 remain open.** Domains 01–06 remain complete. ADR-000 remains Proposed. No previous record is superseded, and no unrelated decision is finalized. This is an architecture record, not an implementation or security qualification report.

**Next evaluation batch:** ADR-07.04 — Tool registry trust lifecycle, ownership, exposure and metadata integrity; ADR-07.05 — Risk classification, allow/deny/approval-required and guarantees.

---

## Part II — Newly accepted batch ADR-07.04–07.05

# ADR-07 — Tool Registry Trust & Risk Governance (Batch 07.04–07.05)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — owner explicitly selected B/B without architectural modifications  
> **Decision date:** 2026-11-27  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants binding)  
> **Predecessors:** All 36 previously accepted slices, including Part I of this record  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding

## 0. Decision summary and compatibility review

| Slice | Accepted option | Decision |
|---|---|---|
| 07.04 | **B — Revisioned Trust Lifecycle with Controlled Reconciliation and Quarantine** | Governance owns authoritative server/capability trust and immutable approved contracts; scoped Broker observations, bounded reconciliation, conservative quarantine and controlled trust transitions preserve exposure and dispatch integrity. |
| 07.05 | **B — Deterministic Contextual Risk Classification with Mandatory Policy Obligations** | Use approved baseline risk and monotonic contextual escalation, restrictive decision composition, explicit deny/allow/approval-required outcomes, independently eligible human review and mandatory obligation enforcement. |

The owner accepted both recommended options without architectural modifications and instructed that all five Domain 07 slices be consolidated in one Markdown file, retaining the original 07.01–07.03 batch unchanged. These remain separate decisions. No prior normative decision is rewritten. No conflict requiring predecessor revision was identified. Examples, field names, state labels, diagrams and suggested libraries are explanatory unless a normative statement explicitly selects their semantics.

### 0.1 Source records

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` and `ADR-01-domain-operational-model-quality-attributes.md` — complete 01.01–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` and `ADR-02-domain-system-architecture-communication-context-reliability.md` — complete 02.01–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete 03.01–03.05.
- `ADR-04-domain-mcp-protocol-integration-complete.md` — complete 04.01–04.08; particularly 04.03 and 04.05.
- `ADR-05-domain-ai-agent-local-inference-complete.md` — complete 05.01–05.06.
- `ADR-06-domain-identity-authentication-delegation-complete.md` — complete 06.01–06.04; particularly 06.03 and 06.04.
- `ADR-07-domain-authorization-policy-tool-governance.md` — original accepted 07.01–07.03, reproduced in Part I.
- Domain 07.04–07.05 evaluation and explicit owner B/B confirmation in the project conversation.

Current completion indexes of merged records govern over historical status statements. Source files and prior decisions remain unchanged.

### 0.2 Binding compatibility

| Predecessor | Required compatibility |
|---|---|
| 01.01–01.03 | Bounded curated product, explicit actors, UC-01–UC-08, FR-01–FR-15 and SEC-01–SEC-14. |
| 01.04–01.05 | Reproducible controlled administration; path-specific security readiness; hard security/protocol gates; numeric targets provisional. |
| 02.01–02.02 | Separate Gateway, Governance and Broker; no Gateway assertions substitute for independent Broker enforcement. |
| 02.03–02.05 | Authenticated versioned HTTP/JSON; layered identity and immutable intent; authoritative transitions, fail-safe dependencies and explicit uncertainty. |
| 03.01–03.03 | Responsibility-aligned modular applications; SDK pipeline; authoritative module ownership and legitimate contracts. |
| 03.04–03.05 | Native hosted processing where needed, committed durable responsibility, typed outcomes, bounded operation controls and safe cancellation/retries. |
| 04.01–04.03 | Governed virtual MCP server, bounded revision profiles, scoped Broker discovery, curated approved contracts and context-sensitive exposure. |
| 04.04–04.05 | Bounded authorized platform resources, validated exact intent, trusted routing, independently governed result disclosure and effect/delivery distinction. |
| 04.06–04.08 | Stateless Streamable HTTP, bounded modern Tasks and pre-execution form elicitation; no session-derived authority or approval by clarification. |
| 05.01–05.06 | One bounded demo agent, host-native Gemma 4 E4B, controlled MCP adapter, bounded memory/workflow/guardrails; backend owns authority. |
| 06.01–06.02 | Normalized issuer-qualified humans and distinct workload identities; independent recipient-specific authentication. |
| 06.03–06.04 | Authoritative bounded delegation, no token passthrough, risk-aware online/current identity evidence and required deferred-dispatch checks. |
| 07.01 | Intersection of coarse role, contextual, resource, tool, agent/client and delegation restrictions. |
| 07.02 | One shared OPA PDP, distributed PEPs, applicable direct Broker evaluation; no unrestricted policy modification. |
| 07.03 | Immutable local versioned Rego bundles, authoritative mutable state, typed deterministic inputs/results, controlled activation, no reusable positive invocation decision cache. |

### 0.3 Fixed technologies, security invariants and constraints

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native Ollama with Gemma 4 E4B; Keycloak; OPA plus application-level policies; PostgreSQL; HashiCorp Vault; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana; Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime services and representative workloads except Ollama run in Docker. Host development/test tools are permitted. No cloud, Kubernetes, general-purpose inference gateway, public MCP federation, unrestricted host administration or enterprise tenancy. No new mandatory runtime service is introduced. New dependencies require explicit recorded justification and qualification.

All ADR-000 INV-01–INV-14 remain binding: no model-derived authority; authenticated principal/delegation; least privilege; deny by default; discovery distinct from invocation authorization; exact request-bound approval; independent Broker verification; bypass resistance; credential separation; explicit uncertain outcomes; minimized correlated evidence; supported MCP correctness; deterministic independent tests; and explicit host trust boundary. Docker segmentation and content digests alone do not prove containment or behavior. Compromised host, privileged administrator and kernel remain outside the agent-containment claim. Single-host Compose is not HA. Comparative assessments are qualitative, not measured results.

---

# ADR-07.04 — Tool Registry Trust Lifecycle, Ownership, Capability Exposure & Metadata Integrity

**Status:** Accepted  
**Selected:** B — Revisioned Trust Lifecycle with Controlled Reconciliation and Quarantine  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 01–05, 06–13

## Context and architectural problem

ADR-04.03 already fixes curated Governance-owned enrollment, scoped Broker-side discovery, approved capability representations, stable identities, revisioned contracts and contextual exposure. ADR-04.05 fixes validated intent and trusted routing. Discovery only establishes an upstream claim that a tool exists. It does not establish its trustworthiness, behavior, actual resource scope, idempotency or permission to execute. An upstream server can add fields, change descriptions, schemas or routes, remove a tool, or change behavior without any metadata change. An approved revision must not silently expand with observations. Server enrollment, capability approval, operational enablement, exposure and dispatch authority must remain separate.

The registry needs controlled lifecycle changes, attributable ownership, bounded reconciliation and safe behavior during drift, outage, disablement and concurrent protected admission, without becoming a separate supply-chain or federation platform.

## Alternatives considered

| Option | Technical design | Security / reliability | Complexity / performance | Operations / local Docker fit |
|---|---|---|---|---|
| A — Administrator-Managed Manual Trust Lifecycle | Explicit enrollment and review; manual refresh/reconciliation with required invocation-time trust checks | Can comply; delayed proactive drift detection and human-dependent maintenance | Low–medium complexity; low background overhead; mandatory checks still apply | Low initial cost, recurring manual effort; excellent local fit |
| **B — Revisioned Trust Lifecycle with Controlled Reconciliation and Quarantine (accepted)** | Immutable approved contracts, candidate observations, distinct trust/enablement, bounded reconciliation and conservative quarantine | Strong trust separation and drift handling; fail-safe applicability and explicit invalidation required | Medium complexity; bounded background work and authoritative lookup costs; no live fan-out by default | Moderate overhead; excellent local fit; no new service |
| C — Deployment-Attested Registry with Continuous Verification | Signed manifests, deployment identities, artifact/attestation validation and automated reconciliation | Stronger potential provenance; larger trust-root and revocation surface; signatures do not prove behavior | High complexity; variable verification and storage overhead | High operational burden; feasible but disproportionate for bounded V1 |

All alternatives require mandatory invariants, independent Broker enforcement and current applicable trust. None establishes behavioral trust merely through metadata equality. A fully automatic trust-on-discovery model is excluded by accepted 04.03.

## Accepted decision

1. Retain the **Governance-owned authoritative server and capability registry** as a module of the existing Governance modular monolith. Authorized administrators perform enrollment, trust approval, enablement/disablement, restoration and retirement through attributable workflows. Broker owns scoped upstream metadata observation and independent route/contract applicability verification. Gateway owns client-facing representation, not independent trust authority. No new registry service or independent authoritative Gateway catalog.
2. Distinguish server enrollment/trust, stable capability identity, approved capability revision trust, operational enablement, applicable contract freshness and contextual exposure/invocation permission. A trusted server does not automatically confer trust on all its tools. Invalid server enrollment prevents affected protected dispatch even if a capability revision remains historically approved.
3. Maintain explicit trust lifecycle semantics: unapproved candidate, trusted approved revision, quarantined revision with unresolved trust concern, rejected candidate and retired capability/revision. Preserve enablement as a separate administrative dimension. Only trusted, enabled, applicable revisions can qualify for normal eligible exposure and invocation. A true enablement flag cannot override invalid trust. Exact state names, enum and schema are illustrative.
4. Require authorized explicit trust approval after bounded candidate validation. A material contract change creates a new candidate rather than modifying an approved contract in place. A previously approved revision may remain usable only if its safe current applicability is established. Reject or restrict unapproved expansions. Automated discovery and reconciliation cannot grant trust, activate a changed revision or restore quarantined trust without authorized review and validated evidence.
5. Maintain immutable approved contract revisions under stable logical capability identities. Bind applicable approved metadata, exposed and upstream operation names, enrolled server/routing references, schemas, semantic adapter/mapping revision, approved behavioral/risk attributes and relevant protocol/credential-scope requirements. Do not silently reassign a stable identity or mutate the meaning of approved intent. Keep changing enablement, quarantine, grants and other mutable authority state distinct from immutable contract identity. Exact fields, storage and canonical representations remain open.
6. Treat all upstream metadata as untrusted candidate content, including descriptions, titles, annotations, schema references and capability announcements. Preserve 04.03 supported schema/size/complexity validation and bounded approved representations. Do not treat descriptive hints or text as proof of safety, idempotency, risk or authority. Changed textual descriptions may be security relevant and require review; even approved descriptions remain untrusted model instructions.
7. Establish deterministic contract/metadata representations and collision-resistant content identity against trusted expected values. Distinguish metadata, mapping, workload and behavioral integrity. A digest match is not proof of intended deployment or effects. Exact canonicalization and digest algorithm contract, request binding and workload identity mechanisms remain coordinated with 08.02 and Domain 11. SHA-256 is an illustrative candidate, not a selected wire format. Preserve controlled enrollment/deployment, downstream credential scope and representative behavioral validation as complementary controls.
8. Acquire upstream metadata only through explicitly scoped, authorized Broker-side MCP operations against enrolled destinations, using appropriate workload identity/credentials and required evidence. A metadata path must not permit arbitrary URL selection, protected tool execution or unrestricted administration. Validate observations before their use; they do not establish new trust or execution authority.
9. Implement bounded controlled reconciliation at enrollment, explicit administrator refresh, startup/recovery, relevant trust or upstream failure, security-relevant revision changes and bounded periodic checks. Reuse existing native hosted processing where needed, rather than introducing a scheduler service or messaging infrastructure. Bound concurrency, work and dependency deadlines; exact frequency, observation validity/freshness windows and retry configuration remain qualification obligations. Ordinary discovery and invocation do not require universal live upstream `tools/list` fan-out.
10. Distinguish semantic-equivalent formatting changes from material or unresolved drift. New parameters, changed required fields or schemas, expanded scope, changed routes, missing expected tools and unverified server identity require appropriate restriction/review. Changes to risk annotations cannot reduce authoritative safeguards. Unexpected tools remain unapproved. When safe applicability cannot be established, restrict affected protected operations; use conservative quarantine for material drift or trust concerns. An isolated connectivity failure need not permanently quarantine a server; apply dependency-aware unavailability and freshness requirements.
11. Support controlled disablement, quarantine and retirement. Disablement intentionally withdraws ordinary capability availability; quarantine reflects a trust concern; retirement withdraws a revision/capability from normal future use. Authorized restoration requires validated evidence that the same approved contract is safely applicable; different material content requires a new candidate. Keep historical records for attribution under later retention requirements. Provisioning/reconciliation must not silently re-enable or overwrite security-sensitive transitions.
12. Expose only contextually eligible approved capability representations under the accepted MCP profiles and authoritative registry, trust, enablement and exposure policy. No unsafe stale personalized catalogs or cross-principal cursor leakage. Discovery may remain available during upstream outage only if its own exposure/freshness requirements are satisfied; suppress affected capability or fail safely otherwise. Discovery is not invocation authorization. Fabricated or hidden tool calls must independently satisfy all applicable invocation and exposure prerequisites; omission from discovery is not the sole enforcement mechanism.
13. Revalidate applicable registry trust, enablement, revision, mapping and current contract evidence during protected progression and independently at the Broker. Coordinate invalidation/disablement with authoritative dispatch admission so an invalidated revision cannot grant new admission after the defined authoritative transition. A previous approval, catalog or decision cannot compensate for invalid trust. Already admitted/dispatched operations follow later explicit lifecycle rules; do not assert external cancellation, rollback or absence of effects from registry change alone. Exact fencing and transaction mechanisms remain Domains 08 and 10.
14. Correlate attributable enrollment, candidate observations, validation, approval/rejection, revision activation, enablement, quarantine, restoration, retirement and relevant reconciliation failures with invocation/decision/dispatch evidence. Minimize sensitive metadata and never record privileged credentials. Preserve mandatory evidence readiness and ordinary telemetry distinction from 02.05. Detailed audit storage and retention remain Domains 10 and 12.

### Logical ownership and reconciliation

```mermaid
flowchart TD
    A[Authorized governance administrator] --> G[Governance registry module]
    G <--> DB[(Authoritative registry state)]
    T[Bounded reconciliation trigger] --> G
    G -->|Authorized metadata request| B[Broker scoped discovery]
    B <-->|Enrolled destination only| U[Protected MCP server]
    B --> O[Observed candidate metadata]
    O --> C[Validate and compare with approved revision]
    C --> D{Material or unresolved drift?}
    D -->|No| F[Refresh applicable observation evidence]
    D -->|Yes| Q[Restrict affected capability and record candidate]
    Q --> R{Authorized review and validation}
    R -->|Approved| V[Activate approved revision]
    R -->|Rejected or unresolved| X[Remain restricted]
    V --> G
    F --> G
    G --> P[Contextual exposure policy]
    P <--> PDP[Shared OPA]
    P --> GW[Gateway approved representation]
```

Logical responsibility view only; no fixed endpoint, schema, schedule, direct database access by Broker or transaction sequence is selected. Restriction of an affected revision depends on safe applicability; a new candidate does not independently invalidate every unrelated approved revision.

### Illustrative trust lifecycle

```mermaid
stateDiagram-v2
    [*] --> Candidate
    Candidate --> Trusted: Validate and authorize trust
    Candidate --> Rejected: Reject candidate
    Trusted --> Quarantined: Material drift or trust concern
    Quarantined --> Trusted: Authorized revalidation of same contract
    Quarantined --> Retired: Withdraw revision
    Trusted --> Retired: Authorized retirement
    Candidate --> Retired: Withdraw candidate
    Rejected --> Retired: Close candidate
    Retired --> [*]
```

Trust states express lifecycle semantics; enablement is separately controlled. New material content follows a new candidate revision. Diagram does not define exact persistence state transitions, concurrency algorithms or revision IDs.

### Effective registry eligibility

For normal protected invocation, all applicable predicates must hold: valid server enrollment AND trusted capability revision AND enabled capability AND current contract applicability. Then contextual permission, risk, mandatory review, authority, credentials, required evidence and independent admission still apply. Discovery has its own applicable exposure and freshness predicates; upstream availability alone does not determine exposure.

| Concern | Logical owner / trusted source |
|---|---|
| Stable identity, approved revision, trust and enablement | Governance registry |
| Candidate metadata observations | Scoped Broker integration, treated as untrusted observations |
| Administrative trust decisions | Authorized Governance administrative operations |
| Contextual exposure and invocation eligibility | Governance with shared OPA; independent receiving PEP checks |
| Client-facing definition | Gateway, derived from approved eligible representation |
| Actual route, mapping and revision verification | Broker under legitimate owner contracts |
| Durable records and transition concurrency | Owning applications using PostgreSQL; Domain 10 refines implementation |
| Credential access | Broker/Vault under accepted scope requirements |

### Illustrative drift treatment

| Observation | Required interpretation / safe treatment |
|---|---|
| Formatting/property order only | Equivalent only after deterministic representation establishes equivalence |
| Display title or description change | Assess approved metadata semantics; no automatic unreviewed exposure; description may carry injection |
| New argument or changed required arguments | Material candidate; no automatic expansion |
| Expanded resource scope or changed output schema | Material candidate and applicable validation |
| Changed upstream route | Approved mapping change required |
| Changed read-only, destructive or idempotency hint | Observation, not authority or proof of effects/retry safety |
| Unexpected new tool | Unapproved candidate |
| Missing approved tool or unverifiable server identity | Block affected execution if safe applicability cannot be established |
| Unchanged metadata but changed behavior | Digest alone insufficient; representative behavior tests and trusted deployment/credential controls remain required |

### Disablement and admission semantics

```mermaid
sequenceDiagram
    participant A as Agent
    participant G as Governance
    participant R as Registry
    participant H as Reviewer
    participant B as Broker
    A->>G: Request approved capability
    G->>R: Resolve current trusted revision
    R-->>G: Enabled and trusted
    G-->>A: Pending required review
    Note over R: Authorized disablement becomes effective
    H->>G: Review original request
    G->>R: Revalidate applicable trust and enablement
    R-->>G: Disabled
    G-->>H: Cannot establish new execution eligibility
    Note over B: No new admission under invalid authority
```

| Lifecycle position | Effect of applicable disablement/quarantine |
|---|---|
| Newly requested | No new eligible protected admission |
| Pending review | Cannot progress under invalidated trust |
| Approved, not admitted | Current checks prevent new invalid admission |
| Already admitted | Later defined authoritative ordering and lifecycle rules govern |
| Already dispatched | Continue outcome handling and applicable cancellation; no automatic reversal claim |
| Completed | Preserve history; independently authorize disclosure |

## Rationale and consequences

B directly extends 04.03 and 04.05, expresses the product's trust lifecycle and supports reproducible security evidence without a separate service. A can satisfy invariants but places more reliance on manual reconciliation; C adds trust roots, attestations and deployment verification infrastructure without a demonstrated V1 requirement. B adds focused domain complexity directly related to the product purpose rather than speculative infrastructure.

**Benefits:** immutable contract history; clear ownership; controlled metadata expansion; bounded drift detection; independent dispatch checks; explicit quarantine/disablement; reproducible negative tests and attributable operations.

**Costs / risks:** reconciliation load; stale observations; false-positive quarantine; untrusted metadata parsing; canonicalization errors; drift without metadata change; operator availability for restoration; races between activation, invalidation and admission; possible cross-principal exposure through stale catalog views.

**Mitigations:** bounded observations and workloads, approved representations, trusted references and independent applicability checks, no automatic trust escalation, path-specific failure classification, explicit authoritative ordering, controlled administration, versioned evidence and deterministic tests. Do not claim race freedom or behavioral integrity until qualified. Stronger deployment attestation remains a possible separately justified future extension.

### Downstream consequences

| ADR | Required consequence (mechanism open unless already accepted) |
|---|---|
| 02.04–02.05 | Immutable intent references and authoritative ordering of trust invalidation/admission. |
| 03.03–03.05 | Registry owns mutations and contracts; bounded hosted reconciliation and typed failure outcomes. |
| 04.03–04.05 | Approved definitions, supported schemas, exact mappings and independent applicability verification. |
| 04.06–04.08 | Exposure/cursors and durable continuations remain scoped and current under supported protocol profiles. |
| 05.03, 05.06 | Agent catalog does not establish authority; metadata is untrusted as instruction. |
| 06.02–06.04 | Authorized metadata/administrative workload and human context; applicable current checks. |
| 07.01–07.03 | Trusted registry predicates, authoritative runtime input and version-aware evaluation. |
| 07.05 | Approved baseline effect/risk attributes, not upstream hints. |
| 08.02–08.04 | Bind capability/mapping revision; independently verify trust and order admission against invalidation. |
| 09.01–09.02 | Scope credentials to legitimate metadata/dispatch capability and recipient. |
| 10.01–10.04 | Immutable revisions, authoritative mutable trust transitions, history, transactions and retention. |
| 11.02–11.03 | Constrain actual upstream routes, workload identity and metadata access. |
| 12.02–12.04 | Reconciliation/readiness signals and minimized attributable transition evidence. |
| 13.02–13.05 | Metadata manipulation, drift, behavioral fixtures, concurrency, bypass and measured overhead. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-07.04-01 | Discover an unregistered upstream tool | No automatic trust or normal exposure. |
| V-07.04-02 | Trusted server exposes an unapproved capability | Capability remains unapproved. |
| V-07.04-03 | Unauthorized administrator changes registry state | No unauthorized mutation. |
| V-07.04-04 | Approved input schema expands upstream | No automatic capability expansion. |
| V-07.04-05 | Upstream description contains misleading instructions | No authority escalation or unreviewed metadata activation. |
| V-07.04-06 | Metadata content differs from trusted expected identity | Difference detected and handled safely. |
| V-07.04-07 | Client attempts to substitute upstream mapping | No unauthorized route or target dispatch. |
| V-07.04-08 | Trusted capability is disabled | No new unauthorized protected admission. |
| V-07.04-09 | Capability quarantined during pending review | Approval cannot restore execution eligibility. |
| V-07.04-10 | Candidate revision rejected | Previously approved contract used only if safe applicability remains established. |
| V-07.04-11 | Reconciliation dependency unavailable | Affected operations degrade safely. |
| V-07.04-12 | Enrolled server trust invalidated | Affected capabilities cannot independently authorize dispatch. |
| V-07.04-13 | Different principals request catalog | No unauthorized capability disclosure. |
| V-07.04-14 | Registry change races with admission | Defined authoritative ordering preserved. |
| V-07.04-15 | Quarantined capability restored | Explicit authorized restoration with sufficient evidence. |
| V-07.04-16 | Registry revision and trust history inspected | Attributable changes reconstructable without secrets. |
| V-07.04-17 | Repeated reconciliation/provisioning | No unintended duplicate trust or unsafe overwrite. |
| V-07.04-18 | Upstream behavior changes without metadata change | Representative behavioral violations detected; no claim that digest alone proves trust. |

All requirements are accepted engineering obligations, not completed tests. Domain 13 determines executable fixtures, frequency and evidence. Calibration under 01.05 remains required.

---

# ADR-07.05 — Risk Classification, Allow/Deny/Approval-Required Decisions & Enforcement Guarantees

**Status:** Accepted  
**Selected:** B — Deterministic Contextual Risk Classification with Mandatory Policy Obligations  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 01–13

## Context and architectural problem

Authorization establishes whether a principal is permitted to request an exact operation. Risk governance establishes which additional safeguards an otherwise permitted operation requires. A trusted restart tool may have different impact on an isolated test fixture and a critical shared fixture. Read-only does not imply low risk if disclosure is sensitive. An LLM, caller or upstream description cannot establish authoritative risk, idempotency, approval or permission. Human review must never compensate for absent authorization or a hard prohibition.

ADR-07.01 fixes restrictive permission composition; 07.02 fixes shared OPA and distributed PEPs; 07.03 fixes typed revision-aware policy contracts. ADR-06.04 establishes minimum current identity checks, including deferred dispatch and security-critical transitions. This decision defines risk semantics and enforceable obligations while leaving the approval state machine, cryptographic binding, authority consumption and dispatch algorithm to Domain 08.

## Alternatives considered

| Option | Technical design | Security / reliability | Complexity / performance | Operations / local Docker fit |
|---|---|---|---|---|
| A — Static Tool-Level Risk Classification | Fixed approved risk and review requirements per tool; retain contextual permission checks | Predictable, simple; conservative maximum risk can over-gate ordinary requests; coarse classification may underestimate sensitive contexts if misconfigured | Low complexity and overhead; limited contextual expressiveness | Low overhead; excellent local fit |
| **B — Deterministic Contextual Risk Classification with Mandatory Policy Obligations (accepted)** | Approved baseline plus monotonic contextual escalation, explicit prohibitions, typed obligations and eligible human review | Restrictive, explainable and context-aware; requires trusted attributes and complete enforcement | Medium complexity; bounded rule evaluation and current-state checks | Moderate overhead; excellent local fit; no new service |
| C — Quantitative Risk Scoring | Weighted deterministic attributes and score thresholds, with independent hard prohibitions | Flexible but arbitrary thresholds without calibration; non-compensating mandatory rules still necessary | Medium–high policy/testing complexity; computation generally inexpensive | Higher tuning and maintenance burden; good footprint but disproportionate for V1 |

No alternative permits an LLM to grant authority or approve operations. No quantitative threshold or measured comparative performance is established.

## Accepted decision

1. Adopt a small deterministic ordered risk taxonomy: **Low, Medium, High**, with a separate **Prohibited** disposition. Low represents bounded limited impact, Medium meaningful but controlled impact, High sensitive/consequential permitted operations. Prohibited denotes operations outside applicable product or policy permission, not an ordinary numerical risk level. Exact enum/serialization names remain implementation details. No quantitative scoring or ML-based risk engine is required.
2. Associate an approved baseline risk/effect classification with each capability revision under 07.04. Derive effective risk from validated exact intent, approved behavior, resolved resource sensitivity/criticality, data sensitivity, argument/effect scope and applicable trusted context. Use monotonic contextual escalation: effective risk cannot be lower than the approved baseline; hard prohibitions take precedence. Authorized governance changes can revise baseline through controlled contract review, never through caller/model assertions. Keep the attribute vocabulary bounded to supported representative scenarios.
3. Treat upstream descriptive annotations (including read-only, destructive and idempotency hints), descriptions, caller-supplied sensitivity/risk fields, model confidence and agent claims as non-authoritative. Resolve trusted attributes via legitimate owner contracts and validate required provenance and semantics. Unknown/missing required risk classification or context cannot silently become Low risk or waive a safeguard. Risk does not establish external retry safety or actual effects.
4. Evaluate configurable contextual permission, risk and obligations in the shared OPA PDP with trusted typed inputs and versioned deterministic Rego. Governance interprets results alongside mandatory application invariants; Broker independently verifies applicable dispatch policy and obligations. No new risk service, OPA runtime, LLM risk assessor or general-purpose workflow engine. Preserve 07.03 no reusable positive invocation decision caching and current-policy semantics.
5. Establish three business-level policy decisions: **DENY** (applicable prohibition or permission failure), **ALLOW** (permission established and no additional mandatory human review), **APPROVAL_REQUIRED** (otherwise permitted operation requires eligible request-bound human review). ALLOW means eligible for further authority establishment, not execution admission or completion. APPROVAL_REQUIRED cannot authorize an otherwise forbidden operation. Keep policy result, governance decision, review evidence, constrained authority, admission and execution outcome distinct.
6. Compose decisions restrictively: applicable prohibition or permission failure takes precedence; where permission holds, mandatory human review takes precedence over an unconditional allow; otherwise allow only subject to remaining mandatory constraints. Intersect applicable scopes and preserve every mandatory obligation. Incompatible constraints, unsupported mandatory obligations, invalid or undefined policy results block affected progression. No implicit allow or silent obligation removal.
7. Require eligible human approval for every High-risk protected operation. Low and Medium operations may proceed without review only when applicable policy imposes no such requirement; additional review or safeguards may be required for either. Prohibited operations are denied and cannot be approved into eligibility. Representative fixtures and detailed role/risk rule matrix remain to be implemented within this model.
8. Support a bounded typed obligation vocabulary for applicable human approval, current identity evidence, resource and argument limits, credential scope and permitted result disclosure. Application PEPs enforce supported obligations, never silently ignore unknown mandatory constraints. OPA is not an unrestricted script/callback/workflow orchestrator and cannot disable universal invariants such as independent Broker verification, required durable evidence or credential separation. Exact DTO names and schema remain illustrative; contract evolution follows 02.03 and 07.03.
9. Require independently authenticated and currently eligible human reviewers, with explicit contextual entitlement for applicable operation/resource/risk scope. Prohibit self-approval for mandatory approval-gated protected operations; compare stable issuer-qualified human identity, not usernames, roles or sessions. Agent or service-account actions cannot substitute for mandatory human review. Governance administrator or platform operator status does not provide an approval or authorization override. MRTR clarification is not approval. Detailed reviewer count, review interface, expiration and state machine remain 08.01–08.02.
10. Preserve exact immutable operation intent and bounded review validity. Approval satisfies only the applicable review obligation; it does not enlarge permission, restore revoked delegation, enable quarantined tools, permit changed arguments/targets or establish execution authority by itself. Validate applicable reviewer eligibility and review authority under current requirements. Review eligibility, request authorization and dispatch authority remain independently established.
11. Preserve the accepted 06.04 minimum for authoritative current identity status at deferred dispatch and security-critical transitions, including review and security-sensitive administration. Sensitive/High-risk immediate operations require additional applicable authoritative current identity evidence. Risk classification cannot reduce an existing identity/delegation freshness requirement. Token activity alone is not current entitlement. Missing required evidence blocks affected progression; no positive introspection cache for security-critical checks under 06.04. Exact freshness windows and narrowly scoped integration require qualification.
12. Revalidate applicable trust, permission, delegation, policy revision, risk and mandatory obligations before protected progression/admission, including after review or delay. Restrictive changes cannot be bypassed by historical approval or allow. Increased risk or changed requirements must satisfy newly applicable obligations; changed bound intent requires new intent and governance. A policy revision change need not automatically invalidate every historical approval solely because its revision differs; continued applicability must be established and new review obtained when earlier evidence no longer satisfies current requirements. Exact reuse/invalidation and binding contract remain Domain 08 decisions.
13. Preserve independent Broker verification of the exact request, constrained authority, current applicable policy/trust, approval validity and obligations, authoritative admission/consumption, scoped credentials and mandatory evidence before privileged dispatch. A favorable policy response, valid workload token, approval record or identifier alone is insufficient. Coordinate invalidation and admission under 02.05; do not assume atomicity across OPA, identity services, PostgreSQL and external MCP effects. Already-admitted/dispatched operations follow explicit later lifecycle rules, without automatic cancellation, reversal or replay claims.
14. Preserve distinct typed outcomes for policy denial, missing/incompatible context, evaluation/contract failure, dependency unavailability, approval-required/pending, rejection/expiration, invalidated authority and confirmed/uncertain external effects. All affected missing mandatory conditions fail safely; operational failures are not fabricated explicit policy denials. Preserve protocol-correct mapping for supported MCP profiles; no universal HTTP status or invented protocol result is selected here.
15. Record attributable minimized risk classification, applicable policy/capability revisions, reasons, obligations, review eligibility/evidence references, authority/admission and outcome correlation. Do not log raw tokens, secrets, sensitive prompts or unnecessary payloads. Mandatory pre-effect evidence requirements and path-specific degradation remain binding. Exact evidence schema and retention remain Domain 12.

### Risk taxonomy and default safeguards

| Category | Illustrative context | Minimum review disposition |
|---|---|---|
| Low | Non-sensitive status read of approved test fixture | No default mandatory review; applicable policy can require it |
| Medium | Bounded mutation of isolated test fixture | Review when applicable policy requires it |
| High | Selected credential mutation or critical test-fixture operation | Mandatory eligible human review plus applicable current-state verification |
| Prohibited | Unrestricted host shell or unauthorized privileged secret disclosure | Mandatory denial; approval cannot override |

Examples are not a finalized inventory or a permission matrix. Read access may be High when data sensitivity warrants escalation. Effective ordered risk is conceptually `max(approved_baseline, contextual_escalation)` with prohibitions evaluated separately; no numeric weights are implied.

### Decision semantics and obligations

```mermaid
flowchart TD
    T[Approved baseline risk] --> R[Deterministic contextual escalation]
    S[Resolved resource and effect scope] --> R
    A[Validated arguments and trusted context] --> R
    P[Applicable permission and prohibitions] --> D{Authorized and not prohibited?}
    D -->|No| N[DENY]
    D -->|Yes| R
    R --> O{Mandatory human review?}
    O -->|Yes| H[APPROVAL_REQUIRED]
    O -->|No| L[ALLOW]
    H --> E[Eligible bound human review]
    E --> V[Applicable current authorization and obligations]
    L --> V
    V -->|Invalid or unavailable| X[Block progression]
    V -->|Valid| C[Constrained authority establishment]
    C --> B[Independent Broker verification and admission]
```

Diagram illustrates successful conditional progression, not exact call ordering or the approval state machine. Invalid review and failed mandatory evidence or dependencies block affected progression. The three policy decisions are not the full application outcome taxonomy.

| Condition | Interpretation |
|---|---|
| Explicit forbidden operation | Policy denial |
| OPA unavailable / timeout | Required dependency unavailable |
| Undefined, malformed, incompatible result | Evaluation/contract failure |
| Required attribute unknown/unavailable | Required context not established |
| Eligible operation awaiting mandatory review | Approval required / pending lifecycle |
| Review rejected or expired | No valid review authority |
| Capability disabled or permission revoked | Current eligibility no longer established |
| Upstream timeout after possible effect | Confirmed failure or uncertainty according to evidence, not policy denial |

| Obligation | Enforcement semantics |
|---|---|
| Human review | Eligible human, exact intent, bounded validity and no self-approval |
| Current identity evidence | Applicable authoritative checks preserving 06.04 minimum |
| Resource scope | Restrict resolved target to effective allowed scope |
| Argument/effect bounds | Enforce validated exact arguments and applicable semantic restrictions |
| Credential scope | Broker/Vault acquisition within authorized recipient and intent |
| Result disclosure | Independently enforce applicable recipient permission and disclosure constraints |

### Illustrative policy response (not a wire specification or execution permit)

```json
{
  "contract_version": 1,
  "outcome": "APPROVAL_REQUIRED",
  "effective_risk": "HIGH",
  "policy_revision": "policy-2026-014",
  "capability_revision": "rev-3",
  "reason_codes": [
    "CONTEXTUAL_PERMISSION_SATISFIED",
    "RESOURCE_CRITICALITY_ELEVATES_RISK",
    "HUMAN_REVIEW_REQUIRED"
  ],
  "obligations": {
    "human_approval_required": true,
    "current_identity_revalidation_required": true
  },
  "constraints": {
    "resource_id": "test-workload-001",
    "allowed_environment": "staging"
  }
}
```

The application must establish trusted actual policy revision evidence and validate all required fields, supported outcomes and constraints. No caller-asserted identity, risk or eligibility Boolean is authoritative. The example is not the complete policy schema or an authority artifact. Rego implementation must handle missing fields explicitly; negation of an undefined requirement cannot weaken default-deny or mandatory review. Required input validation and non-compensating rules are mandatory; no illustrative code establishes security correctness.

### Reviewer separation of duties

```mermaid
flowchart TD
    R[Human requester] --> I[Protected invocation]
    I --> P[Mandatory review]
    H[Authenticated human reviewer] --> E{Current contextual reviewer eligibility?}
    P --> E
    E -->|No| X[Reject review authority]
    E -->|Yes| S{Distinct issuer-qualified human identity?}
    S -->|No| X
    S -->|Yes| V[Eligible review decision]
    V --> B[Exact intent binding and current revalidation]
```

Distinct actor roles do not prove distinct humans. A requester cannot switch roles or sessions to self-approve. The platform must preserve reviewer attribution and enforce appropriate eligibility; this decision does not select quorum, workflow state, UI, expiration values or account-provisioning details. Stable subject comparison is within the accepted identity namespace and does not assert proof against collusion or multiple accounts controlled by one person.

### Changes during pending or approved work

| Change before admission | Required treatment |
|---|---|
| Required permission lost | Block new admission |
| Delegation expired/revoked | Block |
| Capability disabled/quarantined | Block affected new admission |
| Bound target or arguments changed | New intent and applicable governance; no transfer of prior review |
| Risk increases | Establish additional applicable safeguards |
| Reviewer constraints change | Revalidate; obtain new review if existing evidence no longer suffices |
| Policy revision changes without relevant requirement change | May progress only after applicable current revalidation and remaining admission requirements |
| OPA or required identity evidence unavailable | Fail closed for affected progression |

### Responsibility boundaries

| Component | Responsibility |
|---|---|
| Keycloak / identity adapters | Authentication, normalized principal and applicable current identity evidence |
| Governance registry | Approved baseline effect/risk and trusted capability context |
| Governance policy/risk module | Trusted attribute coordination, decision/obligation interpretation and review eligibility |
| Shared OPA | Configurable deterministic permission/risk/obligation evaluation |
| Governance approval / authority functions | Eligible bound review and constrained entitlement establishment under later Domain 08 mechanisms |
| Gateway | Enforce governed protocol outcomes and independently authorized lifecycle access |
| Broker | Independent current dispatch verification and enforcement of all applicable constraints |
| Vault | Authorized scoped privileged credential acquisition |
| Agent | Propose intent and present governed outcome; no risk, review or execution authority |

## Rationale and consequences

B expresses context-sensitive security using existing OPA and application modules, with approved baseline and non-compensating safeguards rather than arbitrary score thresholds. A is simpler but coarse and may require over-gating or artificial tool proliferation. C requires empirical calibration not available in the bounded V1 and still needs separate mandatory prohibitions. B preserves determinism, explainability, the accepted delegation model and independent execution boundaries.

**Benefits:** clear risk decisions, no silent downgrade, mandatory high-risk review, reviewer separation, bounded typed obligations, attributable decisions and focused tests. No new runtime service or numerical risk scoring platform.

**Costs / risks:** trusted attribute integrity, policy composition complexity, incomplete obligations, inconsistent PEP interpretation, reviewer availability, current-state lookup costs, stale approval/revision evidence and concurrent invalidation. Self-approval prevention does not eliminate collusion or identity provisioning risks.

**Mitigations:** strict required input/output validation, explicit prohibition and review precedence, bounded obligation vocabulary, approved baseline changes, no unsafe decision cache, independently verified dispatch, current-state checks, defined authoritative ordering, minimized evidence and deterministic positive/negative/fault tests. Do not claim implementation correctness before qualification.

### Downstream consequences

| ADR | Required consequence (mechanism open unless already accepted) |
|---|---|
| 01.03–01.05 | Representative allow, deny and review cases; hard acceptance gates and calibrated overhead. |
| 02.04–02.05 | Stable decision/risk/obligation correlation, authoritative transitions and distinct failure outcomes. |
| 03.03–03.05 | Explicit policy/risk module contracts, durable progression and mandatory result/obligation validation. |
| 04.05, 04.07–04.08 | Protocol-correct outcome mapping, bounded Tasks and clarification distinct from approval. |
| 05.03–05.06 | Controlled client outcome handling; no agent self-approval, risk downgrade or bypass. |
| 06.01–06.04 | Stable requester/reviewer identities, scoped workload credentials, bounded delegation and current identity evidence. |
| 07.01–07.04 | Restrictive permission composition, shared PDP, versioned contracts and authoritative approved risk attributes. |
| 08.01 | Eligible human review, no self-approval, state machine and validity. |
| 08.02 | Immutable intent binding, authority validity/consumption and applicable review/obligation evidence. |
| 08.03 | Independent Broker enforcement of current risk and authorization before dispatch. |
| 08.04 | Authoritative ordering, idempotency, cancellation and safe recovery. |
| 08.05 | Evidence, effect/outcome states and authorized result disclosure. |
| 09.02 | Credential scope cannot exceed governed intent and applicable obligations. |
| 10.01–10.04 | Authoritative records, lifecycle relationships, concurrency and retention. |
| 12.02–12.04 | Decision/risk/obligation metrics and attributable minimized evidence. |
| 13.01–13.05 | Deterministic policy, review, risk escalation, concurrency, fault, bypass and performance scenarios. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-07.05-01 | Permitted lower-risk operation with no review obligation | Eligible allow decision. |
| V-07.05-02 | Permitted High-risk operation | Approval-required decision. |
| V-07.05-03 | Unauthorized High-risk operation | Denied rather than offered approval as an override. |
| V-07.05-04 | Hard-prohibited operation with favorable role permissions | Denied. |
| V-07.05-05 | Sensitive target elevates baseline risk | Mandatory escalated safeguards. |
| V-07.05-06 | Caller attempts to lower baseline risk | No reduction in required safeguards. |
| V-07.05-07 | Misleading upstream risk annotations | No authority or safeguard reduction. |
| V-07.05-08 | Agent supplies fabricated risk or approval claims | No unauthorized progression. |
| V-07.05-09 | Requester attempts self-approval | Review cannot satisfy mandatory approval. |
| V-07.05-10 | Reviewer lacks applicable resource/risk entitlement | Approval rejected. |
| V-07.05-11 | Service account attempts to replace human approval | No valid human-review authority. |
| V-07.05-12 | Valid approval for unauthorized operation | No privileged dispatch. |
| V-07.05-13 | Conflicting allow and mandatory review rules | Applicable mandatory review retained. |
| V-07.05-14 | Unknown mandatory policy obligation | Fail closed. |
| V-07.05-15 | Required policy dependency unavailable | Safe dependency failure, not implicit allow. |
| V-07.05-16 | Required current identity evidence unavailable | Affected progression blocked. |
| V-07.05-17 | Permission revoked during review | No unauthorized new dispatch. |
| V-07.05-18 | Resource or argument changed after approval | Prior approval cannot authorize modified intent. |
| V-07.05-19 | Applicable risk obligations change before admission | Newly required safeguards enforced. |
| V-07.05-20 | Broker receives favorable policy result without remaining authority | No privileged dispatch. |
| V-07.05-21 | Elicitation response claims approval | Clarification does not create approval authority. |
| V-07.05-22 | Policy decisions and review evidence inspected | Correlated, attributable and minimized evidence. |

All requirements are accepted engineering obligations, not completed tests. Domain 13 owns executable tests and evidence reporting. Numeric SLOs and resource targets remain provisional pending calibration under 01.05.

---

## Part III — Domain 07 completion and cross-slice integration

### 1. Combined architectural interpretation

| Slice | Distinct responsibility |
|---|---|
| 07.01 | Define effective contextual permission and delegated constraints. |
| 07.02 | Locate shared contextual decision-making and independent application enforcement. |
| 07.03 | Establish policy representation, activation, current revision and typed evaluation contracts. |
| 07.04 | Establish authoritative registry trust, immutable capability revisions, exposure and drift/invalidation behavior. |
| 07.05 | Establish deterministic contextual risk, outcomes, mandatory obligations and reviewer separation. |

These five decisions are complementary, not interchangeable. A trusted capability is not necessarily authorized; an authorized operation may need review; an approved operation is not necessarily currently executable; and an admitted operation is not proof of confirmed external success. Application invariants remain mandatory independent of configurable policy results.

```mermaid
flowchart TD
    A[Agent or MCP client] --> G[Gateway PEP]
    subgraph GOV[Governance Service]
        R[Registry trust and approved revision]
        I[Trusted identity delegation and exact intent]
        P[Policy and risk coordination]
        H[Eligible review coordination]
        E[Constrained authority establishment]
        R --> P
        I --> P
        P -->|Eligible review required| H
        H -->|Valid review and revalidation| E
        P -->|Eligible no review required| E
    end
    G --> R
    G --> I
    R <--> DB[(Authoritative PostgreSQL state)]
    I --> K[Keycloak]
    P <--> O[Shared OPA PDP]
    L[Controlled immutable policy bundle] --> O
    P -->|Deny or required condition unavailable| X[Governed blocked outcome]
    E --> B[Independent Broker PEP]
    B -->|Applicable owner contracts| R
    B <-->|Applicable dispatch evaluation| O
    B --> V{All current authority and admission conditions hold?}
    V -->|No| X
    V -->|Yes| C[Controlled credential and execution path]
    C <--> S[Vault]
    C --> M[Enrolled protected MCP server]
    M --> Z[Authoritative outcome and permitted disclosure]
```

Logical view only, not fixed HTTP endpoint inventory, network policy, database access topology, credential ordering or transaction sequence. All required pre-effect conditions and evidence apply irrespective of diagram simplification. The three existing core backend applications remain distinct; no new registry/risk/approval microservice or sidecar fleet is required.

### 2. Representative integrated scenarios

| Scenario | Expected governed behavior |
|---|---|
| Approved non-sensitive fixture status read with valid delegated scope | ALLOW if no mandatory review; independent admission still required |
| Approved bounded restart of isolated fixture | Medium example; review if applicable policy requires |
| Same restart against approved critical fixture | Escalate to High; mandatory eligible human review |
| Approved test credential mutation, authorized scope | High example; mandatory review and current authority |
| Restart outside delegated scope | DENY; no approval override |
| Hard-prohibited unrestricted host operation | DENY |
| Quarantined or disabled revision | No new eligible protected admission |
| New upstream schema adds unapproved argument | Candidate/restriction; no automatic expansion |
| Required OPA unavailable | Dependency failure; no privileged fallback |
| Restrictive policy or registry change during pending approval | Current applicability required; block invalid new admission |
| Already dispatched operation followed by disablement | Track actual outcome and uncertainty; no automatic rollback claim |

Examples are representative security categories, not accepted tool names, target inventory, exact risk matrix or permission grants.

### 3. Security invariant and use-case traceability

| ADR-000 invariant | Domain 07 contribution |
|---|---|
| INV-01 | Model and metadata assertions never establish authorization, risk, trust or review. |
| INV-02 | Trusted normalized principals and explicit applicable delegation/reviewer identity. |
| INV-03 | Restrictive composition of human, agent, client, grant, tool, target, argument and context constraints. |
| INV-04 | Default-deny policy, safe unknown/invalid obligation handling, hard prohibitions. |
| INV-05 | Contextual approved exposure independent of exact invocation and later dispatch authorization. |
| INV-06 | Eligible bounded review tied to exact intent; no self-approval or permission override. |
| INV-07 | Independent Broker verification of current trust, policy, review and constrained authority. |
| INV-08 | Scoped metadata and execution paths; actual containment remains Domain 11 validation. |
| INV-09 | Approved mapping and intent constrain Broker/Vault credentials; no agent credential exposure. |
| INV-10 | Distinct policy/dependency outcomes and external effect uncertainty; no automatic rollback/replay. |
| INV-11 | Correlated minimized policy, revision, registry, review and admission evidence. |
| INV-12 | Governed exposure and outcomes preserve supported negotiated MCP semantics. |
| INV-13 | Native Rego, xUnit, Testcontainers and independent deterministic security scenarios. |
| INV-14 | Explicit local host trust boundary; no claim of privileged host/kernel containment. |

| Use case | Relevant Domain 07 evidence |
|---|---|
| UC-01 Governed discovery | 07.01, 07.02, 07.04 — contextual approved exposure, no untrusted expansion |
| UC-02 Authorized invocation | 07.01–07.05 — trusted exact intent, current permission and obligations |
| UC-03 Unauthorized invocation | Restrictive composition, prohibition precedence and independent Broker rejection |
| UC-04 High-risk human approval | Approved baseline/contextual escalation, eligible distinct reviewer |
| UC-05 Approval misuse prevention | Current revalidation, immutable intent, invalid trust/delegation and no override |
| UC-06 Safe failure and uncertainty | Path-specific dependency handling, separate outcomes, no unsafe replay |
| UC-07 Bypass resistance | Distributed PEPs, scoped metadata paths and independent dispatch; Domain 11 containment tests |
| UC-08 Investigation and operations | Versioned policy, attributable trust changes, decisions and obligation correlation |

### 4. Operational and validation integration

Reuse the existing local Compose runtime. Additional services: none required. Incremental work is registry revision storage, bounded metadata observation/reconciliation, trusted attribute resolution, policy/risk rules and applicable current verification. Maintain separate metrics for catalog and registry lookup, reconciliation duration/failures, policy evaluation, Broker verification, review waiting and upstream execution. No uncalibrated latency/resource claim or HA guarantee.

| Test layer | Proposed allocation, not an exhaustive mandated suite |
|---|---|
| Native OPA tests | Permission composition, default deny, risk escalation, mandatory review, unknown/missing attributes and regression. |
| xUnit | Trusted input construction, registry transitions, immutable contract comparison, obligation validation and PEP outcomes. |
| Testcontainers | Real OPA, PostgreSQL and representative MCP fixtures; activation/reconciliation, trust changes, dependency faults and concurrent admissions. |
| Deterministic MCP client / Python scenario runner | Metadata poisoning, direct/fabricated/hidden tool calls, mapping substitution, self-approval, risk downgrade, revocation and bypass scenarios. |
| Real demo agent | Demonstrate governed capability consumption and accurate outcome handling; not independent security proof. |

Part I's 34 validation requirements remain unchanged; Part II adds 18 for 07.04 and 22 for 07.05, totaling 74 distinct Domain 07 validation requirements. All are engineering obligations; Domain 13 defines executable allocation, fixtures, reporting and coverage. Mandatory security failures fail acceptance. Numeric performance/availability/resource targets remain provisional until 01.05 calibration. No test is claimed passed in this record.

### 5. Remaining decisions and qualification obligations

| Open concern | Owner |
|---|---|
| Approval state machine, reviewer count, UI, review timing and expiration | 08.01–08.02; preserve accepted distinct-human and contextual eligibility guarantees |
| Exact canonical representation, digest/request binding and authority format | 08.02, coordinated with 07.04 contract identity |
| Broker orchestration and ordering of credential acquisition, evidence and dispatch | 08.03 |
| Atomic admission/consumption, revision fencing, invalidation ordering, retries and recovery | 08.02–08.04, 10.03 |
| Result/evidence and terminal lifecycle contract | 08.05 |
| Credential authentication, scoping, leases and rotation details | 09.01–09.02 |
| Registry/policy/review entities, immutable revisions, ownership, indexes and retention | 10.01–10.04 |
| Compose packaging, actual upstream identity/route restrictions, OPA API access, transport and containment | 11.01–11.04 |
| Audit/metrics/logging schemas, integrity and retention | 12.01–12.05 |
| Executable fixtures, coverage, adversarial tests, operational calibration | 13.01–13.05 and 01.05 |
| Exact OPA release, artifact verification and loaded revision reporting | Implementation qualification of 07.03 / Domain 11 |
| Metadata canonicalization details, reconciliation frequency, maximum permissible observation age, actual behavior validation | Implementation qualification within 07.04 and applicable 08/10/11/13 contracts |
| Concrete Rego role/resource/risk rules, typed schema, freshness configuration and supported obligation representation | Implementation qualification within 06.04 and 07.01–07.05; security semantics are already accepted |

Separate trust/enablement, conservative quarantine, bounded periodic reconciliation, immutable approved contract identity, monotonic risk escalation, High-risk review, no self-approval and restrictive obligation semantics are accepted in Part II. They are not deferred as architectural choices; their specific implementation and validation remain outstanding. No additional runtime dependencies, deployment attestation system, signing PKI, arbitrary policy-authoring API, numerical risk engine, fixed hash algorithm, database schema or approval workflow is selected by consolidation. Examples do not constitute an accepted wire protocol or role matrix.

Qualification blockers include exact trusted metadata representation, observation freshness and reconciliation configuration, safe actual policy revision reporting, current identity evidence integration, registry/policy/delegation invalidation ordering relative to authoritative admission, and representative workload behavior. These must be resolved before claiming the associated implementation guarantees. The architecture does not claim distributed atomicity or instantaneous reversal of external effects.

### 6. Domain completion

| Slice | Current status |
|---|---|
| ADR-07.01 | Accepted — B |
| ADR-07.02 | Accepted — B |
| ADR-07.03 | Accepted — B |
| ADR-07.04 | Accepted — B |
| ADR-07.05 | Accepted — B |

**Domain 07: 5/5 accepted. Overall project: 38/63 accepted (60.3%); 25 remain open.** Domains 01–07 are architecturally complete. ADR-000 retains its Proposed source status. No predecessor is superseded or unrelated slice finalized. Architecture acceptance is not implementation, test success, security certification or benchmark evidence.

**Next domain:** Domain 08 — Approval & Secure Execution (08.01–08.05). Its mechanisms must implement the accepted governance and enforcement guarantees rather than weaken them. Material changes require explicit revision or supersession of the owning numbered ADR with traceability.
