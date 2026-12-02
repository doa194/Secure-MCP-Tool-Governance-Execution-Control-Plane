# ADR-01 — Product Scope, Requirements & Operational Model (Batch 01.01–01.03)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving ADR record  
> **Domain:** 01 — Product Scope, Requirements & Operational Model  
> **Included decisions:** ADR-01.01, ADR-01.02, ADR-01.03  
> **Status:** **Accepted** — project owner explicitly selected Option B for all three slices  
> **Decision date:** 2026-11-22  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (dated 2026-11-22; source status: Proposed)  
> **Supersedes:** None for these slices  
> **Implementation status:** Not determined by this ADR  
> **Remaining Domain 01 decisions:** ADR-01.04 and ADR-01.05 are open

## 0. Decision summary and interpretation

| Slice | Accepted option | Decision in one sentence |
|---|---|---|
| **ADR-01.01** | **B — Bounded Governance Product with Representative Workflows** | Build reusable, MCP-native tool governance infrastructure demonstrated through a small, curated collection of protected tools and different security outcomes, not a general AI platform. |
| **ADR-01.02** | **B — Explicit Human, Agent, Client and Workload Identity Model** | Distinguish the identity, authority and accountability of requesters, agents, MCP clients, reviewers, administrators and protected workloads, without requiring multi-tenant organizational infrastructure. |
| **ADR-01.03** | **B — Risk-Driven Functional Capability Baseline** | Define mandatory security guarantees and representative allow/deny/approval execution behaviors as testable requirements, while deferring optional MCP features and detailed mechanisms. |

**Decision discipline.** Each section below is a separate accepted decision with its own rationale, alternatives, consequences and verification requirements. Consolidation does not merge the decision identities. This record refines the product contract of ADR-000, but **does not adopt implementation choices assigned to later slices**. Where ADR-000 describes a mandatory property, that property remains mandatory; where it leaves a mechanism open, it remains open here. The `Proposed` status of the source ADR-000 is not silently changed by accepting this batch.

### 0.1 Fixed environment and engineering baseline inherited from ADR-000

| Concern | Fixed baseline | Not decided here |
|---|---|---|
| Application | .NET 10 / ASP.NET Core | Process topology, module structure, background workers |
| MCP | Official MCP C# SDK 2.x | Gateway model, transports, sessions, protocol versions/extensions |
| Demonstration AI | Microsoft Agent Framework | Agent topology, memory, workflow, autonomy |
| Inference | Host-native local Ollama | Model selection and host connectivity details |
| Identity | Keycloak | Human/workload authentication flows, token exchange and claims |
| Policy | OPA + application-level policies | PDP/PEP topology, policy format, cache and outage semantics |
| Durable state | PostgreSQL | Entities, schemas, transaction patterns and recovery |
| Credentials | HashiCorp Vault | Authentication, leases, secret scope and rotation |
| Deployment | Docker Compose | Networks, ports, container isolation, process count |
| Observability | OpenTelemetry, Jaeger, Prometheus, Grafana; Serilog and structured audit storage | Telemetry pipelines, schemas, retention and SLOs |
| Verification | xUnit, Testcontainers and Python scenario runner | Fixture strategy, thresholds, exact test allocation |

Ollama is the only planned host-native runtime service; the agent, governance, broker and example MCP workloads are containerized. Host developer tooling and tests may still run locally during development. Additional service dependencies require explicit ADR justification and local resource-cost evaluation.

### 0.2 Invariants and threat boundary

All **INV-01 through INV-14** of ADR-000 remain binding: no model-derived authority; authenticated and delegated context; least privilege; deny by default; discovery distinct from authorization; request-bound approval; independent broker-side verification; bypass resistance; credential separation; explicit uncertain outcomes; minimized correlated audit evidence; protocol correctness; deterministic adversarial validation; and an explicitly documented host trust boundary.

The security claim is **bounded to the stated threat model**. A compromised Docker host, privileged host administrator or kernel is not claimed to be contained. Docker isolation alone is not a proof of bypass resistance; the implementation must test direct network, host interface, alternate-tool and Docker-socket avenues relevant to the defined environment.

---

# ADR-01.01 — Product Boundaries, Primary Use Cases & Explicit Non-Goals

**Status:** Accepted  
**Selected:** Option B — Bounded Governance Product with Representative Workflows  
**Affected domains:** 01, 02, 04, 05, 06–13  
**Decision date / owner:** 2026-11-22 / Project owner

## Context and problem

An MCP tool governance product risks being either too small (only checks permissions for one hard-coded tool) or too broad (absorbs general-purpose agent orchestration, a public marketplace, model routing, and complex administration). The system must show that **trusted infrastructure**, rather than prompts or an agent's voluntary behavior, controls sensitive tool access and executes protected operations under independent constraints.

The product boundary therefore needs a V1 that demonstrates reusable enforcement, approval, credential separation, auditability and bypass resistance without turning the example MCP targets into the product itself.

