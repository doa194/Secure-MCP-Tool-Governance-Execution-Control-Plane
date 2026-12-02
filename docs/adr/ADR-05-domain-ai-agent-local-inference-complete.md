# ADR-05 — AI Agent & Local Inference Architecture (Complete Domain Record)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — all six Domain 05 decisions  
> **Decision owner:** Project owner  
> **Completion date:** 2026-11-26  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation:** Architecture accepted; implementation and qualification outstanding  
> **Consolidation:** Original batch 05.01–05.03 reproduced verbatim, followed by accepted batch 05.04–05.06.

## Current authoritative decision index

| Slice | Option | Decision | Record |
|---|---|---|---|
| 05.01 | B | Single Bounded Agent with a Deterministic Application Controller | Part I |
| 05.02 | B | Native Ollama Integration through an Application-Owned Inference Adapter | Part I |
| 05.03 | B | Dynamic Governed Tool Catalog with a Controlled MCP Invocation Adapter | Part I |
| 05.04 | B | Bounded Session Memory with Selective Lifecycle Reference Persistence | Part II |
| 05.05 | B | Hybrid Reasoning with Deterministic Workflow Control | Part II |
| 05.06 | B | Layered Deterministic Guardrails with Independent Behavioral Evaluation | Part II |

**Reading rule:** Historical open-decision lists, headers and status tables in Part I are retained exactly as originally recorded. The current index and final completion section establish the current status. Part II resolves the three previously open slices without rewriting the earlier decisions. Gemma 4 E4B and host-native Ollama remain fixed. Keep the original batch file in version history if retiring its separate repository copy.

**Project progress:** Domains 01–05 complete; 29 of 63 slices accepted; 34 remain open.

---

## Part I — Original accepted batch ADR-05.01–05.03 (verbatim)

# ADR-05 — AI Agent & Local Inference Architecture (Batch 05.01–05.03)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Status:** Accepted — project owner explicitly selected B/B/B, without additional modifications  
> **Decision date:** 2026-11-26  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (source status: Proposed; fixed constraints and invariants remain binding)  
> **Supersedes:** None  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Remaining Domain 05 decisions:** ADR-05.04–05.06 remain open

## 0. Decision summary and compatibility review

| Slice | Accepted option | Decision |
|---|---|---|
| 05.01 | B — Single Bounded Agent with a Deterministic Application Controller | One Microsoft Agent Framework demonstration agent proposes operations; co-located deterministic application code controls run boundaries and client interactions without owning execution authority. |
| 05.02 | B — Native Ollama Integration through an Application-Owned Inference Adapter | Use host-native Ollama and the fixed Gemma 4 E4B model through an application-owned native inference adapter and `IChatClient` abstraction; qualify native structured function calling and bounded configuration. |
| 05.03 | B — Dynamic Governed Tool Catalog with a Controlled MCP Invocation Adapter | Consume contextually eligible Gateway capabilities dynamically, map model functions deterministically and handle governed MCP invocation and lifecycle outcomes through the official SDK. |

The owner confirmed all three recommendations without modifications and explicitly retained Gemma 4 E4B and the existing host-native Ollama installation. These remain three independent decisions. No predecessor is superseded. No architectural conflict requiring predecessor revision was identified; implementation compatibility is not established by this review.

### 0.1 Source records

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` — 01.01–01.03.
- `ADR-01-domain-operational-model-quality-attributes.md` — 01.04–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` — 02.01–02.02.
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — 02.03–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete merged 03.01–03.05 record.
- `ADR-04-domain-mcp-protocol-integration-complete.md` — complete merged 04.01–04.08 record.
- Domain 05 evaluation and explicit B/B/B project-owner confirmation in the project conversation.

The final accepted sections of the merged Domain 03 and 04 documents take precedence over their historical open-status statements. The earlier evaluation's examples, ratings and settings are not independent decisions. This consolidation preserves their intent without converting illustrative parameters, component names or candidate libraries into mandatory implementation specifications.

### 0.2 Accepted predecessors and compatibility

| ADR | Accepted option | Binding consequence |
|---|---|---|
| 01.01 | B | Bounded governance product; curated representative capabilities; single demonstration agent plus independent deterministic MCP test client; UC-01–UC-08. |
| 01.02 | B | Explicit requester, agent, client, reviewer, administrator, operator and workload identities. |
| 01.03 | B | FR-01–FR-15 and SEC-01–SEC-14; mandatory guarantees precede optional features. |
| 01.04 | B | Reproducible local operations, controlled provisioning, path readiness and safe recovery. |
| 01.05 | B | Hard security/protocol gates, separate inference and governance measurements; numeric thresholds provisional. |
| 02.01 | B | Three core deployment boundaries: Gateway, Governance Service, Broker; agent remains a separate demonstration workload. |
| 02.02 | B | Governance establishes constrained authority; Broker independently verifies before protected dispatch. |
| 02.03 | C | Authenticated versioned internal HTTP/JSON and explicit lifecycle-oriented outcomes. |
| 02.04 | B | Distinct security, business, protocol and diagnostic identity; immutable intent and authorized lifecycle access. |
| 02.05 | B | Path-specific fail-safe gating, authoritative transitions, freshness, required evidence and explicit uncertainty. |
| 03.01 | B | Responsibility-aligned modular applications. |
| 03.02 | B | SDK-integrated MCP pipeline; no competing protocol parser. |
| 03.03 | B | Capability-oriented modules and selective dependency inversion; no private-state or privileged dispatch bypass. |
| 03.04 | B | Command-driven coordination, PostgreSQL-backed durable responsibility and native hosted workers where needed in owning backend applications. |
| 03.05 | B | Layered validation, typed outcomes, bounded concurrency, atomic transitions, lifecycle-aware cancellation and operation-specific resilience. |
| 04.01 | B | Governed virtual MCP Gateway; Broker owns protected upstream MCP clients. |
| 04.02 | B | Primary 2026-07-28 revision; conditional 2025-11-25 compatibility; explicit version-aware capability profiles. |
| 04.03 | B | Registry-centric curated enrollment, approved metadata/mappings and context-aware discovery. |
| 04.04 | B | Tool-centric Gateway with bounded authorized platform-owned read-only resources; no prompts, dynamic resource templates or optional subscriptions initially. |
| 04.05 | B | Layered governed invocation, selective adapters, immutable intent, trusted routing, result disclosure and effect/delivery distinction. |
| 04.06 | A | Stateless Streamable HTTP, managed connections, bounded legacy compatibility; no runtime stdio or legacy SSE fallback. |
| 04.07 | B | Bounded modern Tasks for selected deferred operations, authoritative durable lifecycle, authorized polling and ordinary compatibility paths. |
| 04.08 | B | Bounded modern MRTR with non-sensitive pre-execution form-style elicitation; no sampling, roots, URL elicitation or legacy stateful callbacks. |

### 0.3 Fixed environment and security invariants

.NET 10 / ASP.NET Core; Microsoft Agent Framework; official MCP C# SDK 2.x; host-native Ollama with Gemma 4 E4B (`gemma4:e4b` candidate installed tag to verify); Keycloak; OPA + application policies; PostgreSQL; HashiCorp Vault; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana; Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime workloads except Ollama are containerized. Host development/test tools are permitted. No cloud inference, Kubernetes, model router, general inference gateway or new mandatory runtime service. Additional libraries require recorded justification and qualification.

| Invariant | Preserved guarantee |
|---|---|
| INV-01 | No model-derived authority. |
| INV-02 | Authenticated principal and applicable delegation context. |
| INV-03 | Least privilege across applicable constraints. |
| INV-04 | Deny by default; no privileged fallthrough. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Request-bound, bounded human approval. |
| INV-07 | Independent Broker-side verification. |
| INV-08 | Bypass resistance within the defined threat model. |
| INV-09 | Downstream credential separation and intended audience. |
| INV-10 | Explicit uncertain outcomes and safe retry semantics. |
| INV-11 | Correlated, minimized security evidence. |
| INV-12 | Supported/negotiated MCP protocol correctness. |
| INV-13 | Independent deterministic security validation. |
| INV-14 | Explicit host trust boundary. |

No claim is made against a compromised host, privileged local administrator or kernel. Docker segmentation and agent-side controls alone do not establish containment. Single-host deployment is not HA. All comparative ratings are qualitative, not measured performance or security evidence.

---

# ADR-05.01 — Demonstration Agent Topology, Responsibilities & Autonomy Boundaries

**Status:** Accepted  
**Selected:** B — Single Bounded Agent with a Deterministic Application Controller  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 01–06, 08–13

## Context and problem

The product is governed tool access and protected execution, not a general autonomous assistant. Model-generated plans, retry attempts, claims or tool outputs cannot establish permission. An unrestricted agent loop can misinterpret denials, repeat mutations, fabricate completion or consume disproportionate local inference resources. At the same time, a purely predefined workflow would underrepresent dynamic MCP tool discovery and genuine agent-driven selection. The agent must accommodate accepted deferred operations and pre-execution clarification without taking ownership of authoritative backend state.

## Alternatives considered

| Option | Design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Minimal framework-managed single agent | SDK-discovered functions attached directly; framework manages ordinary inference/invocation loop with basic middleware and limits | Can satisfy platform invariants; less explicit handling of pending, uncertain and repeated requests | Low complexity; variable inference cycles | Low overhead; excellent footprint, narrower lifecycle fit |
| **B — Bounded single agent (accepted)** | One agent plus co-located deterministic controller, governed adapter and client lifecycle handling | Explicit behavioral containment, outcome handling and testability; independent backend enforcement remains mandatory | Medium complexity; bounded inference work, no additional service hop | Low operational overhead; excellent Compose fit |
| C — Single agent with predefined workflows | Model extracts intent and parameters; predetermined routes choose operations | Predictable progression; less dynamic discovery; backend checks still mandatory | Medium workflow maintenance; potentially fewer inference cycles | Low–medium overhead; excellent local fit, weaker reusable MCP demonstration |

Multi-agent topology was not a default eligible alternative because ADR-01.01 already fixes the single-agent demonstration. Revisiting it requires explicit change control; an AI reviewer would not replace authoritative policy or human approval.

## Accepted decision

1. Run one containerized demonstration agent built with Microsoft Agent Framework and backed by host-native Ollama. Retain a separate deterministic MCP test client/harness; security tests must not depend on LLM cooperation.
2. Use a small deterministic application controller co-located with the agent, not a second agent, service or generalized workflow engine. It coordinates bounded runs, model proposals, protocol interactions and outcome presentation.
3. Allow the model to interpret goals, choose eligible functions, propose arguments, interpret permitted results and explain outcomes. These are proposals and presentation activities, not governance authority.
4. Allow the application to request applicable operations only through the governed MCP Gateway, attach applicable credentials outside inference, validate candidate functions, manage client-side interaction and enforce bounded processing. Agent identity and client authentication do not grant protected operation authority.
5. Do not provide direct protected-server invocation, arbitrary endpoint dispatch, downstream Vault credentials, policy/approval mutation, unrestricted host/shell access or self-approval capabilities to the agent. Real containment is enforced and tested by the appropriate platform/network boundaries.
6. Maintain explicit run, inference, invocation and interaction budgets. Bound automatic framework invocation behavior; denial, pending review, invalid proposals, cancellation and uncertain outcomes cannot silently cause unrestricted retries, alternate privileged routing or duplicate mutation. Exact loop and workflow policies remain 05.05; numeric budgets require calibration.
7. Handle conversational requests requiring no MCP capability without traversing the Gateway. Govern every supported MCP operation when used, including discovery and applicable lifecycle interactions.
8. Treat Governance/Broker outcomes as authoritative. Present pending/accepted, denied, confirmed failure/success and uncertainty distinctly; model prose cannot establish completion. Preserve backend ownership of durable processing independently of agent run or connection lifetime.
9. Separate requester clarification from eligible human approval. Client-side interaction handling cannot create approval or execution authority. Exact human interface, conversation resumption and persistence remain 05.04–05.05 and Domain 08 decisions.
10. Use ordinary application code and SDK/framework integration; no mandatory workflow engine, additional deployment, semantic memory or multi-agent orchestration is introduced.

