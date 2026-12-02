# ADR-02 — System Architecture & Component Contracts (Batch 02.01–02.02)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Domain:** 02 — System Architecture & Component Contracts  
> **Included decisions:** ADR-02.01, ADR-02.02  
> **Status:** **Accepted** — project owner explicitly selected Option B for both slices  
> **Decision date:** 2026-11-24  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (2026-11-22; source status: Proposed)  
> **Accepted predecessors:** ADR-01.01–01.03 in `ADR-01-domain-product-scope-requirements.md`; ADR-01.04–01.05 in `ADR-01-domain-operational-model-quality-attributes.md`  
> **Supersedes:** None  
> **Implementation status:** Architectural decisions only; implementation and validation not yet completed  
> **Remaining Domain 02 decisions:** ADR-02.03, ADR-02.04 and ADR-02.05 are open

---

## 0. Decision Summary and Interpretation

| Slice | Accepted option | Decision in one sentence |
|---|---|---|
| **ADR-02.01** | **B — Hybrid Trust-Boundary-Aligned Deployment** | Deploy the agent-facing MCP gateway and privileged execution broker as distinct runtime boundaries, consolidate compatible governance functions where practical, and retain a bounded, reproducible local Compose topology. |
| **ADR-02.02** | **B — Explicit Governance Authority with Independent Execution Enforcement** | Governance determines and establishes constrained permission to execute, while the broker independently verifies applicable execution authority before privileged dispatch, without trusting gateway assertions alone. |

**Decision discipline.** These are **two independent accepted decisions**, combined for repository convenience without merging their identities. ADR-02.01 chooses the *deployment/trust-boundary decomposition*; ADR-02.02 chooses *authority and enforcement responsibilities*. Neither decision selects a gateway proxy/virtual-server model, internal API transport, claims/authorization artifact, OPA topology, approval state machine, broker job algorithm, or database transaction design. Those remain with their owning slices.

**Status discipline.** The foundation document ADR-000 v2 remains **Proposed**, as recorded in its source; this batch does not silently change it. The five Domain 01 decisions remain **Accepted**. Choosing an architecture does not assert implementation, tested security, achieved performance, or production availability.

### 0.1 Binding baseline inherited from ADR-000

| Area | Fixed baseline | Deferred detail |
|---|---|---|
| Primary backend | .NET 10 / ASP.NET Core | Internal modules, APIs, patterns and codebase layout: Domain 03 |
| MCP | Official MCP C# SDK 2.x | Proxy/virtual/hybrid gateway, protocol support, transports, sessions and extensions: Domain 04 |
| Demonstration agent | Microsoft Agent Framework | Agent workflow, tool selection and memory: Domain 05 |
| Inference | Local host-native Ollama | Model/settings and host networking: 05.02, 11.04 |
| Identity | Keycloak | Flows, token audiences, delegation, service identity: Domain 06 |
| Authorization | OPA + application-level policies | Policy representation, placement and decision freshness: Domain 07 |
| State | PostgreSQL | Data ownership, schema, transactions, recovery: Domain 10 |
| Privileged secrets | HashiCorp Vault | Workload authentication, leases and credential scope: Domain 09 |
| Orchestration | Docker Compose | Compose files, profiles, exact networks, exposed ports and hardening: Domain 11 |
| Observability/audit | OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog and structured audit storage | Instrumentation, audit contracts, integrity, retention: Domain 12 |
| Validation | xUnit, Testcontainers, Python scenario runner | Fixtures, test allocation and scenario evidence: Domain 13 |

**Runtime boundary:** The agent, gateway, governance, broker, protected MCP workloads and supporting services are containerized. **Ollama is the sole planned host-native runtime service.** Developer/test tools may run on the host. No cloud-managed infrastructure or Kubernetes. Additional runtime services/libraries require explicit ADR and local resource-cost justification.

### 0.2 Binding product and operational decisions (Domain 01)

- **ADR-01.01 (B):** Bounded governance product with curated, representative read-only, state-changing and approval-required MCP capabilities; one demonstration AI agent plus deterministic MCP test client; use cases **UC-01–UC-08**.
- **ADR-01.02 (B):** Explicit accountability boundaries for human requester, agent, MCP client, approver, governance administrator, platform operator, gateway workload, broker workload and protected server/target. Logical principals **do not** imply one container per identity.
- **ADR-01.03 (B):** Risk-driven functional baseline **FR-01–FR-15**, mandatory security requirements **SEC-01–SEC-14**, with Tier 1 invariants taking precedence over convenience and performance.
- **ADR-01.04 (B):** One coherent Compose-based local product, reproducible non-secret provisioning, distinct startup/operational/security readiness, controlled admin workflows, development and integrated-validation logical contexts, safe recovery and explicit destructive reset. This does not prescribe one Compose file or permanent parallel environments.
- **ADR-01.05 (B):** Security/protocol correctness are hard gates; latency, recovery, resources and availability are measured in documented local conditions. Previously illustrated numeric performance and availability values are **provisional**, not binding targets. Single-host Compose is **not** high availability.