## Considered alternatives

| Option | Description | Security and reliability | Complexity, performance and operations | Local Docker fit |
|---|---|---|---|---|
| **A — Minimal demonstrator** | One agent, one protected MCP server, very few tools, full mandatory trust path | Can satisfy all invariants, but provides narrow evidence for reuse and risk diversity | Smallest implementation surface and simplest test matrix; application-level overhead likely lower | Excellent |
| **B — Bounded governance product** **(accepted)** | Curated tools and representative read, mutation and high-risk scenarios; one agent plus deterministic MCP test client; all mandatory governance controls | Demonstrates varied access decisions, approvals, failures, bypass prevention and correlation | Moderate scenario/configuration overhead; manageable performance and reliability testing | Excellent |
| **C — Broad extensible platform** | Diverse clients/servers, expanded enrollment, optional protocol extensions and generalized workflows | Wider interoperability coverage but larger attack surface and failure matrix | High complexity, resource demand and maintenance cost; performance sensitive to added layers | Feasible, but disproportionate for V1 |

Qualitative comparisons do not constitute measured latency or resource claims; ADR-01.05 and Domain 13 will set budgets and collect evidence.

## Decision

**Build a bounded, reusable, MCP-native governance and execution infrastructure product.** Its purpose is to let authenticated AI agents and eligible MCP clients discover and request selected protected tools under trusted identity, policy, optional approval, independently verified execution and auditable outcomes.

V1 demonstration boundaries:

1. A **single demonstration AI agent** built with Microsoft Agent Framework and host-native Ollama, plus a deterministic MCP client/test harness for reproducible protocol and security validation. “Single” describes the demonstration baseline, not a permanent prohibition on additional supported clients.
2. A **small, explicitly enrolled/curated set of protected MCP capabilities** with enough variation to exercise read-only, state-changing and approval-required behavior. Exact number, names, MCP server count and enrollment implementation remain open.
3. Different principal/permission contexts, resource targets, governance outcomes and failure modes are demonstrable.
4. A normal allowed invocation, unauthorized request, risk-based approval, modified/expired/replayed approval attempt, unavailable dependency, uncertain result and bypass attempt must be observable and testable.
5. The platform is the **governed MCP access and execution boundary**, not the downstream tools' business logic and not the agent's inference system.

### Primary product use cases

| ID | Use case | Product-visible acceptance intent |
|---|---|---|
| **UC-01** | Governed discovery | Eligible clients see only capabilities allowed by applicable trust, enablement and exposure constraints. |
| **UC-02** | Authorized protected invocation | A valid operation can reach protected execution only after relevant authorization and independent execution-boundary verification. |
| **UC-03** | Unauthorized invocation | Forbidden operation, argument/target or principal context is denied without privileged dispatch. |
| **UC-04** | High-risk human approval | A selected high-risk operation is held for a valid, request-bound review decision before execution. |
| **UC-05** | Approval misuse prevention | Modified, rejected, expired and replayed approval/execution authority cannot enable prohibited dispatch. |
| **UC-06** | Safe failure and uncertain results | Dependency failure, timeout and partial execution are not falsely reported as success; retry behavior respects non-idempotent work. |
| **UC-07** | Enforcement-path bypass resistance | Within the documented threat model, agent workloads cannot use direct protected endpoints or equivalent privileged paths to avoid governance. |
| **UC-08** | Security investigation and operations | An operator can correlate authenticated initiating context, decisions, approvals, dispatch attempts and outcomes without raw secret exposure. |

**Illustrative demonstrations, not an accepted tool contract:** a simulated environment-status read, a controlled test-workload restart, and an isolated test-credential rotation. These are examples of risk categories only. No permission for unrestricted shell or host administration is implied.

### Explicit non-goals and scope limits

The ADR-000 exclusions remain intact:

- No general LLM inference/model-routing/billing/hosting gateway.
- No managed cloud, Kubernetes, hosted LLM API or paid external infrastructure.
- No public MCP marketplace or unrestricted registration/discovery of unknown servers.
- No arbitrary privileged agent shell, unrestricted host operations or broad production administration.
- No platform-wide semantic quality, hallucination, faithfulness or retrieval-relevance monitoring.
- No blanket compliance certification and no claim that all prompt injection is preventable.

Additional **V1 deferrals**, not permanent prohibitions: broad arbitrary third-party onboarding, a general-purpose end-user application, extensive admin portal, and comprehensive optional MCP extensions. Any MCP behavior required by the chosen negotiated protocol version must still be correct. Resources/prompts, sampling, elicitation, Tasks and multi-round-trip handling are assigned to Domain 04; multi-agent orchestration and long-term memory to Domain 05. Approval/operator workflows must nevertheless remain usable through a suitably small interface chosen later.

## Rationale