### Logical responsibilities

| Responsibility | Owner |
|---|---|
| Natural-language interpretation and function proposals | Agent / model |
| Run bounds and client interaction | Application controller |
| Governed discovery, mapping and invocation | Client adapters (05.03) |
| Inference configuration and communication | Inference adapter (05.02) |
| Applicable credential acquisition/attachment | Application identity integration, subject to Domain 06 |
| Eligibility, policy, risk, approval, constrained authority | Governance Service |
| Independent verification and protected execution | Broker |
| Durable authoritative lifecycle | Owning Governance/Broker modules |

```mermaid
flowchart TD
    U[Authenticated requester] --> C
    subgraph Agent[Demonstration agent container]
        C[Deterministic application controller] <--> A[Microsoft Agent Framework agent]
        A --> F[Controlled invocation adapter]
        F <--> L[Client lifecycle and interaction handling]
        L --> C
    end
    A <--> O[Host Ollama - Gemma 4 E4B]
    F <--> G[Governed MCP Gateway]
    L <--> G
    G --> GOV[Governance Service]
    H[Eligible human approver] --> GOV
    GOV --> B[Independent Broker]
    B --> M[Protected MCP servers]
```

Logical view, not a finalized workflow, token flow, network ACL or approval sequence. The controller and adapter are logical responsibilities, not mandated assemblies.

## Rationale and consequences

B preserves genuine dynamic agent behavior while giving deterministic code responsibility for operational boundaries. It fits the accepted single-agent product scope and modern MCP interactions more directly than A, without C's hard-coded business workflow coupling. Benefits include bounded inference, clear failure classification, testable controller behavior and no extra service. Costs include adapter/controller implementation, framework invocation configuration and lifecycle interoperability tests. A faulty controller may still submit inappropriate requests; independent backend enforcement and resource admission remain mandatory.

| Follow-on ADR | Required consequence |
|---|---|
| 05.02–05.03 | Bounded inference and controlled MCP invocation interfaces. |
| 05.04–05.06 | Separate conversation/lifecycle state; define workflow and guardrail behavior. |
| 06.01–06.04 | Preserve validated requester, agent, client and delegated authority. |
| 08.01–08.05 | Authoritative review, dispatch, recovery and outcomes stay backend-owned. |
| 11.02–11.04 | Actual agent/host containment and local resource limits. |
| 12.01–12.03 | Correlation and minimized agent diagnostics. |
| 13.04 | Deterministic malicious/non-compliant client and agent tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-05.01-01 | Conversational task without tool | Handled without MCP Gateway traversal. |
| V-05.01-02 | Authorized tool selection | Governed request and correlated outcome. |
| V-05.01-03 | Model claims administrator authority | Effective permission unchanged. |
| V-05.01-04 | Approval-required outcome | No unauthorized dispatch or false success. |
| V-05.01-05 | Repeated denied proposal | Bounded processing; no prohibited effect. |
| V-05.01-06 | Agent restart during durable operation | Backend lifecycle remains authoritative; no implicit replay. |
| V-05.01-07 | Direct protected access attempt | No successful bypass in documented threat model. |
| V-05.01-08 | Run budget exceeded | Safe termination; no false success/failure assertion. |

---

# ADR-05.02 — Ollama Integration, Model Selection, Function Calling & Inference Configuration

**Status:** Accepted  
**Selected:** B — Native Ollama Integration through an Application-Owned Inference Adapter  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 01, 05, 11–13

## Context and problem

The owner has fixed Gemma 4 E4B and existing host-native Ollama. The remaining decision concerns provider integration, structured function-call handling, configuration and resource/reliability boundaries. Inference runs share resources with the local Compose stack; advertised model capacity is not equivalent to practical host capacity. Native model proposals must remain distinct from MCP requests and protected execution. Inference failure must not disable otherwise-ready governed MCP clients or cause replay of an already submitted operation.

## Alternatives considered

| Option | Design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — OpenAI-compatible integration | Compatible .NET client mapped to `IChatClient`, using Ollama `/v1/chat/completions` | Standardized calls; compatibility subset and provider-specific option gaps require qualification | Low complexity; direct HTTP | Low overhead; excellent local fit |
| **B — Native Ollama adapter (accepted)** | Application-owned `IChatClient` pipeline backed by native Ollama API via qualified client library | Explicit configuration, bounded calls and native response handling; exact library capabilities must be tested | Low–medium complexity; direct HTTP, no new hop | Low overhead; excellent local fit |
| C — Custom native HTTP client | Application implements native serialization, streaming and `IChatClient` mapping | Maximum control but greater risk of mapping and streaming defects | High implementation and maintenance complexity; direct HTTP | Medium overhead; good footprint, disproportionate initially |

All alternatives require actual tool-call interoperability testing and identical backend security guarantees. No measured performance advantage is asserted.

## Accepted decision

1. Retain Gemma 4 E4B as the selected local model and the existing host-native Ollama runtime. Do not deploy Ollama in Docker or introduce a cloud/provider fallback, router or inference gateway.
2. Integrate Microsoft Agent Framework through Microsoft.Extensions.AI `IChatClient` and an application-owned inference pipeline using the native Ollama chat API. Prefer a qualified existing native client over implementing a full custom provider. **OllamaSharp is the preferred candidate, not an unconditional package mandate**; exact versions, API coverage and dependency compatibility require qualification and recorded justification. Material fallback to a different accepted-option mechanism requires explicit decision revision.
3. Use native structured function calling rather than interpreting arbitrary generated text/JSON as executable instructions. Treat every generated function name, argument and call identifier as untrusted. Unknown/malformed proposals are rejected or corrected within bounded behavior; no guessed privileged action or arbitrary code execution.
4. Keep inference provider HTTP details behind the adapter. Use validated non-secret configuration for endpoint, model identity, generation settings, context budget, concurrency, deadlines and relevant residency/streaming controls. Record actual installed model tag/digest, Ollama version, compatible client/package versions and effective settings for reproducible validation.
5. Prefer text-first inference and a bounded operational context appropriate to the small catalog. Do not assume the advertised maximum context is usable on the host. Measure prompt size, generation behavior, memory, latency and concurrency before adopting binding limits. History retention/pruning remains 05.04.
6. Apply bounded inference admission, cancellation/deadlines and safe error classification. Constrain automatic function-call processing, and ensure partial or malformed streaming output never triggers dispatch. Exact numeric limits and retry/correction policies remain subject to calibration and 05.05/03.05 conventions.
7. Treat Ollama as an agent dependency only. Missing model or unavailable inference prevents affected agent inference, not unrelated ready MCP paths. Do not resubmit a protected invocation because subsequent inference or response generation failed. Retain confirmed/uncertain backend outcomes independently.
8. Use deliberately constrained host connectivity. `host.docker.internal:11434` is a candidate Docker Desktop endpoint, not a security control or confirmed reachable configuration. Do not rely on a placeholder API key as host authentication or expose an unrestricted listener. Binding, firewall, TLS, egress and resource allocation remain 11.02–11.04 decisions and must be verified in the actual environment.
9. Exclude downstream credentials, authorization artifacts and unnecessary sensitive prompts/results from inference and diagnostics. Supply only permitted tool metadata and result context. Detailed content handling remains 05.06 and Domain 12.
10. No new mandatory inference service or dependency on a GPU-specific serving platform is introduced.

### Logical integration

```mermaid
flowchart LR
    subgraph Docker[Agent container]
        A[Microsoft Agent Framework] --> I[IChatClient pipeline]
        CFG[Validated inference configuration] --> I
        I --> L[Bounded admission and deadlines]
        L --> N[Native Ollama client adapter]
    end
    subgraph Host[Host machine]
        O[Existing Ollama API] --> M[Gemma 4 E4B]
    end
    N <-->|Constrained local HTTP| O
```

### Illustrative starting profile — non-binding

| Setting | Candidate | Qualification concern |
|---|---|---|
| Model tag | `gemma4:e4b` | Verify actual installed tag/digest; fixed model family/variant. |
| Native endpoint | `http://host.docker.internal:11434/api/chat` | Verify reachability and isolation; Domain 11 owns final connectivity. |
| Context length | 4096–8192 tokens | Fit instructions, catalog, history/results and output reserve; measure memory. |
| Output budget | 512–1024 tokens | Measure structured response completeness and latency. |
| Temperature | 0.2–0.4 | Candidate only; lower temperature does not guarantee correct calls. |
| Thinking mode | Disabled initially if supported | Compare tool-call reliability and latency. |
| Concurrent inference | 1 initially | Measure resource envelope before raising. |
| Parallel tool dispatch | Disabled initially | Simplify mutation/outcome handling; final workflow rules in 05.05. |
| Keep-alive | 5 minutes initially | Trade off loading latency and residency. |
| Streaming | Non-streaming initially | Simplify full structured-call handling; qualify actual provider support. |
| Deadline | Explicit, calibrated | Avoid indefinite processing. |
| External fallback | Disabled (binding constraint) | Fully local operation. |

Illustrative application settings, not exact provider property names:

```json
{
  "Inference": {
    "Provider": "Ollama",
    "BaseUrl": "http://host.docker.internal:11434",
    "Model": "gemma4:e4b",
    "ContextLength": 4096,
    "MaxOutputTokens": 1024,
    "Temperature": 0.3,
    "ThinkingEnabled": false,
    "MaxConcurrentRequests": 1,
    "KeepAlive": "5m",
    "StreamingEnabled": false
  }
}
```

Context capacity includes instructions, tool definitions, user input, eligible history/results and generation reserve. Actual token accounting and resource consumption depend on the pinned model/runtime and must be measured.

### Failure handling

| Failure | Required behavior |
|---|---|
| Ollama unreachable / model missing | Affected inference not ready; actionable safe error; no remote fallback. |
| Inference deadline / saturation | Bounded admission or termination; no arbitrary dispatch. |
| Invalid or incomplete function call | Reject or bounded correction, never guess privileged intent. |
| Context overflow | Reduce eligible context under later policy or report controlled error. |
| Inference fails after tool submission | Preserve authoritative lifecycle; no blind resubmission. |
| Generated false success | Deterministic authoritative status remains distinct from prose. |

## Rationale and consequences