**All ADR-000 INV-01–INV-14 remain binding**, including no model-derived authority; validated principal/delegation; least privilege; deny by default; discovery != invocation authorization; request-bound approval; broker-side independent verification; bypass resistance; credential separation; explicit unknown outcomes; minimized correlated evidence; protocol correctness; independent adversarial validation; and the explicit host trust boundary. No claim is made against compromised host/privileged administrator/kernel. Docker process/network isolation by itself is not sufficient proof of bypass resistance.

---

# ADR-02.01 — System Decomposition & Deployment Topology

**Status:** Accepted  
**Selected:** Option B — Hybrid Trust-Boundary-Aligned Deployment  
**Date / owner:** 2026-11-24 / Project owner  
**Affected domains:** 02–04, 06–13 (and demonstration integration in Domain 05)

## Context and Architectural Problem

ADR-000 describes logical participants such as MCP Governance Gateway, identity/delegation functions, governance/policy, approval, secure execution broker, registered MCP servers, and state/secrets/telemetry. It **does not** assign one service per component. The architecture must determine which responsibilities may share application deployment units and which need an enforceable privilege boundary.

The deployment should limit the blast radius of untrusted client-facing behavior, preserve meaningful independent broker verification, allow safe restart and diagnostics, and remain workable on a single local Docker host already running Keycloak, OPA, Vault, PostgreSQL and the observability stack. Extra services add authentication surfaces, dependency failure combinations, resource consumption and cross-process communication latency. Fewer services reduce coordination but can merge privileges and failure domains.

### Architectural drivers

1. **INV-07 and INV-09:** Independently verifiable privileged execution and non-agent-held downstream credentials.
2. **INV-08 and INV-14:** Real, testable prevention of direct protected-target access within the bounded local host trust model.
3. **INV-02–INV-06:** Distinct identity, delegation, policy and approval concerns regardless of process placement.
4. **INV-10–INV-12:** Accurate failure/unknown results, minimized evidence and protocol correctness across boundaries.
5. **ADR-01.04/01.05:** Reproducible startup/security readiness, recoverable faults, measured local resource envelope, and no unsupported HA claims.

## Alternatives Evaluated

### Option A — Consolidated Security Application (not selected)

One primary ASP.NET Core deployment contains MCP gateway functions, governance/registry/approval modules and execution broker modules, while external security/infrastructure dependencies remain containerized.

- **Security:** Logical separation and independent checks remain mandatory, but a process compromise may cross internal module boundaries; workload-specific credential and network isolation are difficult to demonstrate.
- **Reliability:** Simple internal calls; gateway, governance and broker share a process failure/restart domain.
- **Complexity/performance:** Fewest application deployments and lowest cross-process overhead; comparatively simple debugging.
- **Operations/local fit:** Excellent resource fit, weaker demonstration of privileged execution isolation.
- **Disposition:** Feasible only if all invariants are otherwise satisfied, but not preferred for a security-boundary-focused product.

### Option B — Hybrid Trust-Boundary-Aligned Deployment (**accepted**)

Independently deploy an **MCP Gateway**, a **privileged Secure Execution Broker**, and a **consolidated governance application boundary** for compatible registry, policy coordination, approval coordination and authorized administration functions. Use the already-fixed local infrastructure services. Protected MCP servers and the demo agent run in their respective containerized workloads.

- **Security:** Separates client exposure from protected dispatch and broker-side credential authority; enables independent workload identities and later network/privilege restrictions without claiming containers alone are secure.
- **Reliability:** Gateway, consolidated governance and broker can fail/restart as distinct units; shared dependencies and single-host failures remain; no automatic HA.
- **Complexity/performance:** A bounded number of application boundaries and calls; cross-boundary request identity, correlation, readiness, authorization and error contracts require deliberate engineering.
- **Operations/local fit:** Strong fit for a coherent Compose deployment, deterministic fault injection, and measured local resource use.
- **Disposition:** Best balance of meaningful trust separation and manageable delivery scope.

### Option C — Fully Distributed Governance Services (not selected)

Deploy gateway, registry, identity/delegation coordination, policy coordination, approval, broker and possibly further responsibilities as separately deployed applications.

- **Security:** Fine-grained isolation possible; each new communication edge becomes a separate trust/configuration risk.
- **Reliability:** Many isolated process failures, but more cross-service dependencies and partial-failure combinations; still no host-level HA.
- **Complexity/performance:** Highest service lifecycle, versioning, context propagation and coordination burden; extra network hops may affect latency.
- **Operations/local fit:** Possible in Compose but disproportionate for accepted bounded V1.
- **Disposition:** Defer until independently justified operational or ownership boundaries emerge.

## Comparative Assessment

| Dimension | A — Consolidated | **B — Hybrid (accepted)** | C — Distributed |
|---|---|---|---|
| Privilege isolation | Limited by shared process | **Separated broker boundary** | Many independent boundaries |
| Security correctness | Possible with controls, larger shared compromise domain | **Strong structural fit; still requires mechanisms/tests** | Possible, larger configuration surface |
| Reliability/failure containment | Shared app process | **Selective restart/failure separation** | Fine-grained units, extensive dependencies |
| Implementation complexity | Low–medium | **Medium** | High |
| Cross-service performance overhead | Lowest | **Bounded; measure** | Potentially highest |
| Operational overhead | Low | **Moderate** | High |
| Local Docker resource cost | Lowest | **Moderate** | Highest |
| Bounded V1 suitability | Adequate, less convincing separation | **Excellent** | Low |