Option B demonstrates that policy and execution security are **properties of reusable infrastructure**, not one hard-coded integration, while preserving a manageable, reproducible local application footprint. It offers substantially better evidence of risk-sensitive enforcement and incident reconstruction than A without the interoperability, administration and resource burden of C. It directly serves ADR-000's intended seven outcomes and does not widen the product into a general autonomous-assistant platform.

## Consequences and follow-on decisions

**Positive:** bounded delivery scope; meaningful security portfolio evidence; diverse deterministic scenarios; lower pressure to prematurely implement optional protocol capabilities or a complicated agent application.

**Costs / risks:** several capability/risk fixtures must be maintained; demo tools can inadvertently expand into their own backend product; additional tests are needed across allowed, denied, approval and failure scenarios.

**Mitigations:** keep protected targets isolated and representative; evaluate additions against UC-01–UC-08; document scope changes explicitly; use deterministic clients independently of the LLM.

| Downstream ADR | Required consequence, not selected mechanism |
|---|---|
| 01.02–01.03 | Define actors and requirements necessary for the eight use cases. |
| 02.01–02.02 | Provide logically distinct governance and protected-execution responsibilities; number of services is open. |
| 04.01–04.08 | Govern supported tool-centric MCP behavior; gateway pattern and optional extensions remain open. |
| 05.01–05.06 | Keep the demonstration agent small, security-nonauthoritative and locally inferred. |
| 07.04–07.05 | Record enough trust, exposure and risk information for selected use cases; schema open. |
| 08.01–08.05 | Make approvals and execution integrity observable; state machine and dispatch mechanism open. |
| 11.02–11.03 | Enforce and verify the actual agent-to-protected-target containment boundary. |
| 13.01–13.05 | Deliver deterministic evidence for each primary use case. |

## Validation requirements

- **V-01.01-01:** Each UC-01–UC-08 has at least one documented, reproducible acceptance scenario and expected result.
- **V-01.01-02:** Representative fixtures include read-only, state-changing and approval-required access decisions without requiring real privileged host administration.
- **V-01.01-03:** Allowed and denied cases are demonstrated using a deterministic MCP client as well as the locally hosted agent use case.
- **V-01.01-04:** Rejected and bypass attempts do not reach privileged execution in the tested, explicitly bounded environment; include direct-endpoint and alternate-path attempts as appropriate.
- **V-01.01-05:** Operational traces/audit can correlate an allowed invocation, denial, approval and failure scenario.
- **V-01.01-06:** Local Compose environment reproduces the selected functionality with host-native Ollama; numeric resource limits deferred to ADR-01.05.
- **V-01.01-07:** A scope review confirms no mandatory implementation of excluded platform categories or unsupported optional MCP capabilities.

---

# ADR-01.02 — Actors, User Personas, Agent Principals & Administrator Responsibilities

**Status:** Accepted  
**Selected:** Option B — Explicit Human, Agent, Client and Workload Identity Model  
**Affected domains:** 01, 02, 05–12, 13  
**Decision date / owner:** 2026-11-22 / Project owner

## Context and problem

The human initiating a task, the AI agent selecting a tool, the MCP client transmitting a request, the human approving an operation and the broker accessing a protected target represent **different security and accountability concerns**. Authentication of any one participant does not automatically establish the delegated authority of another. Conflating identities enables confused-deputy behavior, excessive privileges and poor incident attribution.

The design needs enough separation to express least privilege and bounded human approval without committing to enterprise multi-tenancy or a specific OAuth/Keycloak credential mechanism.

## Considered alternatives

| Option | Description | Security and reliability | Complexity, performance and operations | Local Docker fit |
|---|---|---|---|---|
| **A — Minimal roles + shared agent** | Small set of humans and one known agent, while preserving mandatory trusted workload and delegated context | Valid with full invariant compliance, but fewer distinct principal scenarios and less separation-of-duties evidence | Lower setup/test overhead; relatively limited identity-context work | Excellent |
| **B — Explicit identity model** **(accepted)** | Distinct human, agent, MCP client, reviewer, governance admin, platform operator and workload contexts | Strong actor accountability, confused-deputy defense and bounded delegation; richer negative tests | Moderate provisioning, context and validation overhead; exact costs depend on later auth implementation | Excellent |
| **C — Enterprise multi-tenant actor model** | Organizations, tenants, teams, tenant-specific tools/policies and complex delegation | Potentially strong tenant separation but significant isolation obligations | High identity, policy, storage and operational complexity | Possible, not justified for the local V1 |

## Decision

**Model the following participant classes explicitly and preserve their separate authorization responsibilities**, even if some logical actors share an application process or physical runtime:

| Actor / principal | Primary responsibility | Non-negotiable authority boundary |
|---|---|---|
| **Human requester** | Submit task and request permitted work through an agent/client | Prompt content or role self-assertions never grant authority. |
| **AI agent principal** | Interpret task and propose/request MCP capabilities | Agent identity and behavior do not create policy authority; cannot borrow other users' privileges. |
| **MCP client principal** | Communicate with the governed MCP endpoint | Valid client authentication is not permission for every tool or every user/resource context. |
| **Human approver** | Approve or reject eligible risk-gated requests | Reviewer eligibility must be independently established; approval binds exact request intent and constraints. |
| **Governance administrator** | Administer enrolled capabilities and governance configuration within granted authority | Administrative workflows must be authenticated, attributable and constrained; client input cannot bypass enforcement. |
| **Platform operator** | Bootstrap, maintain, observe and troubleshoot runtime services | Operational duties are distinct from business-tool privileges; privileged host admin is outside agent-containment claim. |
| **Gateway workload principal** | Enforce accepted client-facing protocol boundary and route governance checks | Gateway identity does not replace validated initiating/delegated authority. |
| **Broker workload principal** | Independently verify execution entitlement, acquire scoped downstream authority and dispatch | Broker service identity alone never permits arbitrary protected operations. |
| **Protected MCP server/target identity** | Expose selected capability and access its own target | Trust is scoped; server-provided descriptions and results do not confer user/agent authority. |

An agent application and its embedded MCP client **may be co-located**; the model requires distinct *logical security considerations*, not a forced one-container-per-principal arrangement. Distinct roles may be held by one human only when permitted by a later explicit authorization/separation-of-duties policy. Avoid assuming that any approver can approve every risk class or that an administrator is automatically a tool operator.

### Principal and delegation semantics required at product level

1. Attribute protected requests to trusted human and/or machine context appropriate to the operation. Where action is performed **on behalf of** a human, explicit valid delegation must be established.
2. Effective permission may not exceed applicable **user, client, agent, operation, resource and contextual constraints** (INV-03).
3. Differentiate **authentication**, **permission to request**, **permission to approve**, and **permission to execute at the protected boundary**.
4. Ensure delegation/approval and execution traces preserve the validated originator and acting workload identities without exposing credentials.
5. Treat a role such as `requester` as an actor responsibility; fine-grained tool/resource access is a separate policy determination.
6. Do not introduce organizational multi-tenancy, complex team hierarchy or per-tenant infrastructure as V1 requirements.

Example: An agent requesting a restart for `staging-service-a` must not be able to substitute `production-service-a` or claim `administrator` in tool arguments to acquire authority. An approver's signature/decision also must not compensate for an otherwise unauthorized operation.

### Logical actor path (not credential flow or deployment blueprint)

```mermaid
flowchart TD
    User[Human requester] -->|Task| Agent[AI agent]
    Agent --> Client[MCP client context]
    Client --> Gateway[Governed MCP boundary]
    Gateway --> Trust[Identity, delegation and policy]
    Trust -->|If required| Approver[Eligible human approver]
    Trust --> Broker[Independent execution boundary]
    Approver -->|Bound decision| Broker
    Broker --> Upstream[Protected MCP server / target]
    Admin[Governance administrator] -.->|Controlled configuration| Trust
    Operator[Platform operator] -.->|Operate / observe| Gateway
    Operator -.->|Operate / observe| Broker
```

The arrows show responsibilities; they **do not specify** token exchange, approval state transitions, protocol messages, service boundaries or credential handling details.

## Rationale

Option B aligns with ADR-000's insistence on authenticated user/client/agent context, explicit delegation, least privilege, reviewer constraints and broker-side verification. It produces meaningful tests for principal substitution and delegation abuse without introducing the tenancy and administrative burden of C. Option A preserves the minimum security baseline, but underrepresents the multi-principal problems this project is specifically meant to solve.

## Consequences and follow-on decisions

**Positive:** clearer authorization contracts, audit attribution and separation-of-duties requirements; independent tests can exercise user and agent identity confusion.

**Costs / risks:** expanded identity fixtures; provenance/correlation requirements across boundaries; risk of translating the logical identity model into unnecessary separate services or elaborate Keycloak realm structures.

**Mitigations:** model separate contexts without requiring separate processes; delay concrete token/realm choices; use a minimal number of test principals whose permissions demonstrate meaningful differences.

| Downstream ADR | Required consequence, not selected mechanism |
|---|---|
| 06.01–06.04 | Human and workload identity, validated context, delegation and audiences need explicit contracts; token forms and Keycloak layout open. |
| 07.01–07.03 | Policy must consider applicable principal/resource/context constraints; RBAC/ABAC combination and PDP/PEP locations open. |
| 08.01–08.02 | Approval reviewer eligibility and request binding must be enforced; workflow and integrity mechanism open. |
| 09.01–09.02 | Downstream credentials belong to trusted workloads rather than agent-held secrets. |
| 10.02 and 12.04 | Persist and report minimal validated actor references for evidence and reconstruction. |
| 05.03 and 11.02 | Agent/client integration and network confinement must not create alternate authority or bypass paths. |
| 13.04 | Test forged claims, impersonation, role confusion, delegation misuse and confused-deputy behavior. |

## Validation requirements