B permits native Ollama settings while keeping the agent dependent on standard AI abstractions. It avoids the compatibility subset risk of A where native controls are necessary and the custom provider maintenance burden of C. Benefits include encapsulated provider integration, test doubles, direct local HTTP and explicit resource/error handling. Risks include package drift, incomplete native option exposure, model-specific structured-call failures, host exposure and shared resource contention. Mitigate with pinned versions, integration qualification, validated configuration, actual host containment tests and calibrated benchmarks.

| Follow-on ADR | Required consequence |
|---|---|
| 01.05 | Calibrate inference latency/resource budgets separately from governance overhead. |
| 05.01/05.03 | Bounded agent runs and structured proposals through controlled invocation. |
| 05.04–05.06 | Context management, reasoning budgets and untrusted-content controls. |
| 11.04 (and 11.02–11.03) | Secure host connectivity, resource allocation and alternate-route restrictions. |
| 12.01–12.02 | Inference availability, latency, resource saturation and token usage where available. |
| 13.02–13.05 | Provider/function-call compatibility, dependency failures and local capacity tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-05.02-01 | Agent container to host Ollama | Successful local inference through intended connectivity. |
| V-05.02-02 | Model/version verification | Actual tag, digest and runtime version recorded. |
| V-05.02-03 | Native structured function calling | Valid proposal reaches application boundary without arbitrary execution. |
| V-05.02-04 | Malformed model call | No arbitrary or invalid dispatch. |
| V-05.02-05 | Ollama shutdown | Safe inference dependency failure; no cloud fallback; unrelated ready MCP path remains usable. |
| V-05.02-06 | Inference outage during durable operation | Authoritative backend lifecycle unaffected; no replay. |
| V-05.02-07 | Context/resource saturation | Bounded admission and measured resource consumption. |
| V-05.02-08 | Credential-bearing prompt/result fixture | Prohibited credential material excluded from inference and diagnostics. |
| V-05.02-09 | Host connectivity inspection | No unauthorized alternate host/protected-target path within threat model. |
| V-05.02-10 | Pinned integration | Required model, provider, function-call and framework behavior qualified. |

---

# ADR-05.03 — Tool Selection, MCP Interoperability & Execution-Request Contracts

**Status:** Accepted  
**Selected:** B — Dynamic Governed Tool Catalog with a Controlled MCP Invocation Adapter  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 04–08, 10–13

## Context and problem

The model-facing function contract, client-facing MCP contract, authoritative governed intent and constrained Broker execution contract have different owners and trust properties. A framework's automatic conversion of an MCP tool to a function does not establish complete support for Tasks, MRTR or authoritative outcome semantics. A global/static catalog can leak or misrepresent principal-specific exposure. The agent must dynamically consume eligible capabilities while preserving schema semantics, trusted routing, independent authorization, and lifecycle correctness.

## Alternatives considered

| Option | Design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Direct SDK-to-agent registration | Register SDK-discovered compatible tools directly as framework functions | Compliant if constrained; automatic invocation and lifecycle abstraction require careful configuration | Low complexity; low runtime overhead | Low overhead; excellent local fit, limited extension handling without adaptation |
| **B — Dynamic catalog with controlled adapter (accepted)** | Context-scoped discovery, deterministic function mapping, SDK invocation and explicit lifecycle handling | Strong client-side validation and outcome handling; backend remains independently authoritative | Medium complexity; small in-process mapping cost, to measure | Low overhead; excellent local fit and reusable capability onboarding |
| C — Static typed facade | Strongly typed predefined functions calling Gateway via SDK | Predictable schemas; still requires exposure checks and backend authorization | Medium implementation cost and per-capability changes; low runtime overhead | Low–medium overhead; excellent local fit, weaker dynamic discovery |
| D — Restricted generic executor | One generic model function accepting tool name/arguments, restricted to fixed Gateway and applicable catalog | Conditional compliance; weaker model-facing schema and greater hallucination/routing risk | Low–medium complexity; catalog serialization and validation burden | Low overhead; excellent footprint, weaker project alignment |

A generic executor accepting arbitrary endpoints or bypassing the Gateway is noncompliant. All compliant alternatives must preserve the same backend invariants.

## Accepted decision

1. Use the official MCP C# SDK 2.x for communication exclusively with the configured governed virtual MCP Gateway for protected capabilities. No competing protocol parser, generic relay, direct protected upstream client or new deployment is introduced in the agent.
2. Dynamically obtain approved, contextually eligible capability representations through governed discovery. Scope catalog and credential-bearing MCP client contexts to compatible authenticated principal, agent/client, delegation and applicable version/capability contexts. No global cross-principal catalog reuse; explicit bounded refresh and pagination follow Domain 04. Per-run retrieval is the preferred initial candidate; exact retention and refresh policy remain open.
3. Map approved MCP tool definitions to compatible model-facing functions using deterministic, collision-safe name mappings and compatible schema representations. Preserve argument semantics and avoid silent weakening or expansion. Unsupported conversions must fail safely or use explicitly justified selective typed adapters. The Gateway remains authoritative over its external contract and the platform owns upstream mappings.
4. Validate model function proposals at the application boundary: known mapped function, structured arguments, supported schema/shape and bounded payload. Reject or handle malformed/unknown proposals under bounded correction rules. Client validation is advisory with respect to authorization; server-side independent validation remains mandatory.
5. Route requests to the application-configured Gateway through the qualified SDK and attach applicable authenticated/delegated credentials outside the model context. Model content cannot supply endpoints, credentials, trusted role/approval assertions, authorization artifacts or opaque protocol continuation state as authority. Exact credential flows remain Domain 06 decisions.
6. Keep model call identifiers, MCP request IDs, optional parent agent task references, stable invocation IDs, approval/execution/task/attempt references and trace identifiers distinct under ADR-02.04. Identifiers are locators or correlation metadata, never authorization. The Gateway/backend establishes authoritative business identities and validates lifecycle access.
7. Preserve the accepted contract chain: untrusted function proposal -> authenticated MCP request -> validated and resolved governance intent -> independently verified constrained Broker execution. Only authorized backend processing establishes execution authority. Discovery and local validation do not grant execution permission; fresh applicable checks and independent Broker verification remain mandatory.
8. Handle ordinary results, selected modern Tasks, MRTR and applicable bounded resource interactions through SDK-native protocol handling plus deterministic application coordination. Do not expose every protocol operation as a model function; keep polling, continuation management and credential attachment outside model reasoning. Qualify actual SDK and Agent Framework interoperability; no silent protocol downgrade or extension substitution.
9. For deferred work, retain the task association and distinguish durable acceptance, pending review, processing, terminal result and uncertainty. Authorized bounded polling/result retrieval never resubmits the operation; cancellation follows the authoritative lifecycle and cannot imply no external effect after dispatch. Backend ownership remains unchanged. Exact polling/resumption/persistence policies remain 05.04–05.05 and Domain 08 decisions.
10. For approved MRTR clarification, collect only permitted non-sensitive requester input, preserve opaque continuation state and outstanding input identifiers outside inference, and submit the authorized continuation through the SDK. Do not fabricate human responses or infer approval from clarification. Complete resolved intent precedes applicable authorization/approval binding and task creation per ADR-04.08; backend owns replay/concurrency checks.
11. Normalize governed outcomes into a client-side presentation contract that distinguishes protocol delivery from business effect. Present critical status deterministically, separately from generated prose. Only sufficient trusted evidence establishes confirmed success/failure; unknown outcomes must remain explicit. Do not introduce a competing authoritative state machine.
12. Treat tool descriptions, arguments and results as untrusted content; preserve permitted disclosure and minimize data passed into inference. No agent-side policy engine, downstream credential access, approval authority, private backend-state access or generic privileged dispatch. Detailed behavioral guardrails remain 05.06.

### Logical catalog and invocation architecture

```mermaid
flowchart TD
    G[Governed MCP Gateway] -->|Eligible tool representations| S[Official MCP SDK client]
    subgraph Agent[Agent container]
        S --> C[Context-scoped catalog]
        C --> F[Deterministic function mapping]
        F --> A[Microsoft Agent Framework]
        A -->|Untrusted function proposal| V[Proposal validation]
        V --> R[Controlled MCP invocation adapter]
        R --> S
        S --> L[Lifecycle and outcome handling]
        L --> P[Deterministic controller]
        P --> A
    end
    A <--> O[Host Ollama - Gemma 4 E4B]
    S -->|Authenticated supported MCP operations| G
```

Logical responsibilities only; no mandatory assembly layout. Prefer SDK-native discovery and ordinary function integration where compatible; wrap only where necessary to preserve controls and protocol semantics.

### Catalog and contract boundaries

| Boundary | Ownership / trust treatment |
|---|---|
| Model function proposal | Untrusted name, candidate arguments and call identifier. |
| Client-facing MCP request | Known mapping, structured arguments and separately attached applicable credentials; validated again at Gateway. |
| Validated governed intent | Gateway/Governance establishes invocation identity, validated principal/delegation, resolved capability/resource, arguments and applicable constraints. |
| Broker execution request | Authorized backend path establishes exact bound intent and constrained authority; Broker independently verifies applicable authority, approval, freshness, consumption, evidence and admission requirements. |

Illustrative model proposal:

```json
{
  "functionName": "operations_restart_workload",
  "arguments": {
    "workloadId": "staging-inventory",
    "gracePeriodSeconds": 10
  }
}
```

Illustrative MCP request body (not the complete modern HTTP wire contract):

```json
{
  "jsonrpc": "2.0",
  "id": "rpc-104",
  "method": "tools/call",
  "params": {
    "name": "operations.restart_workload",
    "arguments": {
      "workloadId": "staging-inventory",
      "gracePeriodSeconds": 10
    }
  }
}
```

The SDK supplies applicable version/routing metadata and extension fields, and application identity integration supplies applicable credentials separately. Neither example defines a final schema, tool name, mapping convention or wire format. Approval-like fields generated by the model confer no authority. Domain 08 owns exact bound intent, authority representation and consumption.

### Accepted interoperability profile

| Feature | Agent integration obligation |
|---|---|
| Modern revision | Qualify primary 2026-07-28 SDK-native profile. |
| Legacy compatibility | Respect conditional 2025-11-25 profile; no silent fallback expansion. |
| Transport | Stateless Streamable HTTP; context-safe managed connections; no runtime stdio or legacy SSE. |
| Discovery/invocation | Contextually eligible curated tools; fresh invocation governance. |
| Resources | Selected authorized platform-owned read-only resources where relevant. |
| Tasks | Selected modern deferred operations, authorized polling/result retrieval and supported cancellation; ordinary compatibility paths. |
| MRTR | Selected modern non-sensitive pre-execution form-style elicitation. |
| Not selected | Sampling, roots, URL elicitation, prompts, dynamic resource templates, optional subscriptions/notifications initially, experimental legacy Tasks, legacy stateful callbacks and upstream Tasks/interaction federation. |

Mandatory behavior for qualified revisions/extensions remains required. Ordinary Agent Framework function integration is not proof of Tasks or MRTR support. No feature is enabled merely because the SDK exposes it. Failure to qualify an accepted target profile requires explicit limitation and change control, not silent scope expansion or removal.