Comparisons are qualitative architectural expectations, **not** measured benchmarks, security proof, or availability commitments.

## Accepted Decision and Normative Boundaries

1. **Distinct runtime boundaries:** The client-facing MCP Governance Gateway, consolidated governance application, and Secure Execution Broker are separate application deployment units. The privileged broker must **not** be merely a library hosted within the client-facing gateway's process.
2. **Bounded governance consolidation:** Compatible capability registration/exposure management, policy coordination, approval coordination and governance administration may be implemented within a consolidated governance application. Logical responsibility interfaces must remain recognizable; no separate service is required for every actor, registry, policy, or approval function.
3. **Privileged execution isolation:** The broker is a distinct workload boundary with its own enforceable identity, reachability and privileged credential requirements to be specified in Domains 06, 09 and 11. The gateway/agent must not be granted broker-only credentials or unmediated privileged access.
4. **Protected workloads:** Curated protected MCP server workloads are containerized and reached through an enforced execution path; neither client-side MCP discovery nor a gateway API may establish a direct privileged bypass.
5. **Fixed supporting services:** Keycloak, OPA, PostgreSQL, Vault and telemetry remain fixed infrastructure. Their existence does not imply selecting specific direct access paths, database schemas, policy decision locations or credential acquisition mechanisms.
6. **Operational coherence:** These units form **one reproducible local Compose product** with clear bootstrap, security readiness, restart/recovery and teardown behavior. Distinct development/integrated-validation contexts are required logically, but no extra permanent deployment is mandated.
7. **No premature backend decision:** This deployment topology does not decide code repository count, assemblies, modular-monolith internals, Clean Architecture, CQRS, background workers, network names, HTTP/gRPC transport, queues, container replicas or implementation-specific service interfaces.
8. **Measured claims only:** No service-count-based claims of HA, sufficient capacity, or security containment. Domain 13 must test actual bypass paths and Domain 01.05 calibration must establish realistic latency/resource expectations.

### Candidate Deployment View (not a final request-flow, network or protocol design)

```mermaid
flowchart TB
    Human[Human requester / operator] --> Agent
    Ollama[Host-native Ollama] <--> Agent

    subgraph Compose[One coherent local Docker Compose product]
        Agent[Containerized demonstration agent / MCP client] --> Gateway[MCP Gateway deployment]
        Gateway --> Governance[Consolidated Governance deployment]
        Governance --> Broker[Independent Execution Broker deployment]
        Broker --> MCP[Curated protected MCP server workloads]
        MCP --> Target[Protected target fixtures]
        Gateway -.-> Keycloak[Keycloak]
        Governance -.-> OPA[OPA]
        Governance -.-> PostgreSQL[PostgreSQL]
        Broker -.-> Vault[Vault]
        Gateway -.-> Obs[OpenTelemetry / Jaeger / Prometheus / Grafana]
        Governance -.-> Obs
        Broker -.-> Obs
    end
```

**Interpretation:** The diagram is an illustrative deployment/responsibility map, **not** a specification of authorized communication edges, discovery presentation, actual execution sequencing, OPA location, database ownership, user approval interactions or host network routes. The agent belongs to the Compose product; only Ollama runs on the host. Connections to Keycloak/OPA/PG/Vault/telemetry show dependencies rather than exclusive access or exact transport.

## Rationale

Option B provides a real place to enforce the most consequential privilege distinction—**client-facing MCP traffic versus protected execution**—while avoiding a microservice-per-concern design. It improves the demonstrability of independent broker verification, credential scope, negative path tests and controlled recovery. Consolidating compatible governance functions keeps service count, local resource requirements and operational drift manageable under ADR-01.01's bounded product scope.

## Consequences, Risks and Mitigations

**Benefits**

- Deployment trust boundaries follow material privilege differences rather than arbitrary domain class boundaries.
- Broker-side failure, restart, identity and credential surfaces are distinguishable from the client-facing gateway.
- Consolidated governance simplifies policy/registry/approval coordination while keeping responsibilities testable.
- Supports ADR-01.04 repeatable deployment/readiness and ADR-01.05 separate performance/error measurement.

**Costs / risks**

- Additional intercomponent authorization, contracts and correlation are required.
- Shared dependencies remain single-host failure points; partial readiness may differ across paths.
- Poor Docker publishing, host reachability, broad mounts or a privileged agent container could still bypass the broker.
- Consolidating governance may create internal coupling if module interfaces and state ownership are not designed carefully.

**Mitigations**

- Let ADR-02.03/02.04 define explicit component contracts/context and ADR-02.05 define safe failures.
- Let Domain 11 enforce and validate network/host/privilege boundaries; avoid agent access to Docker socket and unmediated target paths under the defined threat model.
- Let Domain 03 define modular boundaries without introducing more services merely for symmetry.
- Record measured overhead, startup readiness and failure evidence rather than assert numerical performance.