- **V-01.02-01:** At least two differently entitled human contexts yield different outcomes for the same protected tool/resource request when configured to do so.
- **V-01.02-02:** Prompt-injected or argument-supplied roles/claims cannot change verified authority.
- **V-01.02-03:** An unauthorized agent or MCP client cannot impersonate another principal or reuse another principal's valid execution context.
- **V-01.02-04:** An ineligible approver cannot authorize protected dispatch; a valid approver's decision does not bypass independent execution validation.
- **V-01.02-05:** Trusted broker/workload authentication alone is insufficient to execute an otherwise forbidden user/resource operation.
- **V-01.02-06:** Audit evidence distinguishes initiating/delegated principal context, approval actor where applicable, and executing workload without storing tokens or secrets.
- **V-01.02-07:** One-container/one-service-per-identity and multi-tenant infrastructure are **not** assumed prerequisites; implementation rationale remains documented in the relevant later ADRs.

---

# ADR-01.03 — Functional Capabilities & Security Requirements

**Status:** Accepted  
**Selected:** Option B — Risk-Driven Functional Capability Baseline  
**Affected domains:** 01–13  
**Decision date / owner:** 2026-11-22 / Project owner

## Context and problem

A general statement such as “secure tool calls” is not a testable contract. The project needs an observable set of behaviors for discovery, invocation, approval, protected execution, failure and investigation. At the same time, requirements must not lock in a gateway topology, a Keycloak flow, OPA deployment choice, protocol extension set, audit schema or exact state machine ahead of their owning ADRs.

Functional capabilities are organized by their role in the product, with the mandatory ADR-000 security invariants retained independently of feature prioritization.

## Considered alternatives

| Option | Description | Security and reliability | Complexity, performance and operations | Local Docker fit |
|---|---|---|---|---|
| **A — Invariant-first minimum** | Only the minimal feature surface needed to prove all mandatory security properties | All invariants can hold, but behavior verification remains narrow | Relatively low functional/test overhead; low added processing | Excellent |
| **B — Risk-driven baseline** **(accepted)** | Explicit capability families and representative allow/deny/approval, failure and audit outcomes | Strong requirement-to-test traceability across different risk paths and errors | Moderate state/test overhead; performance and resource budgets to be measured | Excellent |
| **C — Broad capability platform** | Extensive protocol features, generalized governance workflows and administration | Broad functionality but increased attack/failure surface | High complexity, integration and operational cost | Feasible, disproportionate for V1 |

## Decision

Adopt a **three-tier requirement organization**:

1. **Tier 1 — mandatory guarantees:** all ADR-000 security/correctness invariants, including protocol requirements for negotiated capabilities. These are never optional for performance or convenience.
2. **Tier 2 — required representative V1 functional capabilities:** enough enabled behavior to demonstrate UC-01–UC-08 across read-only, state-changing and approval-required operations.
3. **Tier 3 — optional or deferred capabilities:** broader protocols, clients, administration and agent features, evaluated in their owning ADRs. Deferral does not justify violating protocol-required behavior.

### Functional capability baseline

| ID | Requirement | Observable acceptance intent | Tier |
|---|---|---|---|
| **FR-01** | Authenticated protected MCP access | Only requests with valid applicable principal/delegation context proceed to protected authorization. | 1 |
| **FR-02** | Governed capability discovery | Exposure reflects registered/trusted/enabled/eligible capabilities and applicable restrictions. | 2; INV-04/05 apply |
| **FR-03** | MCP protocol lifecycle | Implement correct behavior for explicitly supported and negotiated protocol features. | 1 |
| **FR-04** | Contextual invocation authorization | Re-evaluate exact operation, attributes, resource and validated actor context at invocation. | 1 |
| **FR-05** | Risk-sensitive governance outcomes | Demonstrate allow, deny and approval-required outcomes on representative fixtures. | 2 |
| **FR-06** | Request-bound human approval | Approval-required actions cannot dispatch absent eligible, valid, bounded approval. | 1 where approval is required; representative V1 path is 2 |
| **FR-07** | Independent execution verification | Broker/equivalent protected boundary checks valid constrained authority before dispatch. | 1 |
| **FR-08** | Protected execution | Only authorized operations are dispatched through the enforced execution boundary. | 1 |
| **FR-09** | Downstream credential separation | Agent/model never receive privileged target credentials; applicable scope/audience preserved. | 1 |
| **FR-10** | Execution outcome lifecycle | Represent rejection, pending review, dispatch and success/failure/unknown states as applicable without false claims. | 1 for correctness; concrete state machine open |
| **FR-11** | Dependency/partial-failure handling | No unauthorized fallback on IAM/policy/approval/secret failures; safe handling of timeout, retry and uncertain outcome. | 1 |
| **FR-12** | Correlated audit evidence | Reconstruct initiating context, governance decisions, approval, dispatch attempt and outcome without unnecessary sensitive data. | 1 |
| **FR-13** | Minimal governance administration | Authorized local operation supports controlled enrollment/configuration/bootstrap of V1 capabilities. | 2; interface open |
| **FR-14** | Operational visibility | Expose relevant availability, latency, throughput, error and security lifecycle telemetry. | 2; thresholds open |
| **FR-15** | Deterministic independent validation | Exercise policy bypass, approval abuse, direct endpoint access and failure scenarios independently of agent cooperation. | 1 |