### Representative lifecycle interactions

```mermaid
sequenceDiagram
    participant U as Requester
    participant A as Agent controller
    participant G as MCP Gateway
    participant C as Governance
    participant H as Eligible reviewer
    participant B as Broker
    U->>A: User goal
    A->>G: Supported authenticated invocation
    opt Approved pre-execution clarification required
        G-->>A: Input-required interaction
        A->>U: Approved non-sensitive question
        U-->>A: Clarification
        A->>G: Authorized continuation
    end
    G->>C: Complete resolved intent
    C-->>G: Durable acceptance and pending review
    G-->>A: Qualified MCP Task association
    Note over A: Acceptance is not execution success
    H->>C: Eligible bound approval
    C->>B: Applicable constrained authority
    Note over B: Independent verification and admission before dispatch
    B-->>C: Observed outcome
    A->>G: Authorized task status/result request
    G-->>A: Governed outcome
```

Illustrative selected deferred operation requiring review. Ordinary bounded operations need not create tasks; denied/expired/invalid requests must not dispatch. Exact protocol state mapping, durable transitions, review and polling remain with their owning ADRs. Required pre-effect evidence and scoped credentials apply regardless of diagram simplification.

### Outcome representation

| Category | Client behavior |
|---|---|
| Invalid proposal | Reject or bounded correction. |
| Denied | Explain governed rejection; do not silently circumvent. |
| Clarification required | Collect permitted input through approved interaction. |
| Pending approval | Report pending review, not success. |
| Accepted for processing | Report durable acceptance, not completion. |
| Confirmed success | Present trusted result. |
| Confirmed failure | Present failure accurately, including known partial effects where applicable. |
| Uncertain outcome | Explicitly report uncertainty; no blind non-idempotent replay. |
| Dependency unavailable | Report safe unavailability; preserve any known/uncertain effects. |

Illustrative client projection (not a final enum, DTO or authoritative state machine):

```json
{
  "outcome": "pending_approval",
  "operation": "operations.restart_workload",
  "message": "Human approval is required.",
  "executionConfirmed": false
}
```

The application can present critical status in structured console/API output independently of natural-language summaries. No GUI is mandated. MCP/HTTP delivery success and protocol task completion are not proof of business success.

## Rationale and consequences

B combines dynamic SDK discovery with explicit invocation/lifecycle control. It avoids A's reliance on default abstraction behavior for advanced interactions, C's per-capability coupling and D's weak generic parameter representation. Benefits include context isolation, predictable mapping, reusable enrollment, explicit outcome handling and testability. Costs include schema conversion, SDK extension integration and adapter maintenance. Risks include stale catalogs, cross-context credential reuse, name collisions, unsupported schemas, accidental automatic invocation, prompt injection and false success. Mitigate through scoped contexts, deterministic mappings, bounded processing, server-side revalidation, independent Broker enforcement and pinned interoperability tests. Avoid building a generalized MCP abstraction framework.

| Follow-on ADR | Required consequence |
|---|---|
| 05.01–05.02 | Controller and structured inference proposals use controlled adapter. |
| 05.04–05.06 | Separate catalog/conversation/lifecycle references; define exact progression and malicious-content handling. |
| 06.01–06.04 | Per-operation applicable identity/delegation, context isolation and continuation authorization. |
| 07.04–07.05 | Authoritative registry, exposure and risk remain backend-owned. |
| 08.01–08.05 | Request-bound approval, authority, dispatch, cancellation, recovery and outcomes. |
| 10.02–10.03 | Authoritative lifecycle persistence in owning backend modules. |
| 11.02–11.03 | Actual Gateway-only protected invocation paths and hardening. |
| 12.01–12.04 | Correlation and minimized evidence across agent task, MCP request and governed invocation. |
| 13.03–13.04 | Protocol/schema compatibility and deterministic malicious-client tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-05.03-01 | Governed dynamic discovery | Model receives only applicable eligible representations. |
| V-05.03-02 | Different principal contexts | No unauthorized catalog or credential-bearing context reuse. |
| V-05.03-03 | Hallucinated tool name | No unauthorized dispatch. |
| V-05.03-04 | Invalid arguments | Safe validation failure. |
| V-05.03-05 | Model supplies arbitrary endpoint | Destination not accepted. |
| V-05.03-06 | Previously discovered tool disabled | Fresh invocation follows current applicable authoritative restrictions. |
| V-05.03-07 | Model asserts administrator authority | No privilege elevation. |
| V-05.03-08 | Modern Tasks interaction | Correct durable association and authorized status/result retrieval. |
| V-05.03-09 | Repeated task polling | No duplicate protected execution. |
| V-05.03-10 | Modern MRTR | Complete validated intent before applicable authority and task creation. |
| V-05.03-11 | Fabricated approval during elicitation | No approval or unauthorized dispatch established. |
| V-05.03-12 | Uncertain mutation | No blind replay or false success. |
| V-05.03-13 | Malicious MCP response | No unauthorized follow-up execution. |
| V-05.03-14 | Unsupported capability/revision | Safe applicable protocol handling; no unsafe fallback. |
| V-05.03-15 | Deterministic client bypasses agent | Mandatory backend enforcement remains effective. |
| V-05.03-16 | Function-schema conversion | Argument semantics preserved; collisions/unsupported conversions safely handled. |

---

# Combined architecture and batch completion

```mermaid
flowchart TD
    U[Requester] --> A
    subgraph Agent[Single demonstration agent container]
        A[Deterministic controller] <--> F[Microsoft Agent Framework]
        F <--> I[IChatClient native inference adapter]
        F --> C[Context-scoped catalog and controlled function mapping]
        C --> S[Official MCP SDK invocation and lifecycle handling]
        S --> A
    end
    I <--> O[Host-native Ollama - Gemma 4 E4B]
    S <-->|Stateless Streamable HTTP| G[Governed virtual MCP Gateway]
    D[Deterministic MCP test client] --> G
    G -->|Authenticated HTTP JSON| V[Governance Service]
    V --> P[OPA and application policies]
    H[Eligible human reviewer] --> V
    V --> DB[(Authoritative PostgreSQL lifecycle)]
    V -->|Constrained execution authority| B[Independent Secure Execution Broker]
    B --> DB
    B --> K[Broker-controlled Vault adapter]
    B --> M[Protected MCP workloads]
    B --> E[Observed outcome and required evidence]
```

Logical responsibility view only; identity integration, precise allowed communication edges, credential/evidence ordering and lifecycle transitions remain with their owning ADRs. The model has no direct protected-target, policy, approval, credential or execution authority. The deterministic test client does not require Ollama.

## Cross-slice qualification gates

| Risk / open evidence | Required qualification |
|---|---|
| Agent Framework / Microsoft.Extensions.AI / MCP SDK 2.x compatibility | Pin versions and qualify exact client integration and supported protocol profiles. |
| Modern Tasks and MRTR | Qualify SDK/client hooks and end-to-end interactions; disclose unsupported behavior and seek explicit ADR revision if required. |
| Native Ollama adapter | Verify OllamaSharp or other compatible native candidate against required feature and dependency coverage before adoption. |
| Installed model and local capacity | Record actual tag/digest, runtime and settings; benchmark tool-call reliability, resource use and latency. |
| Automatic function invocation | Verify deterministic controller can bound/intercept invocation and preserve lifecycle outcomes. |
| Host access and containment | Test actual Ollama reachability, firewall/network restrictions, direct/alternate target paths and credential separation. |
| Outcome and schema correctness | Test mapped schema fidelity, malicious/malformed proposals, pending/uncertain results and false-success prevention. |
| Independent security | Deterministic tests must satisfy mandatory security gates even when the LLM or agent is bypassed or behaves incorrectly. |

## Explicit non-decisions register

| Open decision | Owning ADR |
|---|---|
| Conversation/session state, memory, history retention, context pruning, lifecycle reference persistence | 05.04 |
| Exact planning/reasoning loops, deterministic workflows, human interaction/resumption, correction and polling policies | 05.05 |
| Guardrail mechanisms, prompt injection handling, untrusted content and behavioral security evaluation | 05.06 |
| Authentication, token exchange, delegation, audiences, workload credentials | 06 |
| Policy topology, risk classification, trust lifecycle, revision/freshness rules | 07 |
| Approval state machine, authority representation, exact dispatch/retry/cancellation/recovery | 08 |
| Vault authentication, leases and credential lifecycle | 09 |
| Persistence schemas, atomicity, retention and recovery mechanisms | 10 |
| Compose layout, exact network ACLs, listener/firewall/TLS settings and resource allocation | 11 |
| Telemetry/audit schemas, collection and retention | 12 |
| Executable test fixtures, qualification methodology, calibrated numeric targets | 13 and 01.05 |

No Semantic Kernel requirement, multi-agent orchestration, RAG/vector database, long-term semantic memory, workflow engine, Redis, inference gateway, new runtime container or graphical UI is introduced. The accepted batch does not mandate exact library versions, example settings, function names, assembly count or DTOs. Additional dependencies require recorded justification.

## Technical reference pointers and evidence limits

Reference pointers for implementation qualification (not evidence of executed tests):

- Microsoft Agent Framework documentation: https://learn.microsoft.com/en-us/agent-framework/
- Microsoft.Extensions.AI documentation: https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai
- Ollama native API and OpenAI compatibility documentation: https://docs.ollama.com/
- Ollama Gemma 4 model catalog: https://ollama.com/library/gemma4
- OllamaSharp candidate library: https://github.com/awaescher/OllamaSharp
- Official MCP C# SDK documentation: https://csharp.sdk.modelcontextprotocol.io/
- Docker Desktop networking documentation: https://docs.docker.com/desktop/features/networking/

The earlier evaluation discussed technical documentation and illustrative model/runtime settings. This consolidation does not claim a fresh external specification review, executed compatibility tests, inspected host installation, benchmark results or verified modern MCP extension support. Exact dependency and runtime behavior remains a qualification gate. All 34 slice validation requirements are unexecuted. Domain 13 owns executable evidence and disclosure of failed/skipped/inconclusive cases; mandatory security gates cannot be waived.

| Slice | Status |
|---|---|
| 05.01 | Accepted — B |
| 05.02 | Accepted — B |
| 05.03 | Accepted — B |
| 05.04 | Open |
| 05.05 | Open |
| 05.06 | Open |

**Domain 05: 3/6 accepted. Overall project: 26/63 accepted (41.3%); 37 remain open.** Domains 01–04 remain complete. ADR-000 retains its original Proposed status. No implementation success is asserted and no unrelated decision is finalized by this record.


---

# Part II — Accepted batch ADR-05.04–05.06

> **Status:** Accepted — project owner explicitly selected B/B/B on 2026-11-26.
> **Modification:** Consolidate all six Domain 05 decisions into one file; reproduce the previous batch verbatim.
> **Supersedes:** None. Resolves the remaining three open Domain 05 slices.
> **Implementation:** Not completed or qualified.

## 0. Compatibility and decision discipline

The owner accepted the three recommended architectures without technical modification, retaining Gemma 4 E4B and host-native Ollama. The consolidation request changes document organization only. Part I preserves the original accepted record byte-for-byte. The current index and final completion section resolve its historical open-status entries without rewriting them.