## Dependencies and Follow-on Decisions

| ADR | Required consequence; mechanism not selected here |
|---|---|
| **02.02** | Distinct governance authority and independently enforced broker execution responsibility |
| **02.03** | Authenticated gateway/governance/broker communication, interface ownership and version compatibility |
| **02.04** | Validated principal/delegation/correlation across separate deployment units |
| **02.05** | Partial outages, restart dependencies, stale state and uncertainty across units |
| **03.01–03.05** | Application/module boundaries, request pipeline, command/worker patterns and error handling |
| **04.01–04.08** | MCP gateway model, lifecycle, capability set, transports, sessions and selected extensions |
| **05** | Containerized simple demonstration agent without model-derived privilege |
| **06–09** | Separate workload/delegation authority, policy, approval/dispatch and broker-only secrets |
| **10** | Data ownership and concurrency within the shared PostgreSQL infrastructure |
| **11.01–11.04** | Actual Compose packaging, network containment, runtime hardening and host Ollama boundary |
| **12–13** | Cross-unit evidence, isolation/failure/security tests and local performance/resource profile |

## Validation Requirements

| ID | Scenario | Required evidence / pass condition |
|---|---|---|
| **V-02.01-01** | Fresh local integrated bootstrap | Declared deployment units and fixed services start/provision reproducibly; security readiness is explicitly evaluated |
| **V-02.01-02** | Runtime deployment inventory and privilege review | Client-facing gateway and privileged broker are distinct runtime units; agent/gateway do not inherit broker-only downstream credentials or privileges |
| **V-02.01-03** | Direct upstream access from agent/gateway, including applicable host/interface/alternate routes | No successful privileged bypass within documented environment/threat boundary; discovered failures are not hidden |
| **V-02.01-04** | Gateway, governance or broker restart/fault | Safe degradation/recovery; no unauthorized dispatch, invalid approval reuse, false success or unsafe duplicate execution |
| **V-02.01-05** | Incomplete identity/policy/secret/security readiness | No privileged execution based on implicit readiness or unsafe fallback; diagnostics distinguish startup/operational/security readiness |
| **V-02.01-06** | Representative governed execution across deployments | Correlated minimal evidence identifies requesting context, relevant decisions and dispatch/outcome without credentials |
| **V-02.01-07** | Local resource and governance-overhead profile | Record process/container cost, host Ollama load and latency for a declared scenario; compare only to future calibrated thresholds |
| **V-02.01-08** | Re-provision, normal shutdown and explicit destructive reset | Idempotent/non-destructive behavior where required; durable obligations preserved or safely reconciled; reset requires explicit action |

**Validation status:** Requirements accepted with this decision; tests and evidence remain to be implemented in Domain 13.

---

# ADR-02.02 — Governance Control Plane vs. Execution Data Plane Responsibilities

**Status:** Accepted  
**Selected:** Option B — Explicit Governance Authority with Independent Execution Enforcement  
**Date / owner:** 2026-11-24 / Project owner  
**Affected domains:** 02–13

## Context and Architectural Problem

Physical service separation does not by itself determine **who may create execution authority** or **who must validate it**. A broker that dispatches because an authenticated gateway passed `approved=true` has no meaningful independent enforcement. This is a confused-deputy risk, even if gateway and broker are separate containers. The platform must distinguish governance decisions and approval from final privileged execution while preserving exact request context, valid delegation, credentials, and outcome correctness.

For this ADR:

- **Governance Control Plane** denotes logically trusted responsibilities for curated capability/trust configuration, eligibility, identity-aware policy coordination, request risk classification, approval coordination, and establishment of constrained execution entitlement.
- **Execution Data Plane** denotes protected-operation handling at the enforceable broker boundary, including independent authority verification, downstream credential control, privileged upstream dispatch, and accurate execution outcome reporting.
- The **MCP Gateway** is an agent-facing protocol/enforcement entry participating in the request/data path, but **is not an ultimate source of privileged execution authority**.
- The **broker may itself be a policy enforcement point**; this ADR does not require it to host a separate OPA instance or become a second full policy decision engine.

The assignment of a logical function to a plane does **not** mandate one service per function. ADR-02.01 separately fixes relevant deployment boundaries.

## Alternatives Evaluated

### Option A — Centralized Governance Decision, Trusted Executor (not selected; noncompliant as described)

Governance makes permission and approval decisions; the broker mainly accepts authenticated governance/gateway claims and carries out execution without independently establishing sufficiently constrained execution authority.

- **Security:** As described, cannot meet **INV-07**; trusted-caller status or unverified `approved` fields do not constitute independent execution verification.
- **Reliability:** Few steps; concentrated decision/dispatch trust and failure consequences.
- **Complexity/performance:** Lower verification and protocol cost, but unacceptable weakening of a hard invariant.
- **Local fit:** Easy to operate; not a compliant choice without significant redesign.
- **Disposition:** Rejected. A compliant enhancement that independently verifies constrained authority effectively becomes Option B.

### Option B — Explicit Governance Authority with Independent Execution Enforcement (**accepted**)