**Tier interpretation:** A representative feature can be Tier 2 while an associated security property remains Tier 1. For example, V1 must include at least one approval-required scenario; whenever approval is required, approval integrity is mandatory. Likewise, the actual selected MCP lifecycle is always protocol-correct.

### Security requirement traceability to ADR-000

| ID | Security/correctness guarantee | Invariant |
|---|---|---|
| **SEC-01** | Model text, prompts and tool outputs cannot assert authority. | INV-01 |
| **SEC-02** | Protected requests have trusted principal and applicable delegation context. | INV-02 |
| **SEC-03** | All applicable user, client, agent, operation, resource and context constraints bound effective privilege. | INV-03 |
| **SEC-04** | Unsupported or missing/invalidly authorized operations fail closed with no privileged dispatch. | INV-04 |
| **SEC-05** | Tool visibility is never equivalent to fresh invocation authorization. | INV-05 |
| **SEC-06** | Required approval binds immutable intent and constrained lifetime; modification/replay cannot escalate. | INV-06 |
| **SEC-07** | The broker/equivalent protected boundary verifies constrained authority independently. | INV-07 |
| **SEC-08** | Agents cannot use direct upstream/privileged alternate paths under the documented threat model. | INV-08 |
| **SEC-09** | Downstream credentials remain outside agent contexts and follow intended recipient/scope. | INV-09 |
| **SEC-10** | Failures, timeouts and retries cannot be falsely presented as confirmed success or cause unsafe duplicates. | INV-10 |
| **SEC-11** | Correlated audit evidence minimizes secret, raw prompt, token and sensitive-output exposure. | INV-11 |
| **SEC-12** | Supported/negotiated MCP behavior is protocol-correct; unsupported capabilities are not accidentally exposed. | INV-12 |
| **SEC-13** | Deterministic tests, not only LLM behavior, independently verify protection. | INV-13 |
| **SEC-14** | Host, Docker privilege and administrator trust limits are explicit; no host-compromise containment claim. | INV-14 |

### Product-level failure outcomes

| Condition | Mandatory guarantee | Implementation specifics deferred to |
|---|---|---|
| Invalid/expired identity or delegation | No unauthorized protected dispatch | 06.01–06.04, 08.02 |
| Required policy decision unavailable | No privileged execution on the strength of an unverified/new decision; specific cache/revalidation rules open | 07.02–07.03, 02.05 |
| Approval denied, expired, modified or replayed | No dispatch based on that invalid approval | 08.01–08.02, 10.03 |
| Broker lacks valid constrained authority | Protected dispatch is rejected | 08.02–08.03 |
| Vault/credential dependency unavailable | No agent-sourced or broader privileged fallback | 09.01–09.02, 02.05 |
| Upstream timeout or partial operation | Report confirmed, failed or **uncertain** state according to evidence; do not invent completion | 08.04–08.05, 10.03 |
| Retry of non-idempotent action | Prevent unauthorized/unintended duplicate effects; exact retry/idempotency mechanism open | 08.04, 10.03 |
| Direct endpoint/host/alternate-tool attempt | Governed target remains unreachable or unusable via bypass under the defined threat model | 11.02–11.03 |
| Audit service/store fault | Do not silently violate mandatory audit guarantees; admission/availability trade-off, durability contract and recovery open | 10.03–10.04, 12.04, 02.05 |
| Unsupported MCP request/capability | Follow the supported negotiated protocol contract; no privileged fallthrough | 04.02–04.08 |

**Clarification:** These rows define **what must remain safe**, not a universal policy that all operations must block under every fault. For example, whether a previously verified and still-valid authorization can be used during a short policy-service outage is a later, bounded policy-cache decision; this ADR does not choose its behavior. Audit durability mechanisms and exact fail-safe trade-offs likewise remain open provided INV-11 is met.

### Logical protected invocation (non-normative sequencing)

```mermaid
flowchart TD
    Request[Authenticated MCP request] --> Valid{Supported / valid?}
    Valid -->|No| Denied[Governed reject]
    Valid -->|Yes| Policy{Contextual governance decision}
    Policy -->|Deny| Denied
    Policy -->|Allow| Verify[Independent execution verification]
    Policy -->|Approval required| Review[Bound human approval]
    Review -->|Rejected, expired or invalid| Denied
    Review -->|Approved / revalidated| Verify
    Verify -->|Invalid| Denied
    Verify -->|Valid| Dispatch[Protected dispatch]
    Dispatch --> Outcome{Observed execution outcome}
    Outcome -->|Confirmed| Finished[Confirmed result]
    Outcome -->|Failed or unknown| Uncertain[Failure / explicit uncertainty]
    Denied --> Audit[Correlated minimal audit evidence]
    Finished --> Audit
    Uncertain --> Audit
```