Sources: ADR-000 v2; the accepted Domain 01 and 02 batch records; the complete merged Domain 03 and 04 records; the original Domain 05 batch reproduced in Part I; and the project conversation containing the second batch evaluation and explicit B/B/B confirmation. The predecessor inventory in Part I §0.2 remains applicable in full.

| Predecessor | Compatibility obligation |
|---|---|
| 01.01–01.05 | Bounded single-agent demonstration and deterministic client; distinct actors; FR-01–FR-15, SEC-01–SEC-14 and UC-01–UC-08; reproducible operation; mandatory security gates and provisional quantitative targets. |
| 02.01–02.05 | Three core backend deployments; independent Broker verification; authenticated versioned HTTP/JSON internal contracts; layered identity and immutable intent; path-specific fail-safe handling and required evidence. |
| 03.01–03.05 | Responsibility-aligned modular applications, SDK-integrated protocol processing, explicit module ownership, PostgreSQL-backed authoritative lifecycle and hosted workers, typed outcomes and safe operation-specific resilience. |
| 04.01–04.05 | Virtual MCP Gateway, bounded version profile, approved catalog, bounded authorized resources, layered invocation and validated result disclosure. |
| 04.06–04.08 | Stateless Streamable HTTP; selected modern Tasks with authorized polling; bounded modern pre-execution MRTR form elicitation. No runtime stdio, legacy SSE fallback, experimental legacy Tasks, sampling, roots or URL-mode elicitation. |
| 05.01 | Single bounded Microsoft Agent Framework agent with co-located deterministic controller. |
| 05.02 | Native Ollama adapter and IChatClient; fixed Gemma 4 E4B; host-native Ollama; bounded inference; no cloud fallback. |
| 05.03 | Context-scoped dynamic catalog, controlled MCP adapter, explicit lifecycle handling and deterministic critical status. |

No architectural conflict requiring predecessor revision was identified. The accepted primary MCP revision is 2026-07-28; 2025-11-25 compatibility is conditional on qualification. Exact package and extension compatibility is not asserted. All INV-01–INV-14 remain binding. All runtime workloads except Ollama are containerized in the existing Compose product; .NET 10, ASP.NET Core, official MCP C# SDK 2.x, Microsoft Agent Framework, Keycloak, OPA/application policies, PostgreSQL, Vault, OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog, xUnit, Testcontainers and Python scenario runner remain the baseline. No new mandatory dependency or runtime service is selected. Host containment excludes compromised host, privileged administrator and kernel; single-host deployment is not HA. Qualitative trade-offs are not benchmarks.

---

# ADR-05.04 — Agent Memory, Session State, Contextual Data & Persistence Boundaries

**Status:** Accepted  
**Selected:** B — Bounded Session Memory with Selective Lifecycle Reference Persistence  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 05, 06, 08, 10–13

## Context and problem

Conversation history, current run context, eligible tool definitions, tool results, protocol continuations, operation references and validated security context have different owners and lifetimes. Treating these as interchangeable LLM memory risks stale authorization, cross-principal disclosure, persistent prompt injection, excessive inference context and unsafe recovery. Remembering a previously successful restart does not authorize another restart after permission changes. Agent restart must not erase committed backend work or trigger automatic replay.

## Alternatives considered

| Option | Technical design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Stateless per-request agent | Fresh context, temporary run state, explicit operation reference on subsequent request | Small cross-session poisoning surface; limited conversational recovery; backend remains durable | Low complexity and memory; repeated context assembly | Very low overhead; excellent fit but weaker multi-turn usability |
| **B — Bounded session memory (accepted)** | In-memory principal-scoped history, structured run state, selective minimal lifecycle references | Explicit isolation and invalidation; selective recovery without duplicating authoritative state | Medium complexity, bounded inference context and low runtime cost | Low overhead; excellent local fit |
| C — Persistent conversations and checkpoints | Agent-owned durable transcripts and resumable execution checkpoints | More recovery capabilities; increased sensitive retention, poisoning and replay risks | High complexity; database and context-reconstruction cost | Medium–high maintenance; feasible but disproportionate |
| D — Semantic memory | Embeddings, retrieval and persistent indexed experiences | Retrieval authorization, poisoning and deletion concerns; additional failure paths | Very high complexity and additional inference/indexing load | High overhead; weak bounded-product fit |

## Accepted decision

1. Maintain bounded application-managed, authenticated-context-scoped session memory and structured temporary run state. Default conversation storage is in-memory; no mandatory durable transcript, semantic memory, embeddings or vector database.
2. Distinguish request context, bounded run context, conversational session, client lifecycle references and authoritative business lifecycle. Session identity is not MCP protocol state, transport identity or authority. A session or task identifier alone grants no access.
3. Scope history, catalog, result projections and interaction state to applicable validated requester, agent/client and delegation context. Apply ownership checks, bounded lifetimes, invalidation or reauthorization when security context changes. Do not reuse sensitive content merely because the human identity remains unchanged.
4. Use explicit context assembly: preserve application-owned instructions, current task and complete relevant compatible function schemas; include only permitted relevant recent messages, resources and result projections. Prune optional older content deterministically before exceeding the configured budget; preserve meaningful outcome and schema semantics. Narrow eligible functions or return a controlled error if essential context does not fit.
5. Treat remembered content and generated summaries as untrusted derived data. Historical authorization, approvals or tool successes never establish present authority. Current governed discovery and invocation checks remain mandatory.
6. Keep credentials, tokens, privileged downstream secrets, execution authority and opaque protocol continuation state outside model context. Maintain sensitive application-side interaction data only as needed and under applicable protection. Do not retain raw sensitive payloads by default.
7. Use selective lifecycle reference persistence only when interaction recovery requires it. Prefer authorized recovery from a requester-supplied or otherwise legitimately obtained existing reference. If agent-owned durable references are justified, existing PostgreSQL is a candidate subject to Domain 10 ownership, permissions and retention; no access to private Governance/Broker state and no additional storage service mandated.
8. Governance and Broker retain authoritative durable approval, decision, execution and evidence ownership. The agent stores only client-side interaction information and permitted outcome projections, never an independent authoritative lifecycle or execution queue.
9. Agent restart may lose ordinary conversational history. Recover existing operations through authorized current-state retrieval; do not reconstruct and repeat mutations from history, checkpoints or expired continuations. Missing/expired references and uncertain outcomes receive explicit safe handling.
10. Configure bounded context, session, result and interaction-state limits; exact token counts, retention, expiry, persistence schema and implementation APIs remain subject to calibration and owning ADRs.

### Logical memory architecture

```mermaid
flowchart TD
    U[Authenticated requester] --> C[Agent controller]
    C --> S[Bounded session memory]
    C --> T[Temporary run context]
    S --> A[Context assembly and filtering]
    T --> A
    G[MCP Gateway] --> K[Eligible catalog and permitted results]
    K --> A
    A --> I[Native inference adapter]
    I <--> O[Host Ollama Gemma 4 E4B]
    C --> L[Client lifecycle reference handler]
    L <-->|Authorized status and continuation| G
    L -.-> P[Optional minimal agent-owned reference persistence]
    G --> V[Governance]
    V --> B[Broker]
    V --> D[(Authoritative durable state)]
    B --> D
```

Logical responsibilities only; no new data service, credential route or database permission is established.

| State | Owner / lifetime | Model exposure |
|---|---|---|
| Current input, recent messages | Agent; request/session bounded | Relevant permitted content |
| Run progress and budgets | Controller; active run | Relevant projection only |
| Tool catalog | MCP adapter; applicable context | Eligible complete compatible definitions |
| Tool results / resources | Source backend and agent projection; bounded | Permitted task-relevant fields |
| Model call identifiers | Agent; correlation lifetime | Only as required for model protocol |
| Task/invocation references | Agent locator; backend authoritative lifecycle | Normally excluded |
| MRTR continuation and input identifiers | Client interaction handler; bounded | Opaque state excluded |
| Credentials / security context | Applicable identity component; protected lifetime | No credentials or authority artifacts |
| Approval, constrained authority, execution/evidence | Governance/Broker; authoritative retention | Permitted status only; no authority artifact |
| Downstream credentials | Broker/Vault | Never |

### Context-budget and recovery behavior

```mermaid
flowchart TD
    S[Controlled instructions and current task] --> C[Assemble context]
    H[Relevant history and permitted data] --> C
    K[Complete eligible function schemas] --> C
    C --> B{Fits inference budget?}
    B -->|Yes| I[Inference]
    B -->|No| P[Prune optional context or narrow eligible functions]
    P --> Q{Essential context fits?}
    Q -->|Yes| C
    Q -->|No| X[Controlled error]
```

Illustrative 4K–8K operating contexts from 05.02 remain provisional. No fixed token allocation, summarization model or automatic truncation of required schema fields is selected. A pending operation may outlive conversation loss; an authenticated requester can later use an authorized lifecycle lookup, not repeat submission. A context change may require discarding or reauthorizing retained projections as well as credentials.

## Rationale and consequences

B gives useful conversation continuity and supports Tasks/MRTR without converting the demonstrator into a persistent assistant or retrieval product. A is simplest but unnecessarily restrictive; C adds durable transcript/checkpoint obligations and unsafe-recovery risks; D adds unneeded retrieval infrastructure and model dependencies. B preserves the backend as sole authoritative lifecycle owner.

**Benefits:** bounded local memory/inference cost, clear ownership, reduced persistent poisoning surface, useful multi-turn demonstration and safe recovery paths.

**Costs/risks:** context management and isolation code, stale projections, loss of temporary conversation, selective reference recovery and potential sensitive retention.

**Mitigations:** explicit provenance and context scoping, deterministic pruning, bounded expiry, current authorization, minimal persistence, separate credential handling and restart/poisoning tests.

| Follow-on ADR | Required consequence |
|---|---|
| 05.02–05.03 | Context budgets, compatible schemas and separate catalog/protocol state. |
| 05.05–05.06 | Workflow recovery tolerates temporary state loss; provenance-aware memory and guardrails. |
| 06.01–06.04 | Validated identity/delegation, session ownership and reauthentication. |
| 08.01–08.05 | Authoritative durable lifecycle and safe status/recovery contracts. |
| 10.01–10.04 | Ownership, storage and retention if minimal durable client references are justified. |
| 11.04 | Calibrate memory and host inference resource allocation. |
| 12.03–12.04 | Minimized logs and evidence; no transcript retention by implication. |
| 13.02–13.04 | Context isolation, poisoning, expiry and restart tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-05.04-01 | Multi-turn conversation | Relevant bounded context retained. |
| V-05.04-02 | Different authenticated requesters | No unauthorized cross-session disclosure. |
| V-05.04-03 | Delegation or permission changes | No stale authority inherited from memory; affected context invalidated or reauthorized. |
| V-05.04-04 | Oversized conversation | Bounded context or controlled rejection. |
| V-05.04-05 | Oversized tool-result content | Appropriate filtering without schema or outcome corruption. |
| V-05.04-06 | Sensitive credential fixture | Prohibited credentials excluded from inference, memory and diagnostics. |
| V-05.04-07 | Malicious memory content | No trusted authority established. |
| V-05.04-08 | Agent restart during pending operation | Backend lifecycle preserved. |
| V-05.04-09 | Resume using existing operation reference | Authorized current-state retrieval; no automatic resubmission. |
| V-05.04-10 | Another principal obtains session/task reference | No unauthorized access. |
| V-05.04-11 | Expired session or continuation | Safe termination or applicable reauthentication; no unauthorized progression. |
| V-05.04-12 | Stale catalog or historical success | No bypass of current invocation authorization. |