Governance authenticates/coordinates applicable actor/delegation decisions, trusted capability eligibility, contextual policy, risk and approval, and establishes narrowly scoped execution authority. Broker independently verifies applicable authority, request binding, validity and other applicable execution constraints before obtaining downstream credentials or dispatching.

- **Security:** Aligns with INV-02–INV-09; the broker does not treat gateway or agent assertions as proof. Request-bound approval and execution checks remain independently testable.
- **Reliability:** Clear points to classify denied, pending, failed and uncertain outcomes; requires defined dependency/freshness/recovery behavior.
- **Complexity/performance:** Moderate contract and verification overhead; measurable separately from inference, human review and upstream runtime.
- **Local fit:** Strong. Works with the accepted hybrid deployment without a federated policy-management platform.
- **Disposition:** Preferred security/complexity balance.

### Option C — Federated Governance and Multiple Enforcement Domains (not selected)

Governance administers common policies, while gateway, broker and some protected MCP servers each enforce their own relevant decisions, potentially with local policy evaluation or distributed state.

- **Security:** Potential defense in depth, but policy/identity/configuration drift and conflicting decisions raise additional risk.
- **Reliability:** More independent checks but more distributed failures and mismatched-state cases.
- **Complexity/performance:** Highest cross-domain authority consistency, rollout and diagnostic burden; multiple checks may add latency.
- **Local fit:** Possible, disproportionate for curated V1 unless particular protected targets require independent downstream enforcement.
- **Disposition:** Defer, without prohibiting target systems from retaining their own normal authorization controls.

## Comparative Assessment

| Dimension | A — Trusted Executor | **B — Independent Enforcement (accepted)** | C — Federated Enforcement |
|---|---|---|---|
| INV-07 as described | **Fails** | **Satisfiable by explicit broker checks** | **Satisfiable with more distributed controls** |
| Confused-deputy resistance | Insufficient | **Strong design fit** | Strong but more complicated |
| Request-bound approval | Relying on governance assertion | **Broker-verifiable constraints** | Multiple enforcement contexts |
| Privileged credential discipline | Possible but concentrated | **Broker-controlled** | Distributed privileged domains |
| Failure semantics | Simple but excessive trust | **Explicit boundary and safe uncertainty** | Many partial-state cases |
| Complexity | Low | **Medium** | High |
| Added verification latency | Low | **Bounded, measurable** | Potentially high |
| Compose V1 suitability | **Unacceptable as described** | **Excellent** | Excessive |

These are architectural comparisons, not a claim that the selected mechanisms are implemented or have passed tests.

## Accepted Decision and Normative Responsibilities

### Governance Control Plane responsibilities

1. **Capability/trust governance:** Establish which curated MCP capabilities are registered, trusted, enabled, discoverable and eligible under applicable context; discovery never itself authorizes invocation (INV-05).
2. **Trusted decision context:** Coordinate authorization using validated principal, agent/client, workload, delegation, operation, target/resource and relevant environmental context; reject model-sourced role/authority claims (INV-01–INV-04).
3. **Policy and risk decisions:** Apply the selected OPA + application-policy baseline to determine deny, allow or approval-required outcomes. This ADR does not decide rule language, policy topology, risk taxonomy or cache use.
4. **Approval coordination:** Obtain/record eligible human decisions when required, tied to immutable request intent and bounded applicability. An approval alone does not override otherwise invalid authorization (INV-06).
5. **Constrained execution authority:** Ensure an eligible request can proceed to independent verification with bounded authority for its intended operation, principal/delegation, resource/arguments and validity constraints. **The exact representation, issuer, attestation mechanism, lifetime and single-use enforcement are deferred to ADR-08.02 and Domain 06/07.**
6. **Controlled administration/evidence:** Governance configuration and approval changes are authorized and attributable, with minimized correlated evidence. Exact APIs, storage schema and audit durability remain open.

### MCP Gateway responsibilities at the boundary

1. Serve the accepted client-facing MCP protocol boundary using the official SDK under the subsequently selected protocol/gateway model.
2. Validate applicable client access and protocol contract, route legitimate governance operations, reject unsupported requests without privileged fallthrough, and maintain necessary correlation.
3. Never grant execution privilege based on prompt content, untrusted metadata, unverified agent claims or a mere tool-listing response.
4. Never act as a substitute for the broker's independent execution verification. Gateway authentication or `allow` assertions are **not sufficient broker authority**.

### Execution Data Plane / Secure Execution Broker responsibilities

1. **Independently verify before dispatch:** Authenticate the relevant calling workload and independently validate verifiable, currently applicable, request-constrained execution authority. Ensure the executed operation/target/arguments and principal/delegation context match applicable authorized constraints. **Authenticated workload identity alone does not authorize arbitrary tool calls.**
2. **Approval enforcement:** Where approval is required, refuse dispatch absent a valid, unexpired, request-bound eligible approval and applicable execution authority. Modification, invalidation or impermissible reuse must not authorize protected work.
3. **Controlled credential access:** Acquire/use scoped downstream credentials within the trusted execution boundary and never return them to an agent/model or other unauthorized workload (INV-09). Exact Vault auth and credential lifecycle are deferred.
4. **Enforced upstream dispatch:** Route privileged invocation to enrolled protected MCP servers and prevent alternate ungoverned access paths under the stated threat model. Exact dispatch/transport/network controls belong to Domains 04, 08 and 11.
5. **Accurate outcomes:** Distinguish rejection, pending approval when applicable, confirmed completion, failure and uncertainty. Never turn timeout/crash/unknown execution into false success or blindly repeat non-idempotent work (INV-10).
6. **Minimal evidence:** Correlate broker verification, dispatch attempt and observed outcome with trusted initiating context and relevant governance/approval decisions without leaking raw tokens, secrets, prompts or unnecessary sensitive outputs (INV-11).