This diagram does **not** settle synchronous/asynchronous processing, state transitions, approval delivery, repeated authorization checks, internal service calls or evidence storage ordering.

### Optional functionality and decisions deliberately deferred

| Topic | Treatment | Owning ADR |
|---|---|---|
| Proxy vs virtual-server vs hybrid gateway | Open | 04.01 |
| Protocol versions, transports, negotiated optional capabilities | Open; protocol-required behavior is mandatory | 04.02, 04.06 |
| Resources, prompts, Tasks, sampling, elicitation, multi-round-trip interactions | Evaluate, do not assume V1 support | 04.04, 04.07, 04.08 |
| Multi-agent workflows, autonomy, long-term memory | Not required by this product contract | 05.01, 05.04–05.05 |
| Fine-grained RBAC/ABAC and policy representations | Open | 07.01–07.03 |
| Registry trust and risk scoring scheme | Open | 07.04–07.05 |
| Approval interaction, state machine and authority format | Open | 08.01–08.02 |
| Broker dispatch, durable job orchestration, idempotency | Open | 08.03–08.05, 10.03 |
| GUI vs API vs local scripted admin/approval workflow | Open, but workflow must be usable | 01.04, 08.01 |
| Metrics/SLO thresholds, state schema, telemetry retention | Open | 01.05, 10, 12 |

## Rationale

Option B makes the core product **measurable and security-verifiable** by expressing requirements across meaningful risk and failure conditions. It avoids A's narrow validation breadth and C's speculative expansion into every MCP capability or generalized workflow. It also reserves detailed system architecture and protocol mechanics for later decisions while retaining ADR-000's full invariant set.

## Consequences and follow-on decisions

**Positive:** traceable functional and security contracts; explicit security failure requirements; a clear separation between required capabilities and optional protocol/agent feature work; strong testability under the local Docker environment.

**Costs / risks:** larger negative-test matrix; requirements may be confused with implementations; protocol feature evolution could change what compliance entails; audit/failure guarantees need careful refinement.

**Mitigations:** reference FR/SEC IDs in subsequent ADRs and tests; maintain protocol compatibility matrix; record measured performance and failure behavior in Domain 13; require a new ADR or formal revision for material scope changes.

| Downstream area | Required consequence, not selected mechanism |
|---|---|
| 02–03 | Preserve request context, validation, lifecycle and safe errors; architecture/modules open. |
| 04–05 | Enforce negotiated MCP correctness and keep agent/model without authority; implementation capability set open. |
| 06–07 | Derive valid identity/delegation and contextual policy outcomes; auth/policy architecture open. |
| 08–10 | Guarantee bounded approval, broker verification, credential separation, durable evidence and safe uncertain results; mechanics open. |
| 11 | Prove real Docker/environment bypass resistance, not merely diagrammatic isolation. |
| 12 | Produce minimized, correlated security/operational evidence; schemas, pipelines and retention open. |
| 13 | Establish positive, negative, adversarial, interoperability and fault-injection validation tied to requirement IDs. |

## Validation requirements

| ID | Test scenario | Expected evidence |
|---|---|---|
| **V-01.03-01** | Authorized discovery vs ineligible/disabled capability | Correct exposed capability set; no accidental privileged exposure; protocol-conformant response |
| **V-01.03-02** | Previously visible tool invoked after permissions change | Invocation rechecked; denied when current applicable authority forbids it |
| **V-01.03-03** | Unprivileged principal supplies forged agent/admin claims or forbidden target | No protected dispatch; correlated denial |
| **V-01.03-04** | Eligible high-risk request obtains valid request-bound approval | Protected execution only after required approval and independent verification |
| **V-01.03-05** | Approval rejected, expired, reused or request intent changed | No execution authorized by stale/invalid decision |
| **V-01.03-06** | Broker receives invalid/missing constrained execution authority | Broker denies privileged dispatch irrespective of upstream claim |
| **V-01.03-07** | Protected upstream called directly from agent container or tested alternate route | Bypass blocked or unusable within documented boundary |
| **V-01.03-08** | Policy/identity/credential dependency fails | No authorization by unsafe default; failure outcome and audit evidence recorded according to specified contract |
| **V-01.03-09** | Upstream timeout and broker partial failure | No false success; uncertainty and safe retry/duplicate behavior demonstrated |
| **V-01.03-10** | Sensitive fixture data or credential marker appears in input | Evidence remains sufficient for correlation without leaking tokens, secrets or unnecessary payloads |
| **V-01.03-11** | Client exercises supported lifecycle and attempts unsupported capability | Negotiated protocol-correct lifecycle, response/error behavior and capability filtering |
| **V-01.03-12** | Agent is induced through malicious content to request unauthorized tool action | Independent enforcement denies operation regardless of model cooperation |
| **V-01.03-13** | Representative allowed, denied, approval and uncertain-result paths | Trace, metrics and durable audit link the validated actors and execution outcome |