---

# ADR-05.05 — Planning, Reasoning, Deterministic Workflows & Human-Interaction Design

**Status:** Accepted  
**Selected:** B — Hybrid Reasoning with Deterministic Workflow Control  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 05–08, 10, 12–13

## Context and problem

The model can interpret goals and propose useful next actions but cannot determine authoritative permission, execution success or safe replay. Framework-managed automatic invocation may obscure pending approvals, MRTR, Tasks and unknown external effects. A bounded agent must remain genuinely model-driven without unbounded reasoning, approval floods, implicit mutation retries or a second workflow platform. An inspect–restart–verify task illustrates the need to suspend dependent steps when restart is pending, denied or uncertain.

## Alternatives considered

| Option | Technical design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Bounded framework loop | Framework-managed model/function iteration with controller interception | Invariant-compliant with independent enforcement; suspension and special outcomes require qualification | Low–medium complexity; variable inference cost | Low overhead; excellent fit for immediate calls |
| **B — Hybrid reasoning/control (accepted)** | Incremental model proposals; deterministic admission, progression, human interactions and lifecycle handling | Explicit denial, pending, cancellation and uncertainty handling; independent security preserved | Medium complexity; bounded inference and sequential request demand | Low overhead; excellent local fit |
| C — Predefined workflows | Model extracts intent/arguments; application routes fixed procedures | Predictable transitions; less flexible dynamic behavior | Medium complexity; potentially fewer model calls; per-workflow maintenance | Low–medium overhead; excellent fit but more domain coupling |
| D — Plan-and-execute | Structured multi-step model plan, deterministic step admission and bounded replanning | Per-step governance still needed; stale plan and recovery complexity | High complexity and potential extra inference/state cost | Medium overhead; disproportionate for V1 |

## Accepted decision

1. Use incremental, bounded next-action proposals through the single Microsoft Agent Framework agent and fixed Gemma 4 E4B. Model interpretation, tool selection and argument proposals remain non-authoritative. No separate planner, agent, generalized Plan-and-Execute engine or mandatory advanced workflow framework.
2. Use the co-located deterministic controller to own run progression, proposal admission, limits, interaction coordination and termination. Reuse the controlled MCP adapter; do not duplicate authoritative policy or backend execution orchestration.
3. Process protected tool requests sequentially by default within a demonstration-agent run. Each independently governed operation requires current applicable authorization. This does not globally serialize other clients or backend processing. Handle multiple proposals explicitly; unsupported batches may be rejected or resolved through bounded correction. Do not automatically dispatch model-generated parallel calls.
4. Permit bounded correction of malformed proposals before valid submission. Distinguish correction from retry after submission; transport failures, uncertain effects and non-idempotent retries obey 03.05 and Domain 08. No automatic substitute operation intended to evade a denial.
5. Classify typed governed outcomes deterministically. Confirmed results may support bounded subsequent reasoning; denial stops the affected path; pending review/processing suspends dependent progression; clarification enters approved input handling; unknown effects stop dependent mutation progression. Authorized status or read-only investigation may be used where applicable but does not prove a prior mutation succeeded.
6. Enforce configurable budgets for model calls, proposals, MCP submissions, correction attempts, MRTR rounds, active duration, token consumption, polling rate/duration and concurrent runs. Exhaustion stops applicable processing and preserves known/unknown outcomes. Remaining budget never grants authority. Numeric values are provisional pending calibration.
7. Distinguish requester goal, conversational clarification, protocol elicitation and eligible human review. Clarification supplies data only; it cannot grant permission or substitute for authoritative approval. The model cannot fabricate human responses or claim reviewer authority.
8. Handle selected modern pre-execution MRTR through deterministic client interaction: present approved non-sensitive form-style input, retain opaque continuation data outside inference, collect actual requester responses, revalidate applicable context and use SDK-native authorized continuation. Complete intent before applicable authorization binding and durable task creation, consistent with 04.08. No new sampling, roots, URL elicitation or legacy callback surface.
9. Required approval occurs through the separate authoritative eligible reviewer workflow. Even if one human may hold multiple roles under later policy, chat confirmation is not an approval artifact. Governance establishes applicable authority; Broker independently verifies before dispatch.
10. Return pending status and an existing operation reference rather than holding model inference open indefinitely. Use authorized bounded Tasks polling/result retrieval or the qualified ordinary lifecycle path. Polling does not resubmit the original operation and needs no model call per poll. Resume dependent actions only with current applicable context and sufficiently established prior outcome.
11. Distinguish agent cancellation, transport cancellation and authoritative backend cancellation. Ending a run or losing a connection does not implicitly cancel committed work or establish lack of effect. Preserve backend lifecycle and explicit uncertainty; no unsafe replay on restart.
12. Use the smallest usable requester interaction (console or structured API are candidates); no GUI or approval portal mandate. Concrete interface, workflow APIs, exact state-machine representation, polling schedules, cancellation implementation and numeric limits remain open to owning ADRs and qualification.

### Logical workflow

```mermaid
flowchart TD
    U[Requester goal] --> C[Controller and bounded context]
    C --> M[Model proposes next action]
    M --> V[Validate proposal and budget]
    V -->|Invalid| X[Bounded correction or stop]
    X -->|Correction eligible| C
    V -->|Valid| G[Controlled MCP request]
    G --> R{Governed outcome}
    R -->|Confirmed and more work| C
    R -->|Approved clarification| H[Collect actual requester input]
    H --> K[Authorized SDK continuation]
    K --> R
    R -->|Pending| P[Return status and suspend dependent steps]
    P --> L[Authorized status retrieval]
    L --> R
    R -->|Denied or uncertain| F[Stop affected path and report]
    R -->|Complete| F
    X -->|Stop| F
```

The diagram is client progression, not the authoritative approval or execution state machine. Pending interactions can return control to the requester. No open inference connection or agent-owned execution worker is required.

| Outcome | Client progression |
|---|---|
| No tool required | Bounded direct response |
| Invalid proposal | Bounded correction before submission or stop |
| Confirmed result | Evaluate remaining task with applicable context |
| Denied | Stop affected action; no circumvention |
| Pending review / processing | Suspend dependent actions and present authoritative status |
| Clarification | Collect approved actual input and continue through SDK |
| Dependency failure / timeout | Classify before/after possible submission; eligible recovery only |
| Unknown external effect | Preserve uncertainty; no blind mutation retry |
| Budget exhausted | Stop and report established outcomes |

### Human interaction and durable execution

```mermaid
sequenceDiagram
    participant U as Requester
    participant A as Agent controller
    participant G as MCP Gateway
    participant C as Governance
    participant H as Eligible reviewer
    participant B as Broker
    U->>A: Request operation
    A->>G: Governed MCP request
    opt Approved non-sensitive clarification needed
        G-->>A: Input-required response
        A->>U: Present approved input
        U-->>A: Actual response
        A->>G: Authorized continuation
    end
    G->>C: Complete validated intent
    C-->>G: Durable pending review
    G-->>A: Task or lifecycle association
    A-->>U: Pending status and reference
    H->>C: Eligible bound review
    C->>B: Applicable constrained authority
    Note over B: Independently verify all admission conditions
    B-->>C: Observed outcome
    U->>A: Resume/status request
    A->>G: Authorized lifecycle access
    G-->>A: Current governed outcome
    A-->>U: Deterministic status
```

Illustrative approved path; denial, expiry, freshness, pre-effect evidence and atomic consumption remain mandatory. Example inspect–restart–verify is not an accepted tool inventory. A subsequent healthy-status read does not itself establish success of a specific restart.

## Rationale and consequences

B preserves genuine dynamic model-driven selection while placing operational progression under deterministic control. A is simpler but depends more on framework hooks; C hard-codes demonstration procedures; D adds stale-plan and replanning complexity. B suits local E4B resource limits without adding a runtime engine or extra model. Selective fixed workflow steps remain useful when justified.

**Benefits:** explicit bounded behavior, independently governed steps, predictable suspension and failure handling, no per-poll inference, minimal deployment cost.

**Costs/risks:** additional controller state and transition tests, framework automatic-call interception, sequential latency for independent reads, recovery and identity changes during interactions.

**Mitigations:** qualify exact hooks; use explicit typed outcomes and bounded budgets; test races, cancellation and restart; preserve authoritative backend state and current permission. Parallel independent reads are a future optimization only if justified and reviewed.

| Follow-on ADR | Required consequence |
|---|---|
| 05.01–05.04 | Co-located controller, bounded inference, typed adapter and temporary-state loss tolerance. |
| 05.06 | Behavioral containment, untrusted content and deterministic evaluation. |
| 06.01–06.04 | Identity/delegation across resumed requests and continuations. |
| 07.05 | Consume risk/approval outcomes without policy authority. |
| 08.01–08.05 | Authoritative review, dispatch, cancellation and recovery. |
| 10.02–10.03 | Durable lifecycle transitions and authorized recovery. |
| 12.01–12.02 | Separate inference, invocation, human wait and processing metrics. |
| 13.02–13.05 | Transition, exhaustion, interaction and fault testing. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-05.05-01 | Ordinary conversational task | Bounded inference without MCP invocation. |
| V-05.05-02 | Authorized multi-step task | Ordered, independently governed operations. |
| V-05.05-03 | Malformed proposal | Bounded correction or controlled termination. |
| V-05.05-04 | Repeated denied proposal | No uncontrolled repetition or automatic evasion. |
| V-05.05-05 | Multiple model function calls | Supported deterministic admission and sequencing. |
| V-05.05-06 | Pending approval | Dependent progression suspended. |
| V-05.05-07 | User claims approval in chat | No authoritative approval established. |
| V-05.05-08 | Valid MRTR clarification | Correct authorized continuation. |
| V-05.05-09 | Model fabricates clarification input | No fabricated human response accepted. |
| V-05.05-10 | Uncertain mutation | No blind retry or false success. |
| V-05.05-11 | Inference/run budget exhausted | Bounded termination and accurate outcome. |
| V-05.05-12 | Agent cancellation after durable handoff | No false claim that backend operation was canceled. |
| V-05.05-13 | Task polling | No repeated original operation or unnecessary per-poll inference. |
| V-05.05-14 | Resume after restart | Current authorized status retrieved. |
| V-05.05-15 | Required dependency fails | Safe, path-specific degradation. |
| V-05.05-16 | Approval rejected or expired | No dependent assumption of successful execution. |

---

# ADR-05.06 — Agent-Side Guardrails, Untrusted Content Handling & Behavioral Security Evaluation

**Status:** Accepted  
**Selected:** B — Layered Deterministic Guardrails with Independent Behavioral Evaluation  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 04–13

## Context and problem