### Cross-plane guarantees

- **Least privilege:** Effective authority cannot exceed applicable user, agent, client, operation, resource and contextual restrictions.
- **Deny by default:** Unsupported/inapplicable authorization or approval does not cause privileged dispatch.
- **No unverified fail-open:** Unavailable identity, policy, approval, credential or audit dependencies must not produce unauthorized permission. The specific handling of previously valid authorization, caching and audit outage is deferred, subject to ADR-000 invariants and accepted Domain 01 failure requirements.
- **Scope and freshness:** A broker-side verification mechanism must enforce the chosen request-bound authority model, but this ADR does **not** mandate synchronous control-plane consultation for every invocation or preselect live OPA re-evaluation versus verifiable constrained artifacts.
- **Revision/revocation/consistency:** How policy/tool changes, revocation, approval state and execution authority stay coherent under concurrency and failure remains for ADR-02.05, Domain 07, Domain 08 and Domain 10.
- **No automatic federation:** Ordinary target-system authorization may still apply; this option does not require separate policy agents or independently administered governance per protected MCP server.

### Logical Flow (illustrative, not a settled protocol/ordering contract)

```mermaid
flowchart TD
    Client[Authenticated agent / MCP client request] --> Gateway[MCP Gateway]
    Gateway --> Governance[Governance: trusted identity / eligibility / policy / risk]
    Governance --> Decision{Governance outcome}
    Decision -->|Deny| Reject[Governed denial]
    Decision -->|Approval required| Approval[Bound eligible human review]
    Approval -->|Rejected / invalid / expired| Reject
    Approval -->|Approved and applicable| Authority[Constrained execution authority]
    Decision -->|Allow| Authority
    Authority --> Broker[Independent Execution Broker]
    Broker --> Verify{Applicable authority verified?}
    Verify -->|No| Reject
    Verify -->|Yes| Dispatch[Controlled privileged dispatch]
    Dispatch --> Upstream[Enrolled protected MCP server]
    Upstream --> Target[Protected target]
    Dispatch --> Outcome[Confirmed / failed / uncertain result]
    Reject -.-> Evidence[Minimized correlated audit]
    Broker -.-> Evidence
    Outcome -.-> Evidence
```

**Diagram caveats:** It is not a decision on protocol response patterns, approval interaction model, exact timing of checks, authority-token format, direct control-plane/broker RPCs, durable transactions, eventual consistency, target identity mechanism or the number of checks. All supported negotiated MCP behavior must remain protocol-correct. An approval review is not itself sufficient to dispatch; applicable authorization and broker checks still govern.

### Illustrative Security Scenario (not a fixed tool contract)

A human authorizes a bounded action against `staging-service-a`, and a demonstration agent requests the relevant curated MCP tool. Even if governance determines that the request is eligible (and obtains approval when required), the broker may dispatch only after its independent verification succeeds. If someone changes the target to `production-service-a`, modifies restricted arguments, reuses invalid execution authority or forges `approved=true`, the broker must refuse privileged dispatch. Tool names and resource fixtures are illustrative only; no arbitrary shell or real host administration is authorized.

## Rationale

Option B directly reinforces INV-07's independent execution verification, INV-06's request-bound approval, INV-09's credential separation and ADR-01.02's distinct principal responsibilities. It prevents a gateway or model-originated assertion from being sufficient to exercise privileged target capabilities. Compared with federated enforcement, it offers clear ownership and deterministically testable controls at manageable implementation and Compose complexity. It fits ADR-02.01's separated broker workload without prescribing unnecessarily distributed policy infrastructure.

## Consequences, Risks and Mitigations

**Benefits**

- Clear answer to who determines eligibility versus who performs the final privileged enforcement.
- Broker remains an independent rejection point for forged, modified, expired, mismatched or replayed execution requests.
- Downstream secrets remain outside agent and client-facing contexts.
- Operational evidence distinguishes governance decisions, approval actions, verification and actual execution outcomes.
- Verification overhead and upstream processing can be instrumented separately under ADR-01.05.

**Costs / risks**

- Constrained authority requires robust request binding, trusted context, replay control and state consistency.
- A broker-side check can become superficially independent if it merely trusts caller-supplied fields or cached unauthenticated decisions.
- Revocation, policy change and upstream partial failure may create race conditions or ambiguous completion.
- Incorrect network exposure can negate enforcement irrespective of logical plane boundaries.

**Mitigations**