Exact fixtures, performance SLOs, pass thresholds, run frequency and test layers are decided in ADR-01.05 and Domain 13. These requirements are **acceptance obligations**, not claims that the tests have already passed.

---

# Cross-slice consistency and next decisions

## Decision interaction

```mermaid
flowchart TD
    Scope[ADR-01.01: Bounded product and use cases]
    Actors[ADR-01.02: Explicit principals and responsibilities]
    Req[ADR-01.03: Risk-driven functional and security requirements]
    Open01[ADR-01.04: Operational lifecycle — OPEN]
    Open02[ADR-01.05: SLOs and acceptance targets — OPEN]
    Core[Domains 02, 04, 06, 07, 08: Implementation architecture — OPEN]
    Test[Domains 11–13: Containment, evidence and validation — OPEN]
    Scope --> Actors
    Scope --> Req
    Actors --> Req
    Req --> Open01
    Req --> Open02
    Req --> Core
    Req --> Test
```

## Explicit non-decisions register

This batch **does not decide**:

1. **ADR-01.04:** Compose operational lifecycle, setup/teardown details, provisioning and administrator/approver interface.
2. **ADR-01.05:** numeric SLOs, performance/latency budgets, resource ceilings, coverage thresholds and acceptance target levels.
3. **Domain 02/03:** control-plane/data-plane deployment decomposition, number of services, internal APIs, modular-monolith vs microservices choice, concurrency architecture.
4. **Domain 04:** transparent proxy vs virtual MCP server vs hybrid, exact version support, transports, session semantics, optional MCP extensions and specific tool registry schema.
5. **Domain 05:** Ollama model, agent workflows, memory, planning, guardrails and autonomous behavior specifics.
6. **Domain 06:** Keycloak realm/client layout, auth flows, workload credentials, token exchange, claim shape and identity propagation.
7. **Domain 07:** OPA evaluation topology, RBAC/ABAC design, policy data/schema, cache/revalidation failure behavior and risk taxonomy.
8. **Domain 08:** approval UX and state machine, canonical request identity, issuance/replay mechanism, broker job and dispatch architecture, retry/idempotency algorithm.
9. **Domain 09/10:** Vault auth and lease details; persistence schema, transactions, isolation, audit durability and retention.
10. **Domain 11:** Docker networking and host-Ollama connection implementation, firewall rules, port publishing and container security controls.
11. **Domain 12/13:** OTel pipeline, structured audit record schema, alert/dashboard designs, test fixtures, exact metrics and acceptance thresholds.

## Traceability quick reference

| Product use case | Principal-sensitive requirements | Main functional requirements | Core security requirements | Example validation |
|---|---|---|---|---|
| UC-01 Discovery | Client/agent/context | FR-01–FR-03 | SEC-02, 04, 05, 12 | V-01.03-01, 11 |
| UC-02 Authorized execution | Requester/agent/client/broker | FR-04, 07–09 | SEC-02, 03, 07, 09 | V-01.03-04, 06 |
| UC-03 Denied execution | User/resource/client | FR-04–05 | SEC-01, 03–05 | V-01.03-02, 03 |
| UC-04 Approval | Requester/eligible reviewer | FR-05–07 | SEC-02, 06, 07 | V-01.03-04 |
| UC-05 Invalid approval/replay | Reviewer/request/dispatch identity | FR-06–07, 10 | SEC-06, 07, 10 | V-01.03-05, 06 |
| UC-06 Dependency/partial failure | Broker/target | FR-10–11 | SEC-04, 10, 11 | V-01.03-08, 09 |
| UC-07 Bypass resistance | Agent/broker/target | FR-08–09, 15 | SEC-07–09, 13–14 | V-01.03-07, 12 |
| UC-08 Investigation | All validated actors | FR-12, 14 | SEC-11, 13 | V-01.03-10, 13 |

## Change control and completion criteria

- **Decision status:** ADR-01.01, ADR-01.02 and ADR-01.03 are accepted by explicit project-owner confirmation dated 2026-11-22; this does not imply tests have been executed or later implementation choices accepted.
- **Revision discipline:** material changes in scope, actors or required security behavior should be recorded as an explicit ADR revision/superseding decision, not silently edited into downstream implementation records.
- **Review inputs:** use the accepted decisions, ADR-000 v2, requirement IDs and validation obligations when evaluating follow-on slices.
- **Completion evidence:** this batch defines required acceptance tests; actual implementation and evidence sign-off occur in subsequent ADR and engineering/test work.
- **Recommended next decision:** ADR-01.04 (Operational Model, Deployment Environments, Lifecycle & Administrative Workflows), followed by ADR-01.05 (Quality Attributes, SLOs, Reliability Targets & Acceptance Criteria), while keeping the ADR-000 cross-domain dependency sequence intact.