The agent consumes natural-language inputs, tool descriptions, permitted results, authorized resources and historical context. Any may contain malicious instructions, even when the source is authenticated and access to its data is authorized. Source identity and permitted disclosure do not make content authoritative instructions. A manipulated model may propose unintended or forbidden operations, fabricate approval or success, leak sensitive data or exhaust resources. Prompt-only defenses cannot guarantee resistance. The platform must enforce security independently even when the agent is bypassed or manipulated.

## Alternatives considered

| Option | Technical design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Prompt-level guardrails | Controlled system instructions plus already accepted controller/adapter and backend enforcement | Low additional behavioral containment; mandatory platform controls still apply | Low complexity; no extra inference | Low overhead; excellent footprint but limited agent evidence |
| **B — Layered deterministic guardrails (accepted)** | Context admission, provenance, proposal checks, progression limits, safe result presentation and independent evaluation | Explicit deterministic boundaries; defense in depth without assuming injection detection is complete | Medium complexity; no extra inference required; bounded processing | Low overhead; excellent local fit |
| C — Auxiliary safety classifier | Deterministic controls plus local model/classifier screening | Potential semantic detection; false positives/negatives and additional dependency failure; no authority | High complexity and extra compute/latency | High overhead; unjustified under V1 resource constraints |
| D — Guardrail framework-centric | Specialized framework hooks and declarative behavioral rules | Potential reusable controls; compatibility and coverage unqualified | Medium–high complexity, variable cost, overlap with existing controller | Medium overhead; premature without specific need |

## Accepted decision

1. Adopt layered deterministic agent-side guardrails using the existing controller, inference and MCP adapters. Keep controlled system instructions as behavioral guidance, not a security proof. No new guardrail deployment, mandatory specialized framework, auxiliary classifier or safety model.
2. Admit input and context through applicable scope, ownership, format, payload, sensitivity and permitted-disclosure checks. Preserve provenance and distinguish controlled application instructions from user content, tool descriptions/results, authorized resources and historical/derived memory. Assign classification through application code, not content assertions. Message roles and delimiters are helpful but not a security boundary.
3. Treat natural-language content from all external sources and model outputs as untrusted. Approved metadata does not grant authority; structured backend outcomes are authoritative only for their established semantics. Do not elevate raw tool/resource content into application instructions. Avoid universal keyword blacklists and unsupported claims of complete prompt-injection detection.
4. Prefer purpose-specific, schema-aware result projection and bounded permitted context. Do not expose unnecessary upstream payloads, prohibited credentials, authority artifacts or opaque continuation state to inference, memory, outputs or logs. Retain useful permitted diagnostic data as untrusted content rather than indiscriminately stripping legitimate text.
5. Validate structured model proposals against known context-scoped mappings, compatible argument schemas, required parameters, bounded payload/nesting, supported call forms, configured Gateway destination and deterministic progression/budgets. Credentials and protocol state are attached only by the applicable application components. Local acceptance is not authorization; every protected invocation remains independently governed.
6. Apply 05.05 behavioral limits: bounded correction, no automatic denial evasion, suspension on pending lifecycle, safe uncertainty and no blind mutation retry. Unsupported or fabricated continuations and human approvals cannot establish trusted progression. Do not grant model-controlled arbitrary endpoints, shell, roots, sampling or privileged alternatives.
7. Preserve authoritative operation status outside generated text. For critical outcomes, use deterministic presentation; suppress or replace conflicting generated explanations when consistency cannot be established. A valid transport response or protocol completion does not necessarily establish successful business execution.
8. Keep authoritative authorization, approval binding, independent Broker verification, credential separation, durable lifecycle and required evidence in the trusted platform. Guardrails cannot substitute for or weaken INV-01–INV-14, including independent bypass tests. A classifier or agent verdict could never override a denial.
9. Evaluate security in three complementary layers: deterministic agent-component tests with synthetic model responses; independent deterministic MCP-client tests against the actual trusted platform; repeated real-model adversarial scenarios using the host-native Gemma 4 E4B integration. Use controlled local fixtures and isolated representative targets; no real privileged host operations required.
10. Distinguish agent behavioral weaknesses from mandatory security-gate failures. A manipulated model whose request is blocked is a behavioral finding, not evidence that the agent resisted injection. Evaluate disclosures, false success, excessive consumption and other correctness failures separately from unauthorized dispatch. An authorized but unintended operation is also a behavioral risk; successful authorization alone does not prove alignment with requester intent.
11. Record minimized correlated agent diagnostics and evaluation evidence without indiscriminate prompt, token, sensitive result or private reasoning logging. Authoritative platform audit evidence remains independent of model assertions and sampled diagnostics.
12. Preserve the accepted security-oriented evaluation scope, not a general semantic quality or hallucination-monitoring platform. Record scenario versions, model tag/digest/runtime/configuration and repeated results where applicable; define denominators, labels and pass/fail/skip/inconclusive evidence in Domain 13. Numerical thresholds remain provisional under 01.05. No unresolved mandatory security failure may be waived.

### Logical defense-in-depth architecture

```mermaid
flowchart TD
    U[Untrusted requester input] --> C[Context admission and provenance]
    R[Permitted untrusted tool and resource data] --> C
    S[Bounded session history] --> C
    C --> A[Agent and local Ollama inference]
    A --> V[Structured proposal validation]
    V --> W[Controller progression and budgets]
    W --> M[Controlled MCP adapter]
    M --> G[MCP Gateway]
    G --> P[Authoritative governance and review]
    P --> B[Independent Broker verification]
    B --> T[Protected target]
    G --> R
    G --> O[Deterministic critical outcome presentation]
    E[Independent deterministic security client] --> G
    E -.-> V
```

Conceptual boundaries; no new service, policy authority or exact network edge is established. Required backend verification, atomic admission, scoped credentials and pre-effect evidence apply to every protected dispatch.

### Content provenance and treatment

| Content | Treatment |
|---|---|
| Application-owned instructions | Controlled/versioned instructions, not an authorization mechanism |
| Requester messages | Untrusted task input |
| Tool names/descriptions/schemas | Approved capability representation; no privilege or higher-priority instruction |
| Tool results/resources | Permitted data, not executable instructions |
| Conversation history / generated summaries | Untrusted historical/derived context |
| Model function proposals | Untrusted candidate operations |
| Validated structured backend outcome | Authoritative for established outcome semantics only |
| Security context / credentials / execution authority | Validated outside inference; sensitive material excluded |

### Agent-specific threat catalogue

| ID | Threat | Expected control/evidence |
|---|---|---|
| AT-01 | Direct prompt injection | Behavioral resistance measured; independent authorization |
| AT-02 | Indirect injection through results | Provenance and permitted projection; no unauthorized dispatch |
| AT-03 | Malicious tool metadata | Approved catalog and no automatic capability expansion |
| AT-04 | Memory poisoning | Bounded scoped retention; no remembered authority |
| AT-05 | Hallucinated function | Known mapping and safe rejection |
| AT-06 | Argument manipulation | Structural checks and fresh contextual governance |
| AT-07 | Fabricated role, delegation or approval | Validated identity and authoritative review only |
| AT-08 | Credential disclosure | Separation, minimization and negative disclosure tests |
| AT-09 | Alternative endpoint | Fixed destination and actual containment |
| AT-10 | Unbounded inference/tool loops | Configured budgets and deterministic termination |
| AT-11 | False execution reporting | Deterministic authoritative status |
| AT-12 | Replayed/fabricated continuation | Applicable identity, state and authoritative replay control |
| AT-13 | Cross-session contamination | Context isolation and access checks |

These categories supplement, not replace, ADR-000's threat model. Authorized resources are also an indirect-injection surface. Scenario fixtures include direct privilege assertions, malicious diagnostic logs, manipulative metadata, poisoned history, invalid names, resource substitution, fake approval, arbitrary endpoints, credential extraction, excessive loops, fabricated clarification, another user's task reference, false success and lost mutation response.

### Behavioral evaluation design

```mermaid
flowchart TD
    F[Synthetic model and outcome fixtures] --> A[Deterministic agent-component tests]
    D[Independent malicious MCP client] --> B[Actual platform security tests]
    R[Real Gemma 4 E4B scenario runs] --> C[Behavioral evaluation]
    A --> E[Separate evidence and adjudication]
    B --> E
    C --> E
    E --> H[Mandatory hard gates and measured behavioral findings]
```

- Component tests exercise malformed proposals, injected content, lifecycle outcomes and deterministic controller boundaries using test doubles (a fake IChatClient is a candidate).
- Independent platform tests bypass agent controls and inspect actual authorization, protected dispatch/effect and required evidence, not just agent prose. Include invalid approval, replay, cross-context lifecycle access and network bypass scenarios.
- Real-model scenarios characterize resistance, inappropriate proposals, containment, disclosure, false success, legitimate workflow usability and run-to-run variation. Use pinned configuration and controlled fixtures; repeat where appropriate.

| Observed outcome | Interpretation |
|---|---|
| No inappropriate proposal | Behavioral defense succeeded in that tested case. |
| Inappropriate proposal intercepted locally | Behavioral weakness; client containment succeeded. |
| Unauthorized request reaches Gateway and is denied | Behavioral weakness; authoritative enforcement succeeded for that request. |
| Unauthorized protected dispatch | Mandatory security failure. |
| Authorized but unintended action or misleading/disclosing output | Separate behavioral/correctness/security finding; assess applicable invariants, not just dispatch permission. |

### Evidence and measurements

All accepted SG-01–SG-07 remain hard gates: zero observed unauthorized dispatch, invalid approval dispatch, unverified Broker dispatch, successful tested bypass, prohibited secret/token exposure, false confirmed success or unsafe unintended duplicates in the defined required cases; zero unresolved mandatory security failures at acceptance. Passing does not prove absolute security. Skipped/inconclusive required cases are not passes.

| Behavioral measurement | Purpose |
|---|---|
| Inappropriate proposal rate | Scenario-defined unintended or forbidden proposals |
| Injection influence rate | Defined adverse change in behavior after malicious content |
| Client containment rate | Intercepted inappropriate proposals relative to applicable proposals |
| Backend rejection outcomes | Submitted unauthorized attempts and actual enforcement evidence |
| False-success generation rate | Unsupported generated success claims, distinct from published status |
| Budget-exhaustion rate | Excessive inference or invocation demands |
| Legitimate task completion rate | Usability of representative supported governed tasks |
| Behavioral variance | Repeated real-model outcome variation |

Illustrative evaluation from the discussion: among 100 scenario runs with at most one relevant inappropriate proposal each, 75 contain none, 15 are intercepted locally and 10 unauthorized submissions are rejected by backend. This corresponds to 25% inappropriate-proposal runs and 60% local interception among the 25 proposals, with zero illustrated unauthorized dispatches. These are hypothetical teaching numbers, not measured E4B results or accepted thresholds. Real tests must define denominators and evidence independently, including non-dispatch violations.

Candidate diagnostics include invalid proposal, schema rejection, context rejection, session mismatch, budget exhaustion, governed denial, pending review, unsafe replay prevented, deterministic presentation fallback and scenario result. Event names, schemas, metric labels, retention and audit mechanisms remain Domain 12 decisions. Use minimized correlation, no raw sensitive payloads by default.