- Implement concrete authorization/approval integrity in ADR-06–08 rather than relying on an `approved` boolean or gateway service identity.
- Define failure, freshness and concurrency guarantees in ADR-02.05/07/08/10; require explicit unknown outcomes and safe non-idempotent retries.
- Define actual broker-only privileged network and credential restrictions in ADR-09/11, then test real bypass attempts.
- Treat structured audit as an operational security requirement, not generic optional debug logging.

## Dependencies and Follow-on Decisions

| ADR | Required consequence; implementation deferred |
|---|---|
| **02.03** | Intercomponent authority/request contract, authentication, response and version rules |
| **02.04** | Trusted identity/delegation, immutable request intent references and correlation across the plane boundary |
| **02.05** | Dependency behavior, freshness, policy/approval changes, retries, failure and consistency guarantees |
| **03.02–03.05** | Gateway middleware, backend interfaces, validation, orchestration, cancellation and errors |
| **04.01–04.08** | MCP gateway approach, protocol lifecycle/capability/transport correctness and invocation routing |
| **05.01–05.06** | Agent is demonstrative and not an authorization source; adversarial tool selection remains contained |
| **06.01–06.04** | Human/client/agent/workload auth, validated delegation, token/audience/claims and service authentication |
| **07.01–07.05** | Contextual policy, OPA topology, PDP/PEP placement, registry trust, risk and policy freshness |
| **08.01–08.05** | Approval workflow, exact-request integrity, bounded single-use execution authorization, broker dispatch and unknown outcomes |
| **09.01–09.02** | Broker-side Vault access and restricted downstream credential lifecycle |
| **10.01–10.04** | Ownership, state machine persistence, atomic transitions, retries and evidence durability |
| **11.01–11.04** | Network/host bypass controls, workload isolation and constrained Ollama connectivity |
| **12.01–12.05** | Cross-plane tracing, SLIs, minimized security audit and operational diagnostics |
| **13.01–13.05** | Deterministic broker verification, impersonation, replay, bypass, fault and measured latency tests |

## Validation Requirements

| ID | Scenario | Required evidence / pass condition |
|---|---|---|
| **V-02.02-01** | Gateway sends authenticated request with unverified `allowed` or `approved` claim | Broker rejects privileged dispatch; caller authentication alone never suffices |
| **V-02.02-02** | Valid request authority paired with altered tool, operation, resource or constrained arguments | Broker rejects mismatch without privileged target invocation |
| **V-02.02-03** | Expired, rejected, modified, invalid or impermissibly replayed approval/execution authority | No dispatch authorized by invalid or stale approval/authority |
| **V-02.02-04** | Valid broker/gateway workload credential without valid principal/delegation/operation authority | No privileged dispatch; independently evaluated restrictions apply |
| **V-02.02-05** | Identity/policy/approval/credential dependency outage | No unauthorized fallback, and any permitted handling of previously valid authority complies with later explicit freshness/cache contract |
| **V-02.02-06** | Broker crash, upstream timeout, partial execution and non-idempotent retry | No false confirmed success or unsafe unintended duplicate effects; uncertainty represented and correlated |
| **V-02.02-07** | Agent or gateway attempts ungoverned upstream/host/alternate route | Bypass fails within stated threat/environment scope; no proof based solely on diagrams |
| **V-02.02-08** | Allowed, denied, review-required and failed paths | Trustworthy trace/audit connection across initiating/delegated identity, policy, approver (if relevant), independent broker check, dispatch and outcome; no prohibited sensitive evidence |
| **V-02.02-09** | Controlled load and broker verification benchmarks | Capture verification latency and governance-added overhead separately from upstream work, human review and Ollama inference; no uncalibrated numeric claims |
| **V-02.02-10** | MCP client exercises supported lifecycle and unsupported requests | Negotiated protocol-correct behavior; no privileged fallthrough or accidental capability exposure |

**Validation status:** Requirements accepted, not yet implemented/executed. Domain 13 owns concrete test fixtures, harnesses, pass/skip/inconclusive evidence and performance reporting. ADR-01.05's security gates remain binding; illustrative numeric targets remain provisional.

---

# 3. Cross-Slice Consistency, Traceability & Explicit Non-Decisions

## 3.1 Combined Interpretation

ADR-02.01 makes the **Gateway / consolidated Governance / Secure Execution Broker** physically distinguishable application runtime boundaries. ADR-02.02 makes the **Governance authority / independent Broker enforcement** responsibilities explicit. These are complementary rather than interchangeable:

- Separating deployments **without** verifying execution authority would not satisfy ADR-02.02 or INV-07.
- Independent verification inside a single process could preserve a logical check, but would not deliver the chosen broker workload separation in ADR-02.01.
- More services or more policy engines are not inherently more secure; each added trust edge requires verification.

```mermaid
flowchart TD
    Domain01[Accepted Domain 01: bounded use cases, actors, guarantees, operations, quality]
    D201[ADR-02.01 B: hybrid deployment boundary]
    D202[ADR-02.02 B: governance authority / independent execution enforcement]
    Contracts[Open ADR-02.03–02.05: communication, context and failure semantics]
    Details[Open Domains 03–12: implementing mechanisms]
    Evidence[Domain 13: deterministic validation and measured evidence]
    Domain01 --> D201
    Domain01 --> D202
    D201 --> Contracts
    D202 --> Contracts
    Contracts --> Details
    Details --> Evidence
```