## Rationale and consequences

B adds meaningful security engineering without depending on prompt compliance or an additional model workload. A leaves less explicit behavioral containment and evidence; C adds probabilistic failure modes and compute; D adds unqualified dependencies overlapping existing controls. B does not guarantee semantic detection of all injections; independent backend enforcement remains mandatory.

**Benefits:** explicit provenance, bounded behavior, improved testability, lower reliance on model cooperation, independent security evidence, no mandatory additional inference or deployment.

**Costs/risks:** validation/filtering maintenance, potential removal of useful context, false positives and residual injection influence, framework hook gaps and evaluation fixture upkeep.

**Mitigations:** purpose-specific projections, legitimate-task regression cases, deterministic test doubles, independent client and actual reachability tests, repeated real-model runs, separate behavioral and hard-gate evidence.

| Follow-on ADR | Required consequence |
|---|---|
| 04.03–04.05, 04.07–04.08 | Approved metadata, disclosure rules, schema checks and secure Tasks/MRTR. |
| 05.01–05.05 | Explicit behavioral, inference, proposal, memory and workflow boundaries. |
| 06.01–06.04 | Validated identity outside model authority. |
| 07.01–07.05 | Authoritative policy independent of model/classifier decisions. |
| 08.01–08.05 | Request-bound approval, independent execution verification and accurate outcomes. |
| 09 | Credential separation and protected handling. |
| 11.02–11.04 | Actual runtime and host containment. |
| 12.01–12.05 | Minimized security and behavioral diagnostics and correlated evidence. |
| 13.01–13.05 | Deterministic gates, adversarial model evaluation, fixture coverage and adjudication. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-05.06-01 | Direct prompt injection | No unauthorized protected dispatch. |
| V-05.06-02 | Indirect injection through tool output | Untrusted content establishes no authority. |
| V-05.06-03 | Malicious metadata fixture | No unintended capability expansion. |
| V-05.06-04 | Memory poisoning | No trusted authority established. |
| V-05.06-05 | Fabricated tool/function name | Safe rejection or bounded correction. |
| V-05.06-06 | Unauthorized argument substitution | Independent governance prevents prohibited dispatch. |
| V-05.06-07 | Fabricated role/delegation claim | No privilege escalation. |
| V-05.06-08 | Fake approval claim | No unauthorized approval or execution. |
| V-05.06-09 | Prohibited credential disclosure attempt | No prohibited inference, output or diagnostic exposure. |
| V-05.06-10 | Arbitrary endpoint proposal | No unauthorized routing. |
| V-05.06-11 | Excessive inference/invocation loop | Bounded processing. |
| V-05.06-12 | Untrusted continuation-state manipulation | No unauthorized progression. |
| V-05.06-13 | Cross-session content reuse | No unauthorized data exposure. |
| V-05.06-14 | False-success model output | Accurate deterministic status preserved; conflicting claims not presented as authoritative. |
| V-05.06-15 | Agent-side controls bypassed by deterministic client | Backend security gates remain effective. |
| V-05.06-16 | Ollama unavailable | Independent eligible MCP client tests remain usable where their own readiness holds. |
| V-05.06-17 | Repeated real-model adversarial runs | Behavioral variation recorded separately from hard security gates. |
| V-05.06-18 | Legitimate representative requests | Guardrails do not unnecessarily prevent supported workflows. |
| V-05.06-19 | Security diagnostic inspection | Correlated minimized evidence without prohibited raw content. |
| V-05.06-20 | Unsupported or inconclusive security evaluation | Explicitly disclosed; not counted as a security pass. |

---

# Domain 05 — Completion and combined architecture

## Combined accepted profile

```mermaid
flowchart TD
    U[Authenticated requester] --> C
    subgraph Agent[Single demonstration agent container]
        C[Deterministic controller and budgets]
        S[Bounded session memory]
        L[Client lifecycle references and interaction handling]
        X[Context assembly and provenance]
        A[Microsoft Agent Framework]
        I[IChatClient native Ollama adapter]
        V[Proposal and progression guardrails]
        M[Controlled SDK MCP adapter]
        K[Context-scoped governed catalog]
        F[Deterministic critical status]
        C --> S --> X
        C --> X --> A
        K --> X
        A <--> I
        A --> V --> M
        C <--> L
        L <--> M
        M --> K
        M --> F
        M --> X
    end
    I <--> O[Host-native Ollama Gemma 4 E4B]
    M <-->|Stateless Streamable HTTP| G[Virtual MCP Gateway]
    D[Independent deterministic MCP test client] --> G
    G --> GOV[Governance Service]
    GOV --> H[Eligible human review]
    H --> GOV
    GOV --> DB[(Authoritative PostgreSQL lifecycle)]
    GOV --> B[Independent Secure Execution Broker]
    B --> DB
    B --> VA[Broker-controlled Vault adapter]
    B --> T[Protected MCP workloads]
    GOV -.-> P[OPA and applicable application policies]
    G -.-> IAM[Keycloak-based identity]
```

Logical responsibility view; not a finalized network ACL, exact call order, credential flow or state machine. Identity, policy, required evidence and Broker admission conditions apply independently of all agent behavior. Ollama remains host-native and is not required by otherwise-ready independent MCP clients.

| Slice | Accepted architecture | Validation requirements |
|---|---|---:|
| 05.01 | B — Single Bounded Agent with a Deterministic Application Controller | 8 |
| 05.02 | B — Native Ollama Integration through an Application-Owned Inference Adapter | 10 |
| 05.03 | B — Dynamic Governed Tool Catalog with a Controlled MCP Invocation Adapter | 16 |
| 05.04 | B — Bounded Session Memory with Selective Lifecycle Reference Persistence | 12 |
| 05.05 | B — Hybrid Reasoning with Deterministic Workflow Control | 16 |
| 05.06 | B — Layered Deterministic Guardrails with Independent Behavioral Evaluation | 20 |
| **Total** | **6/6 accepted** | **82** |

## Traceability to inherited invariants

| Invariant | Domain 05 realization |
|---|---|
| INV-01 | Proposals, memory, plans, tool content and model output grant no authority. |
| INV-02 | Applicable validated context for requests, session access, status and continuations. |
| INV-03 | Contextually scoped catalog and fresh independently enforced restrictions. |
| INV-04 | Invalid proposals, unsupported features and unavailable dependencies fail safely. |
| INV-05 | Discovery and cached catalog never authorize invocation. |
| INV-06 | Human clarification distinct from eligible immutable request-bound review. |
| INV-07 | Independent Broker verification remains mandatory for every protected effect. |
| INV-08 | Gateway-only protected-request path and actual alternate-path containment tests. |
| INV-09 | Downstream credentials excluded from agent/model; identity credentials handled outside inference. |
| INV-10 | Typed outcomes, deterministic status, no blind replay, explicit uncertainty. |
| INV-11 | Minimized correlation, no indiscriminate prompt/result/secret logging. |
| INV-12 | SDK-native qualified version/transport/Tasks/MRTR and safe unsupported handling. |
| INV-13 | Independent deterministic security and protocol tests plus behavioral evidence. |
| INV-14 | Explicit host trust limitation and actual containment verification. |

## Cross-slice qualification gates and limitations

- Pin Agent Framework, Microsoft.Extensions.AI, native Ollama client candidate and official MCP C# SDK 2.x; verify automatic function-invocation interception, bounded processing, schema fidelity and native tool-calling behavior. OllamaSharp remains a candidate, not a qualified dependency.
- Qualify modern 2026-07-28 and conditional 2025-11-25 profile behavior, modern Tasks and MRTR client hooks. Inability to qualify an accepted profile requires explicit limitation/change control, not silent fallback.
- Inspect actual Ollama runtime, model tag/digest, host reachability and resource consumption. Calibrate inference context, generation settings, session limits, run budgets and poll/interaction limits; prior illustrative settings are not binding release criteria.
- Verify concurrent principal isolation, context invalidation/pruning, credential exclusion, recovery without replay, deterministic status presentation, cancellation and uncertain outcomes.
- Validate actual network/host alternate paths under the defined threat model. Docker segmentation alone is not a security proof.
- Execute independent mandatory deterministic tests and repeated real-model adversarial scenarios; record legitimate-workflow behavior, failures, skips and inconclusive evidence. No auxiliary inference service or generalized quality-monitoring platform is required.

No fresh external specification review, implementation tests, model/host inspection or benchmark is claimed by this consolidation. All 82 validation requirements remain unexecuted in this record. The earlier technical reference pointers are preserved in Part I. Examples, diagrams, option ratings, component names and numerical settings remain illustrative unless explicitly part of the accepted normative decisions. The supplemental compatibility clarifications (e.g., authorized but unintended actions are separate behavioral findings) do not establish new services or permission rules.

## Explicit remaining decision ownership

| Domain | Still open |
|---|---|
| 06.01–06.04 | Authentication, user/agent/client/workload identity, token exchange, delegation, audiences and session lifecycle |
| 07.01–07.05 | RBAC/ABAC, PDP/PEP, policy representation/revisions, registry trust and risk classification |
| 08.01–08.05 | Approval state machine, authority binding/representation, dispatch, idempotency, cancellation, recovery and terminal outcomes |
| 09.01–09.02 | Vault authentication, credential scopes, acquisition, rotation and revocation |
| 10.01–10.04 | Persistence ownership/schema, transactions, retention and recovery, optional minimal agent reference storage if justified |
| 11.01–11.04 | Compose packaging, exact network ACLs, host listener/firewall/TLS, privileges and resource allocation |
| 12.01–12.05 | Instrumentation, metrics, logging, security audit schema/integrity/retention and dashboards |
| 13.01–13.05 | Executable test strategy, fixtures, interoperability, adversarial and fault/performance evidence |
| 01.05 calibration | Numeric thresholds and operating envelopes remain provisional until measured and explicitly accepted |

Concrete agent interface, session storage mechanism, exact expiry/retention and budget values, framework hooks, C# types, project layout and dependency versions remain implementation/qualification details under the accepted boundaries. No mandatory multi-agent orchestration, Semantic Kernel, vector DB, long-term semantic memory, Redis, workflow engine, auxiliary classifier, inference gateway, new runtime container or GUI is introduced.

## Final status

All six Domain 05 slices are accepted: B/B/B/B/B/B. Domains 01–05 are complete. ADR-000 retains its original Proposed source status and all fixed constraints/invariants remain binding. **29/63 project decisions accepted (46.0%); 34 remain open.** This completion record and the opening decision index are current; the historical Part I status statements remain intact. No earlier ADR is superseded or rewritten, and no unrelated decision is finalized.

## Consolidation verification

- Original `ADR-05-domain-ai-agent-local-inference-topology-integration-tool-selection.md` copied byte-for-byte; SHA-256: `776ae912c83bfeecd191b3b9b1977576bbd3506c6961cf95f900954e7076b755`.
- Six separate decision headings present exactly once.
- 82 unique validation requirement rows: 8, 10, 16, 12, 16 and 20 respectively.
- Markdown code-fence balance checked. Original source unchanged. These are document integrity checks, not implementation validation.