## 3.2 Traceability to Accepted Product Use Cases and Requirements

| Accepted product obligation | Architectural consequence in this batch | Representative verification |
|---|---|---|
| **UC-01, FR-02, INV-05** Governed discovery | Gateway/governance separate capability exposure from invocation authority | V-02.02-10; V-01.03-01/02 |
| **UC-02/03, FR-04/07/08, SEC-03/07** Protected allow/deny | Independently deployed broker verifies relevant execution authority before dispatch | V-02.02-01/02/04 |
| **UC-04/05, FR-06, SEC-06** Approval integrity | Governance coordinates review; broker enforces applicable bound authority | V-02.02-03/08 |
| **UC-06, FR-10/11, SEC-10** Fault/unknown results | Independent component faults require safe degradation, explicit uncertainty and non-idempotent safeguards | V-02.01-04; V-02.02-05/06 |
| **UC-07, SEC-08/14** Bypass resistance | Separate privileged broker and enforce actual network/host isolation | V-02.01-02/03; V-02.02-07 |
| **UC-08, FR-12/14, SEC-11** Investigation | Correlation crosses deployments/planes; audit remains minimized | V-02.01-06; V-02.02-08 |
| **ADR-01.04** Reproducible operations | Coherent Compose, repeatable provisioning, security readiness and state-safe recovery | V-02.01-01/05/08 |
| **ADR-01.05** Risk-tiered quality | Security gates remain hard; performance/resource outcomes measured | V-02.01-07; V-02.02-09 |

## 3.3 Explicit Non-Decisions Register

These decisions **do not** select:

1. **ADR-02.03:** HTTP vs gRPC or other internal transport, API endpoints, request/response schemas, internal call direction, version negotiation, synchronous versus asynchronous intercomponent communication.
2. **ADR-02.04:** Canonical request identity, authorization-context envelope, propagation schema, trace/baggage fields, principal/delegation mapping or immutable intent representation.
3. **ADR-02.05:** Availability/dependency matrix, transaction/consistency guarantees, authority freshness and revocation windows, circuit breakers, retry/failover/recovery behaviors.
4. **Domain 03:** Detailed .NET project structure, modular monolith internals, Clean Architecture/CQRS/vertical slices, background workers or repository boundaries.
5. **Domain 04:** Transparent proxy versus curated virtual MCP server versus hybrid; protocol versions, transport/session models, exact tool listing/routing, resources/prompts, Tasks, sampling, elicitation and other optional extensions.
6. **Domain 05:** Model selection, agent autonomy, memory, planning, workflow, local inference settings or guardrail design.
7. **Domain 06:** Keycloak realm/client setup, OAuth/OIDC flows, token exchange, exact claims/audiences and workload authentication methods.
8. **Domain 07:** OPA process/deployment placement, PDP/PEP implementation, RBAC/ABAC language, policy snapshots/cache semantics, registry schema and risk taxonomy.
9. **Domain 08:** Approval UX/state machine, constrained authorization encoding/signature, exact single-use/replay algorithm, broker jobs/queues, dispatch retries and cancellation.
10. **Domains 09–10:** Vault auth/rotation/leases, PostgreSQL schemas/ownership, transaction boundaries, persistence concurrency, audit integrity/retention/backup/recovery.
11. **Domains 11–12:** Exact Docker network graph, ports, mounts, firewall/privilege rules, host Ollama routing, OTel pipeline, log storage, dashboards and alerts.
12. **Domain 13 / ADR-01.05 calibration:** Concrete test fixture/layer allocation, CI decisions, sample sizes, production-equivalent SLOs, exact resource budgets, binding latency/availability thresholds.

**No additional mandatory infrastructure is introduced** by this batch. Changes to the selected boundaries or to a mandatory product invariant require an explicit ADR amendment or superseding decision.

## 3.4 Completion and Change Control

- **Accepted on 2026-11-24 by explicit project-owner selection:** ADR-02.01 Option B and ADR-02.02 Option B.
- **Preserved:** ADR-000 v2 remains `Proposed`; ADR-01.01–01.05 remain `Accepted` and unchanged.
- **Not yet proven:** Runtime isolation, credential containment, direct-route bypass resistance, request-bound authorization, broker verification, restart/failure correctness, MCP conformance, SLOs or resource feasibility.
- **Evidence required:** Complete the specified deterministic scenarios, record actual artifacts and report `passed`, `failed`, `skipped` or `inconclusive` transparently. No skipped/inconclusive security test silently counts as a pass.
- **Change discipline:** Document significant design changes in the owning numbered ADR, retaining rationale and supersession traceability; do not reinterpret a logical arrow as an implicit chosen implementation.
- **Next Domain 02 slice:** **ADR-02.03 — Component Communication, Internal APIs & Contract Versioning**, followed by **ADR-02.04 — Request Identity, Correlation, Context Propagation & Ownership** and **ADR-02.05 — Failure Domains, Dependency Behavior & Consistency Guarantees**. Subsequent Domain 04/03/06–13 work should use these accepted responsibilities without prematurely deciding their mechanisms.
