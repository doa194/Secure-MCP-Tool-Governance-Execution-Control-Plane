# ADR-12 — Observability, Logging & Security Audit (Complete Domain Record)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — all five Domain 12 decisions  
> **Decision owner:** Project owner  
> **Completion date:** 2026-11-28  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Consolidation:** Original ADR-12.01–12.03 batch reproduced byte-for-byte, followed by accepted ADR-12.04–12.05 and a completion record.

## Current authoritative decision index

| Slice | Option | Accepted decision | Record |
|---|---|---|---|
| 12.01 | B | Hybrid Automatic and Semantic OpenTelemetry Instrumentation | Part I |
| 12.02 | B | Layered Operational and Governance-Aware Metrics | Part I |
| 12.03 | B | Centralized Structured Application Logging with Serilog and Loki | Part I |
| 12.04 | B | Transactional Owner-Local Audit with Tamper-Evident Chains and Protected Checkpoints | Part II |
| 12.05 | B | Governance-Aware Dashboards, Native Alerting and Evidence-Driven Incident Diagnostics | Part II |

**Reading rule:** Part I is the unchanged original accepted file, including historical open-decision lists, progress, headings and qualification register. Parts II and III resolve the previously open 12.04–12.05 decisions; they do not rewrite earlier decisions. Retain the original file in repository history if retiring its separate copy.

**Project progress:** 58 of 63 slices accepted (92.1%); Domains 01–12 complete; five Domain 13 slices remain open.

---

# Part I — Original accepted batch ADR-12.01–12.03 (verbatim)

# ADR-12 — Observability, Logging & Security Audit (Batch 12.01–12.03)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — project owner explicitly selected B/B/B with all applicable described enhancements, without modifications  
> **Decision date:** 2026-11-28  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Supersedes:** None  
> **Remaining Domain 12 decisions:** ADR-12.04 and ADR-12.05

## 0. Decision register and compatibility

| Slice | Accepted option | Decision |
|---|---|---|
| ADR-12.01 | B — Hybrid Automatic and Semantic OpenTelemetry Instrumentation with Lifecycle-Aware Context Propagation and Direct OTLP Export | Combine framework and domain instrumentation, trust-boundary-aware context handling and bounded export directly to Jaeger v2. |
| ADR-12.02 | B — Layered Operational and Governance-Aware Metrics Architecture with Path-Specific SLIs, Provisional SLOs and Independent Security Acceptance Gates | Use RED/golden signals and semantic lifecycle metrics, direct OTLP application metrics and native infrastructure scraping, with calibrated path-specific objectives. |
| ADR-12.03 | B — Centralized Structured Application Logging with Serilog, Bounded Docker-Native Logging and Direct Loki Integration | Produce minimized correlated JSON diagnostics, retain bounded Docker-local logs, and export asynchronously to a new single-instance Loki backend without a mandatory collection agent. |

These remain three independent accepted decisions. Consolidation does not merge their identities. The owner explicitly approves Loki as the additional dependency proposed in 12.03. No accepted predecessor is rewritten. Example spans, metrics, fields, configuration values and numerical objectives remain illustrative unless explicitly identified as requirements. No tests, benchmarks or deployment compatibility are claimed completed.

### 0.1 Authoritative project sources

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` and `ADR-01-domain-operational-model-quality-attributes.md` — 01.01–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` and `ADR-02-domain-system-architecture-communication-context-reliability.md` — 02.01–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete 03.01–03.05.
- `ADR-04-domain-mcp-protocol-integration-complete.md` — 04.01–04.08.
- `ADR-05-domain-ai-agent-local-inference-complete.md` — 05.01–05.06.
- `ADR-06-domain-identity-authentication-delegation-complete.md` — 06.01–06.04.
- `ADR-07-domain-authorization-policy-tool-governance-complete.md` — 07.01–07.05.
- `ADR-08-domain-approval-secure-execution-complete.md` — 08.01–08.05.
- `ADR-09-domain-secrets-credential-security-complete.md` — 09.01–09.02.
- `ADR-10-domain-database-state-persistence-complete.md` — 10.01–10.04.
- `ADR-11-domain-docker-deployment-network-security-complete.md` — 11.01–11.04.
- Domain 12 batch evaluation and explicit project-owner B/B/B confirmation in the project conversation.

Current completion indexes take precedence over historical open-decision lists. Earlier evaluation examples and external citation handles are not independent normative specifications; implementation documentation and exact release/package compatibility must be qualified.

### 0.2 Binding predecessor compatibility

| ADR | Accepted options | Binding consequence |
|---|---|---|
| 01.01–01.05 | B/B/B/B/B | Bounded product, explicit actors, UC-01–UC-08, FR-01–FR-15, SEC-01–SEC-14, reproducible operations; hard security/protocol gates and provisional numeric objectives. |
| 02.01–02.05 | B/B/C/B/B | Separate Gateway, Governance and Broker; independent enforcement; authenticated versioned HTTP/JSON; layered identities and durable correlation; path-specific failure gating. |
| 03.01–03.05 | B/B/B/B/B | Responsibility-aligned applications, SDK-integrated pipeline, explicit modules, command-driven durable processing and operation-specific resilience. |
| 04.01–04.08 | B/B/B/B/B/A/B/B | Governed virtual MCP Gateway, curated enrollment, bounded compatibility/context, Broker-owned upstream integration, stateless Streamable HTTP, bounded Tasks and pre-execution non-sensitive MRTR. |
| 05.01–05.06 | B/B/B/B/B/B | Single bounded agent, host-native Ollama/Gemma 4 E4B, governed catalog, bounded memory, deterministic workflow and independent evaluation; inference separately measured. |
| 06.01–06.04 | B/B/B/B | Keycloak OIDC, normalized issuer-qualified principals, workload credentials, bounded delegation and applicable current identity checks. |
| 07.01–07.05 | B/B/B/B/B | Shared OPA PDP, distributed PEPs, RBAC/ABAC, revisioned policy/trust, contextual risk and mandatory obligations; no reusable positive invocation decision cache. |
| 08.01–08.05 | B/B/B/B/B | Durable approval, canonical intent binding, single-use authority, independent Broker pipeline, safe recovery and separate effect/result/delivery semantics. |
| 09.01–09.02 | B/B | Keycloak-backed Vault JWT authentication, scoped JIT credentials, bounded retention, persistent Vault and independent cleanup obligations. |
| 10.01–10.04 | B/B/B/B | Ownership-aligned PostgreSQL schemas and roles, revisioned state, owner-local transactions, durable handoff and replay-safe recovery. |
| 11.01–11.04 | B/B/B/B | Unified modular Compose, default-deny connectivity, risk-tiered hardening, constrained host integration and resource governance. |

### 0.3 Fixed stack and invariants

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native Ollama with Gemma 4 E4B; Keycloak; OPA and application policies; PostgreSQL 19.0 (`postgres:19.0`); HashiCorp Vault Community Edition (`hashicorp/vault:2.2.2`); Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. Loki is now accepted as an additional diagnostic backend. All runtime services except Ollama remain containerized. Trusted host development and operator tooling is permitted. No cloud, Kubernetes, general inference gateway or semantic model-quality monitoring. Other new dependencies require explicit architectural justification and qualification. Existing image selections are preserved, not reverified.

| Invariant | Preserved guarantee |
|---|---|
| INV-01 | No model-derived authority. |
| INV-02 | Authenticated principal and applicable delegation. |
| INV-03 | Least privilege. |
| INV-04 | Deny by default. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Exact request-bound, bounded approval. |
| INV-07 | Independent Broker verification. |
| INV-08 | Bypass resistance within the defined threat model. |
| INV-09 | Credential separation and intended audience/scope. |
| INV-10 | Explicit uncertain outcomes and safe retry semantics. |
| INV-11 | Correlated, minimized security evidence. |
| INV-12 | Supported/negotiated MCP protocol correctness. |
| INV-13 | Independent deterministic validation. |
| INV-14 | Explicit host trust boundary. |

No containment claim is made against a compromised host, privileged administrator or kernel. Docker network membership is not directional access control. Single-host operation is not HA. All comparative assessments are qualitative expectations, not benchmarks.

### 0.4 Shared evidence boundary

Traces describe causal diagnostic activity; metrics describe aggregate operational behavior; logs describe discrete diagnostic events. None establishes authority or proves an external effect. Owner-controlled durable state and required evidence retain their accepted security and transactional semantics. Optional telemetry loss may degrade visibility but cannot bypass required controls. Required pre-dispatch evidence cannot be omitted; post-dispatch evidence failure cannot undo an external effect and must preserve uncertainty or recover established evidence. ADR-12.04 owns detailed audit contracts, integrity, retention and access. ADR-12.05 owns dashboards, alerts and investigation workflows.

---

# ADR-12.01 — OpenTelemetry Instrumentation, Trace Propagation & Distributed Context

**Status:** Accepted  
**Selected:** B — Hybrid Automatic and Semantic OpenTelemetry Instrumentation with Lifecycle-Aware Context Propagation and Direct OTLP Export  
**Date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 02–13

## Context and architectural problem

The platform spans authenticated internal requests, distinct MCP boundaries, human review, durable workers, independent Broker verification, scoped credential acquisition, dispatch, outcome recording and recovery. Standard HTTP spans alone cannot explain the security-significant stages or correlate a lifecycle spanning multiple connections and restarts. Diagnostic identity must never be treated as security authority, and sensitive material must not be exported. The architecture requires actionable traces without a new mandatory telemetry processing service or unbounded resource use.

## Alternatives considered

| Option | Technical design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Direct automatic instrumentation | Framework spans, W3C context, batch OTLP to Jaeger | Simple pipeline; limited semantic visibility and lifecycle correlation | Low complexity and overhead | Low overhead; good footprint, insufficient alone |
| **B — Hybrid semantic instrumentation (accepted)** | Framework and ActivitySource spans, lifecycle links, source controls, direct OTLP | Explicit trust handling, meaningful lifecycle diagnostics; bounded export failure | Medium complexity, low–medium expected overhead | Low–medium overhead; excellent local fit, no extra container |
| C — Collector-centric | Semantic instrumentation plus standalone Collector, filtering, batching, routing and possible tail sampling | Central controls but additional ingestion/failure surface; source minimization still mandatory | Medium–high complexity; buffering and extra hop | Higher resource/operational cost; disproportionate for V1 |

## Accepted decision

1. Configure OpenTelemetry within each first-party application's composition root, with stable service identity and version resource attributes. Combine applicable ASP.NET Core, HttpClient, runtime/database instrumentation and explicit application-owned `ActivitySource` spans. Use shared narrow conventions, not shared security state or a new application service. Avoid instrumenting every method.
2. Instrument meaningful boundaries at four layers: transport; application/protocol/worker; governance; and protected execution/credential lifecycle. Span names and attributes describe actual established outcomes, not optimistic claims. Expected policy denial, pending review and unavailable decision must remain distinguishable. Protocol error mapping remains Domain 04.
3. Preserve distinct diagnostic, protocol, request, durable invocation, approval, execution, attempt and security identifiers. Trace IDs, span IDs, baggage and operation references confer no authorization. Stable durable lifecycle references remain available independently of trace sampling, expiration or restart. Use the authoritative owner contracts for protected lifecycle access.
4. Use W3C Trace Context for qualified authenticated internal HTTP paths. At untrusted client ingress, treat received trace context as untrusted; start a platform-controlled trace, optionally linking valid incoming context. Ignore or replace invalid diagnostic headers; do not allow incoming sampled flags to force excessive retention. Disable arbitrary baggage at untrusted boundaries; any later propagation uses a bounded non-sensitive allowlist. Do not propagate privileged material in tracing headers or baggage. Propagate to enrolled upstream/dependency boundaries only where supported and explicitly qualified.
5. Use parent-child relationships for bounded synchronous work. End initial processing spans on pending/accepted responses. Start bounded traces or processing spans for independent review, worker claims, deferred dispatch, recovery, reconciliation and credential cleanup; use appropriate span links and stable lifecycle references. Do not keep a span open across human deliberation or rely on one trace for a durable operation. Persist only minimal diagnostic correlation references where necessary, under owner-local rules.
6. Enforce source-level attribute minimization and review framework/integration defaults, URL capture, SQL statements/parameters and exception processing. Prohibit raw tokens, secrets, prompts, reasoning, raw sensitive tool payloads, full policy inputs and uncontrolled upstream errors. Bounded classifications and permitted opaque diagnostic references may be used; references that function as credentials must not be exported. Apply restricted diagnostic access under Domain 11.
7. Use direct bounded asynchronous OTLP trace export from first-party workloads to a combined Jaeger v2 collector/query deployment. Prefer bounded persistent local Badger trace storage subject to version/retention qualification; no trace retention guarantee is established by this decision. Use high/full sampling for controlled low-load development and selected deterministic validation, configurable head sampling for load tests, bounded batch queues and export timeouts. Make loss observable where practicable. No standalone Collector or tail sampling required initially. Exact release, storage limits, sampling rates and transport configuration require qualification.

### Semantic span coverage (illustrative)

| Owner | Example spans |
|---|---|
| Agent | `agent.run`, `inference.generate`, `agent.tool.select` |
| Gateway | `mcp.tools.list`, `mcp.tools.call`, `mcp.tasks.get` |
| Governance | `governance.evaluate`, `delegation.validate`, `risk.classify` |
| Policy/registry | `policy.evaluate`, `policy.obligations.validate`, `registry.capability.resolve`, `registry.trust.validate` |
| Review/authority | `approval.create`, `approval.review`, `approval.revalidate`, `authority.issue`, `authority.consume` |
| Broker | `execution.verify`, `execution.commit`, `execution.dispatch`, `execution.reconcile`, `execution.recover` |
| Credentials | `credential.acquire`, `credential.cleanup` |
| Protected MCP | `upstream.mcp.invoke`, `target.operation` |

Names are illustrative; they do not imply new endpoints or altered dispatch ordering. Record bounded service, method, outcome, risk and error classifications. Do not export full URLs containing sensitive queries, arbitrary exception payloads, authorization headers, SQL parameter values, raw tool arguments/results or full OPA input.

### Context and lifecycle view

```mermaid
flowchart TD
    subgraph T1[Trace A - initial request]
        A[Gateway controlled root] --> C[Governance evaluation]
        C --> P[Pending review outcome]
    end
    subgraph T2[Trace B - review]
        R[Reviewer request] --> V[Reviewer authorization]
        V --> D[Durable review transition]
    end
    subgraph T3[Trace C - deferred processing]
        W[Worker claim] --> B[Current Broker verification]
        B --> E[Protected dispatch and outcome]
    end
    P -. Causal span link .-> R
    D -. Causal span link .-> W
    P --> ID[(Stable invocation reference)]
    D --> ID
    E --> ID
```

Illustrative causal relationships, not a replacement for the accepted execution state machine. An ordinary immediate invocation uses bounded parent-child spans across qualified internal calls. Client trace links are optional and untrusted; identity is established independently.

### Illustrative .NET integration

```csharp
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("secure-mcp-governance"))
    .WithTracing(t => t
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSource("SecureMcp.Governance")
        .AddOtlpExporter());
```

```csharp
private static readonly ActivitySource Source = new("SecureMcp.Governance");

public async Task<PolicyDecision> EvaluateAsync(
    GovernanceRequest request, CancellationToken cancellationToken)
{
    using var activity = Source.StartActivity("governance.evaluate");
    var decision = await policyEvaluator.EvaluateAsync(request, cancellationToken);
    activity?.SetTag("governance.decision", decision.Outcome.ToString());
    return decision;
}
```

Examples omit endpoint configuration, authentication, trust-boundary propagation, attribute filtering, package imports and exporter controls. They are not deployable security configurations. A missing Activity listener must not change authorization behavior.

## Rationale and consequences

B supplies domain-level visibility and restart-safe correlation without a standalone Collector. A lacks semantic context; C adds processing infrastructure, memory and failure surfaces without a demonstrated requirement. Tail sampling is not a solution to arbitrarily long human workflows. Benefits are actionable traces, bounded resource use and clearer fault diagnosis. Costs include per-application instrumentation, context validation, redaction, export qualification and sampling gaps. Mitigate with narrow conventions, deterministic tests, source filtering and durable evidence independent of tracing.

| Failure | Required behavior |
|---|---|
| Jaeger unavailable / queue full | Bound time and memory; optional trace loss permitted; no unsafe fallback |
| Invalid or absent incoming context | Ignore/replace or establish local diagnostic context |
| Missing historical trace | Durable lifecycle remains accessible under authorized contracts |
| Uncertain execution | No fabricated success in telemetry or state |
| Mandatory evidence unavailable | Existing fail-safe and recovery contracts govern progression |

| Related ADR | Consequence |
|---|---|
| 02.04–02.05 | Preserve layered identity and diagnostic independence from required evidence. |
| 03.02–03.05 | Instrument handlers, modules, workers and bounded resilience paths. |
| 04.06–04.08 | Correlate distinct MCP interactions, Tasks and MRTR continuations. |
| 05.02–05.06 | Separate inference, agent behavior and governed invocation. |
| 06–09 | Describe security decisions and credential operations without authority material. |
| 10.02–10.04 | Preserve minimal owner-controlled correlation references and recovery semantics. |
| 11.02–11.04 | Qualify telemetry reachability and resource limits. |
| 12.03–12.04 | Correlate logs and durable evidence without depending on trace availability. |
| 13 | Validate propagation, minimization, overhead and exporter failures. |

## Validation requirements

| ID | Required evidence / pass condition |
|---|---|
| V-12.01-01 | Immediate invocation correlates across participating instrumented applications. |
| V-12.01-02 | Deferred approval and execution use bounded traces and stable operation correlation. |
| V-12.01-03 | Forged trace headers cannot establish security authority or force uncontrolled sampling. |
| V-12.01-04 | Untrusted baggage cannot propagate sensitive or arbitrary context. |
| V-12.01-05 | Sensitive sentinel values are absent from exported spans. |
| V-12.01-06 | Jaeger outage neither bypasses authorization nor disrupts otherwise safe operations through unbounded export. |
| V-12.01-07 | Trace export buffers remain bounded during failure. |
| V-12.01-08 | Restart/recovery remains correct without historical traces. |
| V-12.01-09 | Agent inference is distinguishable from governance and execution latency. |
| V-12.01-10 | Expected policy denial is distinguishable from technical failure. |
| V-12.01-11 | Telemetry connectivity does not establish forbidden workload reachability. |
| V-12.01-12 | Instrumentation overhead measured under declared local conditions. |

---
# ADR-12.02 — Operational Metrics, RED/Golden Signals, SLOs & Monitoring Coverage

**Status:** Accepted  
**Selected:** B — Layered Operational and Governance-Aware Metrics Architecture with Path-Specific SLIs, Provisional SLOs and Independent Security Acceptance Gates  
**Date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 01–13

## Context and architectural problem

Request traces and ordinary HTTP metrics do not establish whether the platform is making valid governance decisions, progressing approved work, enforcing Broker verification, resolving external effects or cleaning up credentials. A valid denial is a successful governance response, while inability to decide due to dependency failure is an availability failure even when fail-closed behavior is correct. Aggregate availability cannot compensate for a security violation. The platform must measure its separate functional paths and shared local resource constraints without adopting an extensive observability platform.

## Alternatives considered

| Option | Technical design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Standard RED and infrastructure | HTTP/runtime metrics, dependency health and conventional resource metrics | Simple pipeline; misses important governance and execution lifecycle behavior | Low complexity and overhead | Low overhead; good footprint, incomplete product coverage |
| **B — Layered governance-aware metrics (accepted)** | RED/golden signals, owner-defined domain metrics, hybrid OTLP/native scrape, path-specific SLIs and independent hard gates | Explicit outcome and dependency distinctions; bounded telemetry and cardinality | Medium complexity, low–medium expected overhead | Moderate overhead; excellent local fit |
| C — Comprehensive observability platform | Collector, extensive exporters/probes, span-derived metrics, SLO infrastructure and profiling | Broad visibility; more interfaces, dependencies and potential privileged collection surfaces | High complexity and resource cost | High operational overhead; disproportionate for V1 |

## Accepted decision

1. Establish six monitoring layers: runtime/resources, service/protocol, infrastructure dependencies, governance, execution/credentials, and agent/inference. Use purposeful metrics rather than unrestricted collection. Keep model inference separate from governance and external target processing; semantic model quality is outside scope.
2. Apply RED (rate, errors, duration) and the four golden signals (traffic, errors, latency, saturation). Measure active work, backlog age, concurrency limits, connection pressure and local CPU/memory/disk contention where relevant. Monitor operational and path-specific security readiness separately from process health. Metrics do not establish authorization or readiness on their own.
3. Assign metrics to the workload owning the observed operation. Governance owns policy/delegation/risk/review metrics; Broker owns verification, execution, effects, result/delivery, recovery and cleanup metrics. Do not obtain another owner's private state as a monitoring shortcut. Use bounded owner-local queries and refresh intervals for durable-state gauges; in-memory increments alone are insufficient across restarts. An unavailable measurement is unknown/stale, not zero.
4. Use native `System.Diagnostics.Metrics` instruments with OpenTelemetry for first-party applications; counters for event volume, histograms for latency, and suitable gauges for current state. Maintain a bounded semantic metric catalogue. Distinguish expected denials, approval-required, validation errors, dependency failures, overload, uncertain effects and confirmed outcomes; accepted work or HTTP success does not imply completed protected execution. Keep result delivery and credential cleanup separate from execution effect.
5. Enforce low-cardinality, allowlisted labels. Service, supported MCP method, bounded outcome/risk/operation/error categories and configured dependencies are acceptable. Curated tool IDs are conditional on a bounded catalogue and disclosure review. Prohibit user, invocation, execution and trace IDs as regular labels, arbitrary resource names, exception text and raw caller/model content. Use qualified exemplars for selected trace associations only where supported. Establish cardinality and resource budgets through qualification.
6. Adopt hybrid metrics collection: first-party OpenTelemetry SDKs push OTLP metrics directly to the qualified Prometheus OTLP receiver; Prometheus scrapes selected native infrastructure endpoints. No standalone Collector or prerelease application scraping exporter is mandated. Use bounded asynchronous export and explicit freshness/absent-series detection for push producers; `up` indicates scrape success only. Ingestion and scraping must be restricted and qualified under Domain 11. Authenticate/bind producer identity where needed; self-reported service labels are not sufficient attribution. Do not allow agent-originated metrics to masquerade as trusted Broker health. Targeted exporters or trusted host-side measurements may be proposed when justified, not automatically introduced. If direct OTLP ingestion fails security/compatibility qualification, record the blocker and obtain explicit approval for a qualified alternative rather than silently switching.
7. Define path-specific SLIs for governed discovery, decision processing, Broker verification, eligible execution handling, approval processing, durable progression, outcome resolution, recovery and local inference. Report dependency health as diagnostic input. Separate model inference, human waiting, downstream target runtime and governance-added overhead. Document interval boundaries, populations, warmup, concurrency, workload, measurement duration, versions and host conditions; nested/overlapping percentiles must not be added to estimate end-to-end percentiles.
8. Preserve illustrative numerical objectives only as calibration candidates, not binding release thresholds. Establish representative baselines and obtain explicit owner acceptance of calibrated objectives per ADR-01.05 and 13.05. Do not claim production uptime or HA. Report controlled steady-state and fault scenarios separately, including legitimate eligible failures in the denominator for the applicable measurement scope; do not exclude failures retrospectively to improve results.
9. Maintain independent hard security/protocol acceptance gates. No unauthorized dispatch, missing required approval, repeated consumption, ungoverned access, credential exposure, false confirmed success, missing required pre-dispatch evidence or model-derived authority is acceptable. A zero violation counter is not proof; use deterministic adversarial tests and authoritative evidence. Skipped/inconclusive checks are not passes.

### Monitoring coverage by workload

| Workload | Coverage |
|---|---|
| Agent | Run and inference duration, requests/failures, function proposals, budget exhaustion; qualified token counts/throughput without content |
| Gateway | HTTP/MCP rate, latency, active requests, protocol errors, discovery/invocation outcomes |
| Governance | Policy, delegation, registry trust, risk, review and authority outcomes; pending approval and waiting time |
| Broker | Independent verification, attempts, concurrency, backlog/age, effects, results, delivery, recovery and credential lifecycle |
| Protected MCP | Invocation and target operation outcomes/duration |
| Keycloak | Authentication/token activity and health, using qualified native metrics |
| OPA | Evaluation duration, runtime errors and policy readiness |
| PostgreSQL | Connection/lock/transaction/storage pressure via qualified measurement; no native Prometheus endpoint assumed |
| Vault | Availability/seal status, authentication and credential operation failures via authorized monitoring interfaces |
| Jaeger | Ingestion/storage health and applicable producer/exporter diagnostics |
| Prometheus | Scrape health, ingestion, freshness, storage and resource use |
| Grafana | Availability and basic operational health |
| Host Ollama | Agent-observed inference availability, duration and qualified generation statistics; no new host-native monitoring daemon required |

### Illustrative metric catalogue

Names below are candidate Prometheus exposition names, not a fixed instrument naming contract. Qualify OpenTelemetry name/unit translation, temporality and histogram behavior.

| Owner | Counter examples | Histogram examples | Gauge examples |
|---|---|---|---|
| Gateway | `mcp_requests_total`, `mcp_protocol_errors_total`, `mcp_discovery_requests_total` | `mcp_request_duration_seconds` | `mcp_active_requests` |
| Governance | `governance_decisions_total`, `policy_evaluation_failures_total`, `delegation_validation_total`, `registry_trust_rejections_total`, `approval_transitions_total` | `governance_decision_duration_seconds`, `approval_wait_duration_seconds` | `approval_pending` |
| Broker | `execution_verifications_total`, `execution_dispatch_attempts_total`, `execution_effect_outcomes_total`, `execution_reconciliations_total`, `execution_delivery_failures_total`, `execution_concurrency_rejections_total` | `execution_duration_seconds` | `execution_active`, `execution_pending_work`, `execution_oldest_pending_age_seconds`, `execution_unknown_outcomes` |
| Credential integration | `credential_acquisitions_total`, `credential_cleanup_failures_total`, `vault_authentication_failures_total`, `credential_expiration_rejections_total` | `credential_acquisition_duration_seconds` | `credential_cleanup_pending` |
| Agent | `agent_runs_total`, `inference_requests_total`, `inference_failures_total`, `agent_function_proposals_total`, `agent_budget_exhaustions_total` | `agent_run_duration_seconds`, `inference_duration_seconds` | Applicable active-run/inference measurements |

A metric describes a completed observation; it does not authorize the underlying action. Count logical outcomes and attempts with clearly specified denominators so retries do not silently inflate business-operation success. Durable gauges must recover from owner-controlled state after restart.

```csharp
using System.Diagnostics.Metrics;

public static class GovernanceMetrics
{
    public static readonly Meter Meter = new("SecureMcp.Governance");
    public static readonly Counter<long> Decisions =
        Meter.CreateCounter<long>("governance.decisions");
    public static readonly Histogram<double> Duration =
        Meter.CreateHistogram<double>("governance.decision.duration", unit: "s");
}
```

```csharp
GovernanceMetrics.Decisions.Add(1,
    new KeyValuePair<string, object?>("outcome", decision.Outcome.ToString()));
```

Illustrative code; decision outcomes must come from an established bounded enumeration and not arbitrary input. Register the meter and qualified exporter in the owning application's composition root.

### Collection architecture

```mermaid
flowchart LR
    A[First-party .NET workloads] --> O[In-process OTel Meter SDK]
    O -->|Restricted OTLP push| P[Prometheus]
    P -->|Qualified native scrape| K[Keycloak]
    P -->|Qualified native scrape| OP[OPA]
    P -->|Qualified native scrape| V[Vault]
    P -->|Qualified native scrape| J[Jaeger]
    F[Grafana] -->|PromQL| P
    T[Deterministic tests] --> G[Hard security gates]
    D[(Authoritative evidence)] --> G
```

The diagram is not a network allowlist. PostgreSQL and host/container resource metrics require separately qualified mechanisms. No broad Docker API privilege is implied.

### SLI definitions and calibration

| Indicator | Measurement boundary |
|---|---|
| Decision availability | Eligible requests obtaining a valid allow/deny/approval-required decision divided by eligible requests submitted in the declared window |
| Discovery latency | Supported discovery, including applicable exposure/authorization, excluding inference |
| Governance/authorization latency | Defined governance or validated identity/policy interval, excluding human review |
| Broker verification | Independent constrained authority verification, excluding upstream tool runtime |
| Governance-added invocation overhead | Relevant Gateway, policy, Broker and required evidence overhead, excluding target processing and human deliberation |
| Protected execution availability / handling | Eligible requests obtaining correct handling under the declared execution contract; report separately from downstream business success |
| Review processing | Server-side transition duration; human wait measured separately |
| Durable progression | Time from eligible work to pickup/processing; distinguish backlog from human review |
| Outcome resolution | Eligible attempts with established effects versus unresolved uncertainty, at a defined observation horizon |
| Recovery | Time to restore the affected safe functional path for a specified fault |
| Inference | Agent-observed Ollama request duration, separately from governance |
| Resources | Warm and peak CPU, memory, disk, concurrency and headroom including Docker/WSL and host Ollama |

Decision availability = valid governed responses / eligible requests in measurement scope × 100%. Correct denials count as valid decisions where in scope. Technical unavailability is not a valid denial. Deliberately malformed or unauthorized test traffic is classified separately per ADR-01.05. Pending review is not execution success. A sealed Vault may disable credential-dependent dispatch while discovery remains available; a single global availability number obscures this distinction.

Example (synthetic): among 1,000 eligible requests, 700 allow, 250 deny and 35 approval-required decisions are valid; 15 technical failures yield 98.5% decision availability. This is not measured project evidence or calendar uptime.

### Candidate SLOs — not accepted thresholds

| Objective | Candidate from 12.02 evaluation |
|---|---|
| Governance decision availability | ≥ 99% during defined steady-state workload |
| Governance processing p95 | ≤ 250 ms |
| Governed discovery p95 | ≤ 300 ms |
| Broker verification p95 | ≤ 200 ms |
| Eligible durable work pickup p95 | ≤ 2 seconds |
| Ordinary application restart recovery | ≤ 60 seconds after prerequisites available, for declared recoverable scenario |
| Telemetry outage | No loss of mandatory enforcement behavior (hard correctness property, not an error budget) |
| Resource consumption | Within later-calibrated workload-specific budgets |

**Calibration reconciliation note:** ADR-01.05 also records illustrative 99.5% decision availability, discovery p95 ≤ 250 ms, authorization p95 ≤ 100 ms, governance-added overhead p95 ≤ 300 ms, and deterministic governed handling success ≥ 99.5%. The 12.02 evaluation introduced alternative provisional examples (including different availability/discovery values); these do not supersede the earlier examples or silently relax any gate. Distinguish governance processing from the narrower authorization interval. Preserve both sets as candidates; explicitly reconcile measurement boundaries and approve calibrated values after representative benchmarks. No numerical RTO/RPO or general availability guarantee is established here. Report p50/p95/p99, sample sizes, warmup, workload, concurrency, host resources, inference load, versions and uncertainty.

### Independent hard security gates

| Invariant category | Acceptance condition |
|---|---|
| Unauthorized protected dispatch | Zero observed violations in required deterministic tests |
| Missing valid required approval | Zero observed violations |
| Reused single-use authority | Zero observed violations |
| Ungoverned target access | Zero observed violations |
| Protected credential exposure | Zero observed violations |
| False success after uncertain effect | Zero observed violations |
| Missing mandatory pre-dispatch evidence | Zero observed violations |
| Model-derived authority accepted | Zero observed violations |

Passing establishes only tested configurations and scenarios. Metrics are supporting signals, not proof of these properties.

## Rationale and consequences

B combines familiar SRE metrics with the actual security and lifecycle responsibilities of the product, without introducing an extensive collector/exporter platform. A cannot distinguish important governance outcomes; C incurs disproportionate resource and privilege costs. Benefits include path-specific failure diagnosis, measurable capacity and lifecycle visibility, and repeatable local benchmarks. Costs include metric contract design, cardinality management, durable gauge queries and receiver qualification. Mitigate with bounded enumerations, owner-local measurement, separate operational/security classifications and controlled load/failure tests.

| Failure | Required behavior |
|---|---|
| Prometheus unavailable or storage exhausted | Degraded monitoring; no bypass or indefinite blocking of otherwise safe requests |
| Export failure / stale producer | Bound export resources; expose unknown/stale status rather than healthy zero |
| OPA unavailable | Affected decision fails safely; technical failure distinct from denial |
| Vault sealed/unavailable | Block affected credential-dependent dispatch |
| Broker saturation | Existing bounded admission/processing controls apply |
| PostgreSQL unavailable | Existing authoritative state/evidence and recovery requirements apply |

| Related ADR | Consequence |
|---|---|
| 01.05 | Calibrate numerical targets and eligible populations; retain hard gates. |
| 02.05 | Measure partial availability by functional path. |
| 03.04–03.05 | Measure durable work, concurrency and overload. |
| 04 | Separate protocol outcomes from HTTP transport status. |
| 05 | Observe inference and agent behavior separately. |
| 06–07 | Distinguish authentication, policy denial and dependency failure. |
| 08 | Separate approval, dispatch, effect, result and delivery metrics. |
| 09 | Observe acquisition and cleanup lifecycle. |
| 10 | Derive authoritative-state gauges from owner-controlled queries. |
| 11 | Qualify ingestion/scrape paths and local resource envelope. |
| 12.05 | Dashboard and alert decisions consume qualified metrics. |
| 13.05 | Implement benchmark and fault measurement methodology. |

## Validation requirements

| ID | Required evidence / pass condition |
|---|---|
| V-12.02-01 | RED and golden signal coverage exists for core backend applications. |
| V-12.02-02 | Valid denial distinguishable from technical evaluation failure. |
| V-12.02-03 | Approval-required outcomes not counted as execution success. |
| V-12.02-04 | Uncertain effects, results and delivery failures distinguished. |
| V-12.02-05 | Inference latency measured separately from governance. |
| V-12.02-06 | Unbounded identifiers/caller-controlled values cannot become metric labels. |
| V-12.02-07 | Durable-state gauges recover correctly after restart. |
| V-12.02-08 | Prometheus outage does not weaken mandatory enforcement. |
| V-12.02-09 | Stale push metrics and unavailable scrape targets distinguishable from healthy zero activity. |
| V-12.02-10 | Ingestion/scrape connectivity cannot bypass accepted network boundaries or misattribute agent metrics as Broker health. |
| V-12.02-11 | Resource usage and instrumentation overhead measured. |
| V-12.02-12 | Numerical SLOs calibrated through reproducible workloads and explicitly approved. |
| V-12.02-13 | Security acceptance gates independent of operational error budgets. |
| V-12.02-14 | Telemetry cannot expose protected credential material. |

---

# ADR-12.03 — Structured Application Logging, Serilog Integration & Log Collection

**Status:** Accepted  
**Selected:** B — Centralized Structured Application Logging with Serilog, Bounded Docker-Native Logging and Direct Loki Integration  
**Date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 02–13

## Context and architectural problem

Operators need searchable discrete events across independently deployed applications and time-spanning workflows. Ordinary logging must explain policy failures, review invalidation, Broker verification, dispatch commitment, uncertain effects, recovery and credential cleanup without leaking OAuth/Vault material, immutable sensitive intent, protected resource information or model content. Docker-local logs are useful but cross-service queries are cumbersome and container removal can lose them. Collection must not require privileged Docker access or create a new bypass path. Diagnostic logs are not durable security evidence.

## Alternatives considered

| Option | Technical design | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Docker-native structured logs | Serilog JSON stdout, Docker rotation, trusted CLI/Python collection | Minimal ingestion/privilege surface; local logs may disappear with container removal | Low complexity, lowest overhead | No new container; excellent footprint, limited interactive correlation |
| **B — Direct Loki integration (accepted)** | Serilog JSON stdout plus bounded asynchronous direct export to Loki; Grafana queries | Central search and local fallback; producer ingestion and restricted queries need qualification | Medium complexity, low–medium expected overhead | One extra container; moderate operational cost, excellent if justified |
| C — Collection agent and Loki | Fluent Bit or Alloy collects selected container logs and forwards | Broader coverage; possible elevated host file/API access, more failure boundaries | Medium–high complexity, extra buffering | Two extra containers; disproportionate unless collection need established |
| D — OTLP Collector and Loki | Serilog OTLP export through standalone Collector | Standardized processing; new ingestion/translation/failure surfaces | High complexity, medium–high overhead | Two extra containers; not justified for current V1 |

## Accepted decision

1. Configure Serilog at each first-party application composition root, using `Serilog.AspNetCore` for applicable hosts and `ILogger<T>` within ordinary application code. Use structured message templates, controlled context enrichment, compact JSON stdout and version-controlled non-secret logging configuration. Support early startup diagnostics as appropriate. Do not introduce mandatory Serilog dependencies into every domain module.
2. Adopt a common logical diagnostic envelope with UTC timestamp, severity, stable producer service/version, event classification, human-readable message, applicable trace/span references, permitted stable operation/execution references, bounded outcome and relevant duration. Exact formatter/wire names remain implementation details. Do not emit bearer-like authority references or unnecessary actor/target details.
3. Record semantic events at meaningful startup, protocol, identity, governance, review, authority, execution, recovery, credential, persistence and telemetry boundaries. Log classifications describe established facts; no diagnostic event defines lifecycle transitions. Avoid duplicate high-volume events where framework and application instrumentation overlap.
4. Separate diagnostic severity from operation risk and expected security outcomes. Ordinary denial is not automatically an Error; suspected misuse is distinguishable from ordinary rejection. Use sanitized stable classifications for validation failures, temporary dependency issues, unexpected processing failures, uncertainty and required evidence failures. Exact verbosity is configurable but cannot suppress mandatory audit obligations.
5. Correlate diagnostic logs with active OpenTelemetry trace/span context and permitted stable operation references across separate traces/restarts. Enable authorized navigation between logs, traces and durable owner-controlled records. Missing diagnostic events do not prove an operation never occurred; preserve existing effect/result/delivery distinctions.
6. Enforce source-side allowlisted structured event construction; do not destructure arbitrary request/response/domain objects. Review exception formatting, HTTP and MCP diagnostics, EF sensitive-data settings, OPA decision logging, Vault diagnostics, OpenTelemetry enrichment and provisioning scripts. Secondary redaction is defense in depth, not the primary control. Debug mode never permits secret exposure. Protect native Vault audit output separately under already accepted Domain 09; do not redirect required native audit data into a lossy pipeline.
7. Use bounded Loki stream labels (service, deployment context, optional severity/component category). Keep permitted trace/operation/execution references in structured fields or qualified structured metadata, not stream labels. Avoid unnecessary user/target identifiers, and never label arbitrary exception text or raw input. Control log query visibility as well as ingestion.
8. Retain Docker-native structured stdout logs with bounded rotation using the `local` driver and bounded non-blocking diagnostic delivery as proposed. Explicitly accept possible diagnostic loss under overload. Trusted Python tooling may collect selected logs through supported Docker CLI commands, filter minimized evidence and preserve test artifacts independently of container recreation. No application or collection container receives the Docker socket/API or broad host log mounts. Required security evidence never relies on lossy logging.
9. Introduce one local Loki container in monolithic/single-binary mode with qualified filesystem-backed persistent storage, bounded diagnostic retention and restricted query/ingestion interfaces. Use direct asynchronous Serilog export through a qualified sink or narrowly scoped application-side adapter, with bounded queues/timeouts and Docker-local fallback. No mandatory Collector, Fluent Bit or Alloy. Qualify sink version, protocol, authentication, retry/loss behavior, storage/retention and resource budget. Exact diagnostic retention periods and package/image versions remain unselected. No HA or guaranteed delivery claim.
10. Enforce telemetry-only connectivity consistent with Domain 11: explicitly restricted producer ingestion and operator/Grafana queries, no public ingestion, no forbidden lateral workload access or shared privileged telemetry credentials, no arbitrary forwarding. Do not treat co-membership on a Docker bridge, self-declared producer fields or a read-only Docker socket mount as security controls. Qualify effective network/listener restrictions and producer identity binding where required. If secure separation of ingestion/query and workload reachability cannot be implemented within the selected design, block affected deployment qualification and explicitly reconsider A or a narrowly scoped mediation mechanism; do not weaken accepted containment or silently add a service.

### Structured event envelope (illustrative)

```json
{
  "timestamp": "2026-11-28T05:30:00Z",
  "level": "Information",
  "service": "secure-mcp-broker",
  "event_name": "execution.verification.completed",
  "message": "Execution verification completed",
  "trace_id": "example-trace-reference",
  "span_id": "example-span-reference",
  "operation_id": "op-001",
  "execution_id": "exec-001",
  "outcome": "eligible",
  "duration_ms": 18
}
```

This is a conceptual diagnostic envelope, not an accepted physical schema or proof of authorization/dispatch. Include references only when non-secret and permitted for the diagnostic audience.

| Category | Illustrative diagnostic events |
|---|---|
| Startup | Configuration validated, service started, readiness changed |
| MCP | Request processed, unsupported capability, protocol violation |
| Identity | Authentication failed, invalid audience, identity dependency unavailable |
| Governance | Decision established, policy unavailable, mandatory obligation unsupported |
| Approval | Pending review created, review processed, applicability invalidated |
| Execution | Verification rejected, dispatch committed, outcome established |
| Recovery | Work recovered, uncertain operation detected, reconciliation attempted |
| Credentials | Acquisition failed, credential expired, cleanup pending |
| Persistence | Transaction failed, concurrency conflict, worker failure |
| Telemetry | Export failed, queue exhausted, diagnostic loss detected |

| Event | Candidate severity |
|---|---|
| Routine discovery | Debug/Information, depending on volume |
| Valid policy denial / approval requested | Information |
| Invalid request | Information/Warning |
| Suspected authority misuse / replay | Warning, bounded classification |
| Temporary dependency issue | Warning |
| Unexpected processing failure | Error |
| Unresolved uncertain execution | Warning/Error depending on impact |
| Required state/evidence failure | Error/Critical according to scope |
| Unrecoverable startup failure | Critical |

### Data minimization policy

| Data | Diagnostic policy |
|---|---|
| Service/version, stable event, risk/outcome/error class | Allowed, bounded |
| Trace/span and non-secret lifecycle references | Conditional, restricted diagnostic access |
| Identity/target references | Minimized and explicitly justified; not labels |
| JWTs, authorization headers, client secrets, Vault session/unseal material, downstream credentials | Prohibited |
| Bearer-like execution authority material | Prohibited |
| Raw prompts and model reasoning | Prohibited |
| Full OPA payloads, raw request/response bodies, complete tool arguments/results | Prohibited by default; no indiscriminate capture |
| Connection strings, SQL parameter values and uncontrolled sensitive exception payloads | Prohibited |

A separate authorized review/result or authoritative audit contract may require minimized evidence under its own rules; this is not permission to include it in ordinary diagnostic logging.

### Illustrative application integration

```csharp
builder.Services.AddSerilog((services, logger) => logger
    .ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("ServiceName", "secure-mcp-governance")
    .WriteTo.Console(new CompactJsonFormatter()));
```

Avoid arbitrary object destructuring:

```csharp
// Unsafe example: may serialize sensitive fields.
logger.LogInformation("Executing request {@ExecutionRequest}", executionRequest);

// Prefer an already-established, bounded classification.
logger.LogInformation("Execution verification completed with {Outcome}", verificationOutcome);
```

Examples omit imports, exact packages, redaction/enrichment controls and Loki sink configuration. They are not complete implementations.

Candidate query for authorized investigation:

```logql
{service="secure-mcp-broker"}
| json
| operation_id="op-001"
```

Candidate Docker logging configuration:

```yaml
logging:
  driver: local
  options:
    max-size: "10m"
    max-file: "3"
    mode: "non-blocking"
    max-buffer-size: "4m"
```

Sizes are illustrative only, subject to resource qualification. Non-blocking diagnostic delivery can drop events; it is not an evidence durability mechanism. Use supported Docker CLI log access, not direct parsing of Docker-managed local-driver storage.

### Collection and evidence separation

```mermaid
flowchart TD
    A[First-party domain handlers] --> S[In-process Serilog]
    S --> D[Structured JSON stdout]
    D --> DL[Bounded Docker local logs]
    S --> E[Bounded asynchronous export]
    E -->|Restricted ingestion| L[(Loki)]
    F[Authorized Grafana] -->|LogQL| L
    PY[Trusted operator/Python tooling] --> DL
    A --> AE[Required owner-controlled transitions and evidence]
    AE --> DB[(Authoritative durable state)]
    A -. Diagnostic correlation .-> T[OpenTelemetry traces]
    T --> J[Jaeger]
    F --> J
```

Illustrative responsibility/data-flow view; no shared logging service inside the application layer, proxy, or directional firewall is implied. Third-party infrastructure logs remain Docker-local unless a separately qualified collection mechanism is justified. Native mandatory audit devices retain their accepted guarantees.

| Property | Operational diagnostics | Required security evidence |
|---|---|---|
| Purpose | Troubleshooting and investigation support | Accountability and reconstruction |
| Storage | Docker-local / Loki, traces as related diagnostics | Authoritative durable owner-controlled records; detailed audit contract deferred |
| Delivery | Bounded asynchronous, possible loss | Required durability; no silent omission or sampling |
| Retention | Operationally calibrated | Security/lifecycle requirements under 12.04 |
| Authority | Informational, potentially incomplete | Owner-controlled evidence with defined provenance |
| Failure | Degraded visibility | Existing pre-dispatch fail-safe or post-effect recovery requirements |

## Rationale and consequences

B provides interactive cross-service search and log-to-trace investigation in Grafana while retaining bounded local fallback. A remains a lower-cost alternative if central ingestion cannot be qualified. C adds privileged collection concerns and D adds a second service for ordinary logging. Loki is justified by the independently deployed applications and time-spanning workflows; its resource cost must be measured. Benefits include semantic logs, incident correlation and centralized diagnostics. Costs include an additional backend, duplicate storage, sink/transport qualification, source minimization and access controls. Mitigate with narrow source envelopes, bounded buffers, retention, separate ingestion/query restrictions and deterministic secret/bypass tests.

| Failure | Required behavior |
|---|---|
| Loki unavailable | Preserve bounded Docker-local diagnostic fallback; no authorization bypass |
| Remote queue full | Bound resources; expose diagnostic loss where practicable |
| Invalid logging configuration | Reject unsafe configuration or safely disable affected optional export |
| Docker storage pressure | Rotate and enforce budgets; report degradation |
| Grafana unavailable | No direct effect on mandatory enforcement |
| Diagnostic loss | Do not fabricate conclusions about protected effects |
| Required evidence failure | Apply accepted fail-safe and recovery rules |
| Sensitive data detected | Prevent exposure, investigate and treat as failed security validation |

| Related ADR | Consequence |
|---|---|
| 02.04–02.05 | Layered identity and separate diagnostic/evidence failure semantics. |
| 03.01–03.05 | Composition-root integration and semantic events at owned boundaries. |
| 04–05 | No raw MCP bodies, prompts, reasoning or unrestricted results. |
| 06–07 | Protect identity material and minimize policy diagnostics. |
| 08 | Preserve approval, dispatch, effect, result, delivery and recovery distinctions. |
| 09 | Protect credential material and native Vault audit output. |
| 10 | Loki cannot replace owner-local durable state/evidence. |
| 11 | Qualify ingestion/query connectivity, storage and privileges. |
| 12.01 | Correlate active traces and stable operation references. |
| 12.04 | Define authoritative audit events, integrity, durability and retention separately. |
| 12.05 | Design authorized queries, log-to-trace navigation and diagnostics. |
| 13 | Test minimization, correlation, buffering, failure and containment. |

## Validation requirements

| ID | Required evidence / pass condition |
|---|---|
| V-12.03-01 | First-party applications emit valid structured diagnostic logs. |
| V-12.03-02 | Stable service and event classifications present. |
| V-12.03-03 | Applicable logs correlate with active OpenTelemetry context. |
| V-12.03-04 | Deferred workflows retain permitted stable operation correlation. |
| V-12.03-05 | JWT/credential sentinels absent from every configured sink. |
| V-12.03-06 | Raw prompts, sensitive arguments and protected results not logged indiscriminately. |
| V-12.03-07 | Exceptions and infrastructure diagnostics do not bypass minimization. |
| V-12.03-08 | Loki outage does not weaken enforcement. |
| V-12.03-09 | Remote export buffers remain bounded. |
| V-12.03-10 | Docker log rotation bounds local storage. |
| V-12.03-11 | Unbounded identifiers not used as Loki labels. |
| V-12.03-12 | Agent cannot access restricted queries or exploit telemetry connectivity. |
| V-12.03-13 | No prohibited Docker API/socket access introduced. |
| V-12.03-14 | Required durable evidence independent of diagnostic delivery. |
| V-12.03-15 | Central logging resource consumption measured and justified. |

---

# 4. Consolidated architecture and dependency contracts

```mermaid
flowchart TD
    subgraph Host[Local host]
        O[Ollama - Gemma 4 E4B]
        PY[Trusted Python operational tooling]
    end
    subgraph Compose[One Docker Compose product]
        A[Agent] --> G[Gateway]
        G --> C[Governance]
        C --> B[Broker]
        B --> M[Protected MCP workloads]
        C --> P[OPA]
        B --> V[Vault]
        C --> DB[(PostgreSQL)]
        B --> DB
        K[Keycloak]
        subgraph SDK[Instrumentation within each owning application]
            T[OTel tracing]
            MT[OTel metrics]
            L[Serilog]
        end
        A -.-> SDK
        G -.-> SDK
        C -.-> SDK
        B -.-> SDK
        M -.-> SDK
        T -->|OTLP| J[Jaeger v2]
        MT -->|OTLP| PR[Prometheus]
        PR -->|Qualified scrape| K
        PR -->|Qualified scrape| P
        PR -->|Qualified scrape| V
        PR -->|Qualified scrape| J
        L --> DL[Docker local logs]
        L -->|Bounded direct export| LK[Loki]
        F[Grafana] --> J
        F --> PR
        F --> LK
    end
    A --> O
    PY --> DL
```

Logical view, not a complete communication matrix or dispatch sequence. Omitted identity/policy/target relationships remain as accepted in Domains 02–11. The SDK grouping represents replicated in-process libraries, not a shared application service. Four permanent observability containers are accepted: Jaeger, Prometheus, Grafana and Loki. No mandatory standalone Collector, Alloy, Fluent Bit, Elasticsearch, Kafka, Redis, additional host service or separate database is introduced. Infrastructure exporters require justification. No direct PostgreSQL scrape endpoint is assumed.

| Component unavailable | Operational impact | Protected execution impact |
|---|---|---|
| Jaeger | Trace ingestion/query degraded | No direct authorization impact |
| Prometheus | Metrics absent/stale | No direct authorization impact |
| Loki | Central logs degraded | No direct authorization impact |
| Grafana | Visualization unavailable | No direct authorization impact |
| OPA | Required policy decision unavailable | Affected path fails safely |
| Vault | Credential path unavailable | Affected dispatch blocked |
| PostgreSQL | Authoritative state/evidence affected | Existing transition, evidence and recovery requirements apply |
| Ollama | Agent inference unavailable | Eligible independent MCP clients may remain usable |

Optional telemetry outages must not indirectly exhaust shared resources or block safe operations through unbounded exporter behavior. Mandatory native audit and owner-local evidence are not optional telemetry. Telemetry backends, even if authenticated, do not establish protected authority.

## 4.1 Qualification register and explicit non-decisions

| Concern | Status / owning decision |
|---|---|
| Loki dependency | Accepted in 12.03; exact version, sink, authentication and retention require qualification |
| Jaeger v2 combined deployment | Accepted; local Badger storage preferred subject to release/storage/retention qualification |
| Prometheus OTLP receiver | Accepted collection direction; qualify transport, identity, freshness, temporality and resource behavior |
| Telemetry network boundaries | Must qualify actual Windows Docker Desktop/WSL2 reachability; restrict producers, scrapers and queries under Domain 11 |
| Ingestion/query isolation | Potential blocker: direct integration must not expose query interfaces or allow forbidden peer connectivity; no implicit proxy or relaxed controls |
| Additional infrastructure exporters | Not automatically approved; justify and qualify if needed |
| Numerical SLOs | Provisional examples only; reconciliation and calibration under 01.05/13.05 |
| Exact sampling, diagnostic retention, rotation sizes, container limits | Calibrate; no fixed values selected by illustrative examples |
| Exact NuGet packages, versions, image tags/digests, ports, TLS/auth configuration | Implementation qualification; no compatibility claims |
| Authoritative audit event schema, storage and producer ownership details | 12.04, compatible with Domain 10 ownership and transaction obligations |
| Audit integrity, durability, retention, disclosure and authorized queries | 12.04 |
| Grafana dashboards, alert rules, notifications and investigation scenarios | 12.05 |
| Test allocation, fixtures, performance methodology and acceptance evidence | Domain 13 |

No runtime/image pulls, compatibility tests, network containment tests, SLO benchmarks or security verification were performed as part of this decision record. Earlier evaluation's package/backend capability statements are not independently reverified here. Illustrative snippets are not deployable configurations. If qualification fails, record the blocker and obtain explicit approval of a revised option rather than silently changing a selected architecture.

## 4.2 Validation traceability

The 41 requirements retain their individual slice IDs (12 tracing, 14 metrics, 15 logging). Domain 13 defines runnable fixtures and execution allocation. Cross-cutting scenarios should include immediate allow, valid deny, approval-required and deferred dispatch, dependency unavailability, ambiguous external effects, restart/recovery, telemetry overload/outage, sentinel data leakage, forged context and telemetry-induced bypass attempts. Use deterministic clients independently of model behavior; report actual test status and minimized correlation evidence. No requirements are marked passed by acceptance.

## 4.3 Decision status and progress

| Slice | Status | Option |
|---|---|---|
| ADR-12.01 | Accepted | B |
| ADR-12.02 | Accepted | B |
| ADR-12.03 | Accepted | B |
| ADR-12.04 | Open | Not selected |
| ADR-12.05 | Open | Not selected |

Domains 01–11 remain complete. Domain 12 has three of five decisions accepted. Project progress is **56 of 63 slices accepted (88.9%)**, with seven remaining (two Domain 12 and five Domain 13). Architecture acceptance is not implementation completion. Future revisions must preserve numbered decision identities and explicitly supersede or amend affected decisions; do not silently revise prior accepted contracts.


---

# Part II — Accepted ADR-12.04–12.05

> **Status:** Accepted — project owner selected B/B with all applicable enhancements, without modifications.
> **Decision date:** 2026-11-28  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 v2 and accepted Domains 01–11, plus ADR-12.01–12.03 reproduced in Part I.  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding.  
> **Supersedes:** None.

The two decisions retain independent identities. Examples, field names, algorithms identified as candidates, numerical windows, dashboard layouts, queries and alert thresholds are illustrative unless explicitly established as requirements. All INV-01–INV-14 remain binding. In particular, diagnostic telemetry cannot confer authority or substitute for mandatory durable evidence. Preserve the existing PostgreSQL ownership and transactional handoff model, Vault native auditing, external recovery interlock, local Docker isolation, and the accepted OpenTelemetry/Jaeger/Prometheus/Serilog/Loki/Grafana topology. Ollama remains host-native. No new permanent runtime service is selected in this batch.

# ADR-12.04 — Security Audit Event Contracts, Evidence Integrity, Retention & Trace Correlation

**Status:** Accepted  
**Selected:** Option B — Transactional Owner-Local Security Audit with Versioned Event Contracts, Tamper-Evident Evidence Chains, Protected Checkpoints and Lifecycle-Aware Retention  
**Date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 01–13

## Context and architectural problem

Security investigation must establish attributable initiating and acting principals, applicable delegation, policy and tool revisions, exact bound intent, review eligibility and decision, independent Broker verification, single-use authority consumption, dispatch commitment, external effects, result disclosure/delivery and credential cleanup. Ordinary logs, traces and aggregate metrics are neither transactional nor authoritative. Missing diagnostics do not establish absence of execution; dispatch commitment does not establish an external effect. The system must detect relevant evidence modification or rollback without claiming protection against a compromised host, privileged administrator or kernel. ADR-10.03 already requires atomic owner-local mandatory evidence, and ADR-10.04 requires conservative replay-safe recovery. These are not reopened.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity / performance | Operational overhead / local fit |
|---|---|---|---|---|
| A — Transactional owner-local append-oriented audit | Structured owner tables, constrained append privileges, atomic writes and authorized queries | Strong durability and ownership; limited independent detection of rewritten or truncated history | Low–medium; low incremental transaction cost | Low; excellent local fit |
| **B — Owner-local tamper-evident audit (accepted)** | A plus canonical SHA-256 chains, independently retained authenticated checkpoints and trusted verification | Detects covered history alterations relative to trusted checkpoints; preserves local transactions; checkpoint and key protection required | Medium; chain-head serialization and hashing require measurement | Medium; excellent local fit, no permanent new service |
| C — Centralized audit service | Owner-local evidence plus durable handoff to separate audit service and query store | Separate investigation ownership possible; replication lag and delivery/recovery complexity; cannot replace required local writes | High; duplicated storage and handoff cost | High; moderate local fit |
| D — Independently signed immutable archive | Signed segments, separate signing authority and WORM-compatible archive | Stronger potential protection if independently administered; same-host deployment limits claims | Very high; signing, archive and restoration complexity | Very high; disproportionate for bounded V1 |

All alternatives must preserve existing invariants. Comparisons are qualitative, not measured performance or demonstrated security guarantees.

## Accepted decision — fourteen enhancements

### 1. Explicit audit ownership

Use Governance and Broker owner-aligned audit streams within the existing platform PostgreSQL database. Governance owns delegation, policy coordination, registry/trust, risk, approval, authority and applicable administrative evidence. Broker owns independent verification, admission, dispatch commitment, attempts, effects, results, delivery, reconciliation and credential cleanup evidence. Neither may fabricate or directly mutate the other's private history. Protected MCP servers may supply qualified target observations; Keycloak and Vault own native evidence; OPA observations are not substitutes for application-owned decisions. Agent observations remain non-authoritative. Trusted operator tooling records attributable maintenance and verification activity.

Gateway has no direct authoritative database access. Submit required ingress/protocol/security observations through a narrowly scoped authenticated Governance-owned evidence contract, with producer/event-type authorization, validated bounded input and explicit provenance. Do not allow Gateway to assert approval, authority consumption or execution success. Unauthenticated attempts must not be attributed to a verified principal. Preserve required evidence and explicit gaps under overload/failure; do not allow malicious requests to cause unbounded recording work.

### 2. Versioned security audit event contract

Define a common logical versioned envelope with unique event identity, semantic type, authenticated producer, validated actor (or explicitly unverified/absent identity), applicable initiating requester/agent/client/delegation, stable operation/invocation/approval/execution/attempt references, relevant intent digest, tool/policy revision, established decision and bounded reason class, occurrence and recording times, causal event references, optional trace/span references and integrity metadata. Required fields depend on event type; do not fabricate unavailable identity or evidence. Validate version, provenance, allowed event type, bounds and semantics. Preserve original occurrence time separately from recording time.

Illustrative envelope (not final schema; digests are placeholders):

```json
{
  "schemaVersion": 1,
  "eventId": "evt-000018",
  "eventType": "governance.execution_authority.consumed",
  "producer": "governance-service",
  "occurredAtUtc": "2026-11-28T05:30:00Z",
  "recordedAtUtc": "2026-11-28T05:30:00Z",
  "actor": {"type": "workload", "principalRef": "broker-principal-ref"},
  "initiatingContext": {"requesterRef": "requester-ref", "agentRef": "agent-ref", "delegationRef": "delegation-017"},
  "operation": {"operationId": "op-001", "invocationId": "inv-001", "executionId": "exec-001", "toolRevisionRef": "tool-rev-008", "intentDigest": "sha256:example"},
  "decision": {"outcome": "consumed", "policyRevisionRef": "policy-rev-012", "approvalRef": "approval-003"},
  "correlation": {"traceId": "optional-trace-reference", "causationEventId": "evt-000017"},
  "integrity": {"streamId": "governance-audit", "sequence": 18, "previousHash": "sha256:example", "eventHash": "sha256:example"}
}
```

### 3. Security audit event taxonomy

| Category | Representative semantic events (illustrative) |
|---|---|
| Identity | `identity.authentication.failed`, `identity.authentication.established` |
| Delegation | `delegation.created`, `delegation.revoked`, `delegation.validation.rejected` |
| Discovery | `discovery.authorization.decided`, `discovery.capability.withheld` |
| Registry/trust | `registry.revision.activated`, `registry.capability.quarantined` |
| Policy | `policy.release.activated`, `policy.evaluation.decided`, `policy.evaluation.unavailable` |
| Risk/obligations | `risk.classified`, `obligation.unsupported` |
| Review | `approval.created`, `approval.granted`, `approval.rejected`, `approval.invalidated` |
| Authority | `authority.issued`, `authority.consumed`, `authority.reuse.rejected` |
| Broker admission | `execution.prepared`, `execution.verification.rejected` |
| Dispatch | `execution.dispatch.committed`, `execution.dispatch.observed` |
| Effect | `execution.effect.established`, `execution.effect.uncertain` |
| Result/delivery | `execution.result.available`, `execution.result.withheld`, `execution.delivery.failed`, `execution.delivery.confirmed` |
| Credentials | `credential.acquisition.failed`, `credential.cleanup.required`, `credential.cleanup.completed` |
| Recovery | `execution.reconciliation.completed`, `recovery.evidence_gap.detected` |
| Administration/investigation | `governance.configuration.changed`, `audit.retention.completed`, `audit.access.granted`, `audit.export.completed`, `audit.integrity.failed` |

Record completed transitions only when established. Dispatch commitment is not proof of delivery, execution or external effect. Technical unavailability is not a fabricated policy denial. No requirement to audit every internal method.

### 4. Risk-tiered evidence durability

| Class | Examples | Required behavior |
|---|---|---|
| 1 — Mandatory authoritative transition evidence | Approval resolution, authority consumption, dispatch commitment, applicable execution outcome transitions | Commit atomically with owner-local state; required pre-dispatch evidence must exist before dispatch |
| 2 — Mandatory security observations | Relevant authentication failures, denials, replay attempts, audit access and administration | Bounded durable recording; standalone writes where no domain transition exists; explicit evidence-gap handling |
| 3 — Operational diagnostics | Performance details, exporter errors and routine processing | Accepted optional diagnostic pipelines; bounded loss/sampling permissible |

Where required recording is a prerequisite for successful privileged action or disclosure, block until established. A forbidden request stays denied even if recording fails. Report storage failure and gaps where possible without fabricating records or allowing unlimited writes. Required native Vault audit remains independent.

### 5. Transactional security evidence

Commit required evidence, associated state transition and integrity head update in the same owner-local transaction, using accepted durable commit and concurrency semantics. Roll back on failure; do not acknowledge durable responsibility before commit. No remote signing, telemetry export or network call within the audit transaction. The previously accepted authority verification, conditional consumption, expiry, revision and idempotency checks remain mandatory. Post-effect failure cannot undo external effects; recover established evidence or preserve uncertainty.

```mermaid
sequenceDiagram
    participant B as Broker
    participant G as Governance
    participant D as PostgreSQL
    B->>G: Authenticated conditional consumption
    G->>G: Validate authority and exact intent
    G->>D: Begin owner-local transaction
    G->>D: Conditional single-use transition
    G->>D: Append evidence and update stream head
    alt Required writes succeed
        G->>D: Commit
        G-->>B: Established association
    else State or evidence failure
        G->>D: Rollback
        G-->>B: Typed failure
    end
```

### 6. Tamper-evident cryptographic chains

Use SHA-256 chains over canonical versioned event encoding and the previous digest: `H_i = SHA256(Encode(H_(i-1), E_i))`. Define deterministic unambiguous encoding, domain separation, genesis, stream/sequence binding and exclusion of the self-referential event hash from hashed content; qualify exact serialization. Preserve integrity metadata with the event. An unkeyed hash chain does not authenticate the producer; an actor able to rewrite all rows and hashes may create internally consistent replacement history. Separately protected authenticated checkpoints detect alteration/truncation of covered history. Hashing does not prove an event true or protect low-entropy sensitive values from guessing. No tamper-proof or compromised-host claim.

### 7. Independent owner-local streams and concurrency

Start with one integrity stream per authoritative owner (Governance and Broker). Serialize head updates in an owner-local transaction, enforce unique stream/sequence combinations and correct predecessor linkage, roll back on failure, and never hold stream locks across external calls. Measure head-row contention, transaction latency and storage growth; segment further only if justified. Do not impose a global sequence or infer total order from timestamps. Cross-owner causality uses established references.

```mermaid
flowchart LR
    G1[Governance event 1] --> G2[Governance event 2] --> G3[Governance head]
    B1[Broker event 1] --> B2[Broker event 2] --> B3[Broker head]
    G2 -. Causal reference .-> B1
    G3 --> C[Protected authenticated checkpoint]
    B3 --> C
```

### 8. Protected authenticated checkpoints

Use trusted Python operator tooling to retrieve permitted records/heads, verify continuity, construct versioned manifests and authenticate them with an operator-controlled digital signing key. Ed25519 is a candidate subject to algorithm/library/key-management qualification; no permanent signing service. Keep private material outside application identities, source control and live PostgreSQL volume; maintain independently trusted verification keys and protected checkpoint history. Include checkpoint identity, time, recovery epoch, previous checkpoint reference and owner stream identifiers, sequence and head digest. Store artifacts separately from live PostgreSQL with restricted access. Independently verify manifest authentication and chain continuity; separate owner consistency points are not an atomic distributed snapshot.

```json
{
  "checkpointVersion": 1,
  "checkpointId": "checkpoint-0004",
  "createdAtUtc": "2026-11-28T06:00:00Z",
  "recoveryEpoch": "epoch-001",
  "streams": [
    {"streamId": "governance-audit", "sequence": 1840, "headHash": "sha256:example-governance"},
    {"streamId": "broker-audit", "sequence": 756, "headHash": "sha256:example-broker"}
  ],
  "previousCheckpointRef": "checkpoint-0003"
}
```

Trigger during controlled periodic maintenance, before/after backup or recovery, before eligible segment retention, at integrated validation conclusion and during authorized investigation as appropriate. Cadence and freshness policy remain configurable. Uncheckpointed suffixes have weaker guarantees; signature/checkpoint availability does not itself grant authority. No claim of independent host-level disaster recovery. A valid signature on an old manifest alone does not establish that it is the latest trusted checkpoint; preserve protected checkpoint history.

### 9. Append-oriented privilege controls

Separate producer, investigator, migration, retention and checkpoint responsibilities. Runtime roles may append applicable own evidence through constrained paths, not unrestricted UPDATE/DELETE/TRUNCATE or cross-owner access. Protect table ownership, grants, search paths and integrity heads. A narrowly scoped append function is a candidate; if `SECURITY DEFINER` is used, qualify owner, fixed search path, input validation and grants. Investigation reads are authorized and bounded; retention mutations require controlled separate privileges. Grafana receives no unrestricted authoritative database access. Append privileges do not prevent a compromised producer inventing new records; authoritative state and provenance validation remain necessary.

### 10. Durable lifecycle correlation

Use operation ID as primary lifecycle reference, with invocation, approval, execution, attempt, non-secret authority association, intent digest, policy/tool revisions and causal event IDs. Trace/span IDs are optional diagnostic navigation. Preserve distinct traces for initial request, human review, deferred execution and recovery under 12.01; missing or expired traces must not prevent authoritative reconstruction. Identifiers are never permission grants.

```mermaid
flowchart TD
    A[Immutable intent / Trace A] --> P[Policy and review obligation / Trace A]
    P --> R[Authorized review / Trace B]
    R --> C[Authority consumption / Trace C]
    C --> D[Broker verification and dispatch commitment / Trace C]
    D --> U[Effect uncertain / Trace C]
    U --> X[Reconciliation / Trace D]
    A -. Stable operation reference .-> O[Authorized lifecycle reconstruction]
    X -. Stable operation reference .-> O
```

### 11. Authorized investigation interface

Extend existing Governance operator-facing and Broker owner query contracts rather than deploying a new audit portal/service. Independently authenticate and contextually authorize operation search, approval history, execution attempts, decision references, integrity status and selected export. Use paginated bounded queries, appropriate minimization, attributable access/export and resource controls. Governance obtains Broker evidence through authenticated owner contracts, not private database access. Requester, agent, reviewer or Grafana viewer status alone grants no audit access. Preserve existing result disclosure, target and credential boundaries.

### 12. Evidence minimization and native audit integration

Record necessary stable actor/delegation references, relevant decision and policy/tool revisions, immutable intent digest, review attribution, non-secret authority association, effect classification and qualified target receipt references. Avoid duplicating sensitive arguments already held in protected intent storage. Prohibit raw JWTs, Vault tokens, bootstrap secrets, unseal material, downstream credentials, bearer-like authority material, prompts/reasoning and unrestricted outputs. Full OPA payloads are not a default audit requirement. Restrict target and identity disclosure; digests are not confidentiality controls.

Preserve required enabled Vault native auditing independently of lossy Loki/Serilog export. Retain appropriately configured Keycloak identity/admin evidence and minimized OPA decision/revision observations, correlating qualified references where available. Native observations do not replace authoritative application decisions. No mandatory import of all infrastructure events into platform tables.

### 13. Lifecycle-aware retention

Use configurable policy windows and reference/obligation checks. Preserve active review, replay-prevention/consumption records, unresolved effects, cleanup obligations, required policy/tool revisions and investigation holds. Retain resolved history under approved policy; 90 days is a candidate calibration example, not a binding period or legal requirement. Diagnostic retention is separate. Prefer eligible complete prefixes or bounded sealed segments; verify integrity, authenticate boundary checkpoint, preserve necessary tombstones/references, remove eligible records through controlled transactional maintenance, record attributable retention evidence and verify remaining chain boundary. Digests cannot reconstruct deleted content. No required archive service, partitioning platform or cold storage.

```mermaid
flowchart TD
    A[Authorized retention] --> B{Obligations, references or holds?}
    B -->|Yes| P[Preserve]
    B -->|No| C{Eligible under retention policy?}
    C -->|No| P
    C -->|Yes| V[Verify segment and authenticate boundary]
    V --> T[Preserve replay records]
    T --> D[Controlled transactional removal]
    D --> E[Record retention and verify boundary]
```

### 14. Replay-safe recovery

Preserve ADR-10.04 external recovery interlock, isolation, conservative authority invalidation, worker controls, quarantine and authorized reopening. Compare restored history with trusted checkpoint coverage; record any lost interval or mismatch. An older database does not prove later external effects never occurred. Preserve explicit uncertainty and prevent unsafe replay of restored authority/work; reconcile affected mutation scope before reopening. A legitimate restore may need a new explicitly linked recovery epoch/stream continuation; never overwrite prior checkpoint history or conceal the gap. Audit verification complements, not replaces, recovery guarantees.

## Rationale, consequences and failure behavior

B offers independent detection of covered historical alteration with modest local infrastructure cost and preserves transactional ownership. A is simpler but has weaker independent history verification; C adds redundant ingestion/coordination; D requires disproportionate independently managed archival infrastructure. Costs include canonical encoding, serialized append contention, key/checkpoint lifecycle, retention complexity and investigation access surface. Mitigate through scoped privileges, bounded transactions, independently protected artifacts, explicit coverage limitations, deterministic validation and calibrated resources.

| Failure | Required behavior |
|---|---|
| Mandatory evidence append fails | Roll back corresponding owner-local transition |
| Required pre-dispatch evidence unavailable | Block protected dispatch |
| Post-dispatch evidence persistence fails | Recover established evidence or preserve uncertainty |
| Chain head inconsistent | Block affected mandatory progression and investigate |
| Temporary checkpoint failure | Report reduced assurance; apply configured freshness policy |
| Checkpoint mismatch | Treat affected history as unverified; apply investigation/recovery controls |
| Unauthorized query | Reject without restricted disclosure |
| Retention conflicts with unresolved obligations | Preserve evidence |
| Jaeger/Loki unavailable | Audit remains independent where authoritative dependencies hold |
| Required Vault audit unavailable | Preserve Vault fail-safe behavior and block affected credential-dependent operations |
| Malicious rejection volume | Bound resources; preserve denial and expose evidence gaps |

| Affected ADR | Consequence |
|---|---|
| 01.03–01.05 | Minimized correlated evidence and independent security gates |
| 02.04–02.05 | Separate identity classes and path-specific failure semantics |
| 03.03–03.05 | Narrow owner-local evidence writer/query responsibilities |
| 04–05 | Record protocol/lifecycle security outcomes; agent is non-authoritative |
| 06–07 | Validated attribution, policy/trust/risk revision and obligation evidence |
| 08 | Exact approval/authority binding and separate execution dimensions |
| 09 | Protect credentials and native Vault audit |
| 10 | Atomic evidence, scoped ownership, reference-aware retention and replay-safe restore |
| 11 | Protect artifacts, key material, interfaces and trusted tooling |
| 12.01–12.03 | Optional diagnostic correlation |
| 12.05 | Authorized navigation and integrity health indicators |
| 13 | Deterministic integrity, concurrency, disclosure and recovery tests |

## Validation requirements

| ID | Required evidence / pass condition |
|---|---|
| V-12.04-01 | Every mandatory security transition produces applicable owner-controlled durable evidence. |
| V-12.04-02 | Failure to append mandatory transactional evidence rolls back corresponding transition. |
| V-12.04-03 | Governance and Broker cannot directly rewrite each other's private evidence. |
| V-12.04-04 | Gateway durable evidence submission does not require direct database access. |
| V-12.04-05 | Unauthorized producer cannot assert another owner's authoritative event type. |
| V-12.04-06 | Canonical encoding is deterministic across supported execution environments. |
| V-12.04-07 | Concurrent appends preserve unique ordered stream sequences and continuity. |
| V-12.04-08 | Modification of a protected historical event is detectable. |
| V-12.04-09 | Recomputed replacement history conflicts with applicable protected checkpoint. |
| V-12.04-10 | Truncated checkpointed history is detectable. |
| V-12.04-11 | Application runtime identities cannot access checkpoint signing material. |
| V-12.04-12 | Verification detects invalid authentication or altered checkpoint manifests. |
| V-12.04-13 | Audit correlation survives missing or expired traces. |
| V-12.04-14 | Authorized investigator can reconstruct deferred approval/execution lifecycle. |
| V-12.04-15 | Uncertain external effects cannot be reported as confirmed success by reconstruction. |
| V-12.04-16 | Audit payloads and exports exclude prohibited secret/credential sentinel values. |
| V-12.04-17 | Unauthorized lifecycle and audit queries rejected. |
| V-12.04-18 | Retention preserves unresolved obligations and replay-prevention records. |
| V-12.04-19 | Authorized segment retention preserves verifiable remaining chain boundaries. |
| V-12.04-20 | Older-state restore detects applicable checkpoint discrepancies and preserves recovery interlocks. |
| V-12.04-21 | Native Vault audit guarantees remain independent of diagnostic telemetry. |
| V-12.04-22 | Evidence-write overhead, stream contention and storage growth measured. |
| V-12.04-23 | Evidence storage failure does not cause forbidden operations to become permitted. |
| V-12.04-24 | Authorized investigation and retention operations are attributable. |

---

# ADR-12.05 — Grafana Dashboards, Alerting, Incident Diagnostics & Operational Scenarios

**Status:** Accepted  
**Selected:** Option B — Governance-Aware Operational Dashboards with Repository-Provisioned Grafana, Native Alerting, Correlated Incident Diagnostics and Deterministic Operational Scenarios  
**Date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 01–13

## Context and architectural problem

Operators must distinguish valid policy denial, dependency failure, approval waiting, execution backlog, uncertain effects, credential cleanup, resource pressure and stale telemetry. Conventional RED dashboards cannot explain the complete security lifecycle. Operational visibility must support authorized investigation, actionable alerts, controlled recovery and reproducible evidence without becoming a second privileged control plane. Grafana is not an audit store, policy authority, approval mechanism or execution dispatcher.

## Alternatives considered

| Option | Approach | Security / reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Conventional dashboards | Service RED/infrastructure panels, basic thresholds, manual search | Simple; limited governance/lifecycle visibility | Low; low overhead | Low; excellent footprint but incomplete V1 coverage |
| **B — Governance-aware dashboards and native alerting (accepted)** | Provisioned Grafana, semantic dashboards, managed alerts, correlated investigation and scenario runbooks | Strong operational coverage; alert evaluation depends on Grafana; authoritative evidence remains separate | Medium; bounded query and storage overhead | Medium; excellent local fit; no new permanent service |
| C — Independent Prometheus/Alertmanager | Governance-aware dashboards plus Prometheus rules and separate Alertmanager | Alerting independent of Grafana; no host HA; extra dependency and routing configuration | Medium–high; medium overhead | Medium–high; good local fit, unnecessary for current V1 |
| D — Automated incident/remediation platform | Incident correlation engine, additional agent/workflows and governed remediation | Additional privileged paths and trust boundaries; greater failure matrix | Very high; high resource overhead | Very high; expands accepted product scope |

Comparisons are qualitative. B deliberately accepts Grafana-dependent alerting; C remains a future alternative if independent evaluation becomes justified.

## Accepted decision — twelve enhancements

### 1. Unified operational investigation interface

Use existing Grafana with Prometheus metrics, Loki structured logs and Jaeger traces. Provide dashboard/Explore views, managed alerts and runbook references; navigate to separately authenticated and authorized audit investigation when authoritative facts are needed. Grafana must not grant authority, approve, dispatch, directly administer private application state or bypass disclosure. No unrestricted remediation webhook or additional agent.

### 2. Purpose-oriented dashboard architecture

Six logical dashboard responsibilities are accepted; exact JSON count, layouts and panel names are implementation details.

| Dashboard | Required operational coverage |
|---|---|
| D01 — Platform Overview | Path-specific readiness (inference, discovery, governance, review, execution, result retrieval), RED/golden signals, decision availability/latency, backlog and uncertainty; distinguish process, operational and security readiness |
| D02 — Governance & Security | Allow/deny/approval-required/technical failure distribution; delegation and identity rejection, policy failures, risk and obligations, registry trust, approval backlog/wait and authority misuse observations |
| D03 — Secure Execution & Credentials | Broker verification, pending/active work, oldest eligible work, concurrency pressure, attempts, uncertain effects, reconciliation, effect/result/delivery distinctions, Vault acquisition and cleanup obligations |
| D04 — Dependencies & Resources | Keycloak, OPA, PostgreSQL, Vault and protected MCP health/latency/failures; connection/lock/pool pressure, .NET CPU/memory/GC/thread-pool and qualified container/host shared resource observations |
| D05 — Agent & Local Inference | Run and inference latency/failures, function proposals, budgets, qualified token counts/throughput; separate inference from governance and target processing; no raw content or semantic-quality monitoring |
| D06 — Observability & Evidence Health | Export/drop/queue signals where available, Jaeger/Loki/Prometheus storage and ingestion, scrape and OTLP freshness, Grafana evaluation health, audit append failures, native Vault audit health, checkpoint verification result/age and retention blockers |

Show stale/unknown and no-traffic states explicitly. A zero violation counter is not independent evidence of security correctness; stale successful integrity checks do not establish current integrity. Do not sum independent latency percentiles to create an end-to-end measurement. Exact infrastructure exporters remain subject to 12.02/11 qualification; no broad Docker socket or host privileges for dashboard convenience.

### 3. Repository-provisioned configuration

Version-control non-secret data source definitions with stable UIDs, dashboard JSON, supported alert provisioning, contact points/policies, selective recording rules and runbooks. Use narrow validated overrides and restricted runtime secret delivery; export and review development UI changes before adopting them. Reprovision desired configuration after loss; use bounded persistent Grafana state where needed. Default SQLite-backed single-instance Grafana state is a candidate; no additional Grafana PostgreSQL database. No independent repository required.

```text
observability/
  grafana/
    provisioning/{datasources,dashboards,alerting}/
    dashboards/{platform-overview,governance-security,secure-execution,dependencies-resources,agent-inference,observability-evidence}.json
  prometheus/recording-rules/
  jaeger/
  loki/
  runbooks/
```

Illustrative layout only.

### 4. Query contracts and selective recording rules

Document metric owner, name, type, units, bounded labels, freshness, population/denominator, exporter translation and consumers. Qualify actual OTLP naming, temporality and histogram representation. Use recording rules selectively for repeated expensive queries; no separate processing engine. Illustrative PromQL:

```promql
sum by (outcome) (rate(governance_decisions_total[5m]))
```

```promql
sum(rate(governance_decisions_total{outcome="unavailable"}[5m]))
/
sum(rate(governance_decisions_total[5m]))
```

The denominator must match the documented eligible SLI population; zero traffic is not healthy availability.

```promql
histogram_quantile(0.95, sum by (le) (rate(governance_decision_duration_seconds_bucket[5m])))
```

```promql
sum(execution_unknown_outcomes)
```

These examples require actual metric contract and classic histogram qualification. Preserve ADR-12.02 independent security gates and provisional SLO calibration.

### 5. Grafana-native alerting

Use Grafana-managed rules and integrated notification management; Prometheus is primary, selected structured Loki queries may supplement. Configure pending durations, query error/no-data handling, grouping and routing. Display local alert state/history; optional qualified local notification destination or temporary scenario test receiver may demonstrate delivery. No external email/chat provider, standalone Alertmanager or permanent test receiver required. Authorized Python tooling may query alert state through a qualified local API. Grafana outage disables its managed evaluation and notification path; demonstrate and document this limitation. No host-level HA claim.

```mermaid
flowchart TD
    P[Prometheus] --> E[Grafana managed evaluation]
    L[Qualified Loki queries] --> E
    E --> N[Normal]
    E --> W[Pending]
    W --> F[Firing]
    W --> N
    E --> D[No Data]
    E --> X[Error]
    F --> R[Integrated notification routing]
    D --> R
    X --> R
    R --> O[Authorized operator]
```

### 6. Risk-aware alert taxonomy

Separate incident severity from operation risk class and Serilog severity. Critical: suspected invariant violation, required evidence/integrity failure or unsafe recovery. Warning: dependency degradation, backlog, uncertainty, cleanup or sustained SLO breach; escalate according to impact. Informational: routine relevant operational transitions, normally dashboard/history rather than immediate notification. Correct high-risk denial is not automatically an incident.

| Candidate alert | Severity / trigger concept |
|---|---|
| RequiredAuditEvidenceFailure | Critical; required evidence failure affecting progression |
| AuditIntegrityVerificationFailed | Critical; applicable verified mismatch |
| RecoveryInterlockActive | Critical/warning; unexpected or unresolved interlock |
| UnauthorizedDispatchSuspected | Critical; qualified invariant-violation observation |
| UncertainExecutionOutstanding | Warning; escalate by impact |
| CredentialCleanupOverdue | Warning; applicable cleanup budget exceeded |
| PolicyEvaluationUnavailable | Warning; sustained applicable decision failure |
| VaultUnavailableOrSealed | Warning; affected credential path |
| DatabaseUnavailable | Warning/critical according to affected path |
| BrokerBacklogGrowing | Warning; backlog growth or oldest work age |
| BrokerConcurrencySaturated | Warning; sustained processing pressure |
| GovernanceLatencyHigh | Warning; calibrated latency objective breached |
| InferenceUnavailable | Warning; sustained Ollama request failures |
| TelemetrySourceStale | Warning; expected telemetry no longer fresh |
| TelemetryStoragePressure | Warning; calibrated safe storage limits approached |
| CheckpointVerificationOverdue | Warning; verification freshness exceeded |

Alerts include affected component, condition, severity, runbook and permitted navigation. No prohibited data or unrestricted target details. Names, numeric thresholds and pending windows remain candidates.

### 7. Alert semantics and noise prevention

Use configurable pending durations for transient performance conditions without unnecessarily delaying verified security-critical conditions. Group by bounded service, severity, category, dependency and environment labels, never arbitrary operation/user/trace IDs. Distinguish healthy zero activity, zero workload, stale OTLP metrics, missing series, failed scrape, query error and actual outage. Prometheus `up` is scrape success, not push freshness. Maintenance silencing affects notifications only, never authorization, required evidence, readiness or recorded scenario outcomes. No-data/error states must not be translated into healthy zero.

### 8. Secure Grafana access and data source isolation

Use existing Keycloak through qualified OAuth/OIDC operator integration, narrowly mapped operator/viewer and observability administration roles; disable anonymous access and automatic broad role assignment. Restricted local break-glass administration may be retained with controlled credentials. Ordinary requester, agent, protected MCP workload and reviewer have no automatic access; Governance administrator requires explicit grant. Restrict Grafana audience to operators authorized for diagnostic data accessible through its sources: OSS folder/dashboard permissions do not constitute comprehensive data-source isolation. Do not assume Enterprise-only capabilities.

Keep producer ingestion and operator queries independently restricted across Loki, Prometheus and Jaeger. Loki has no integrated authentication layer; a reachable unrestricted Loki HTTP API is not ingestion-only. Shared bridge membership, service labels and Grafana credentials do not establish endpoint-level enforcement. Qualify authentication, endpoint authorization, actual Docker Desktop reachability and prevention of forged producer attribution. No public ingestion, forbidden peer paths, Docker socket, arbitrary forwarding or unrestricted authoritative database access. The previously accepted direct-export design remains selected; if it cannot enforce the required restrictions, record a blocker and obtain explicit approval for a narrowly scoped authenticating proxy or equivalent revision. No proxy/container silently accepted here.

### 9. Cross-signal incident investigation

| Navigation | Mechanism |
|---|---|
| Metrics to traces | Qualified exemplars where supported; optional |
| Traces to logs | Trace ID navigation |
| Logs to traces | Loki derived field or qualified equivalent |
| Logs/traces to lifecycle | Permitted stable operation/execution reference |
| Lifecycle to evidence | Independently authorized owner contracts |
| Alert to dashboard | Stable dashboard/panel reference |
| Alert to runbook | Repository-managed reference |

No reusable credentials in links. Missing exemplars or diagnostic history must not prevent authorized audit reconstruction. Distinguish established facts from telemetry observations and explicit uncertainty.

```mermaid
flowchart TD
    A[Alert or anomaly] --> M[Metrics]
    M --> L[Structured logs]
    M --> T[Traces]
    L --> T
    L --> I[Stable operation reference]
    T --> I
    I --> E[Authorized authoritative evidence]
    E --> C[Incident classification]
    C --> R[Runbook]
    R --> V[Verify safe recovery]
```

### 10. Evidence-driven runbooks

For meaningful alerts provide trigger, affected paths, initial checks, diagnostics, security boundaries, controlled recovery, verification, escalation and minimized evidence preservation. Candidate catalogue: RB-01 policy unavailable; RB-02 Keycloak degradation; RB-03 Vault sealed/acquisition failure; RB-04 PostgreSQL unavailable/contention; RB-05 Broker saturation/backlog; RB-06 uncertain execution; RB-07 cleanup failure; RB-08 audit persistence/integrity; RB-09 telemetry ingestion/freshness; RB-10 Ollama unavailable/contention; RB-11 restore/interlock; RB-12 suspected replay/unauthorized access.

Vault example: inspect Broker acquisition failures and Vault state; confirm affected dispatch blocked; distinguish sealed/unavailable from authentication/ACL error; authorized recovery, verify workload authentication and path readiness, validate eligible test operation. No fallback credential. Uncertain execution example: inspect metrics, trace and sanitized timeout logs, retrieve authoritative dispatch commitment and outcome evidence, preserve uncertainty, perform qualified reconciliation or attributable resolution, reopen only under applicable controls. No blind replay of non-idempotent work. Exact commands and fixtures remain Domain 13.

### 11. Deterministic operational scenarios

| Category | Scenario | Expected evidence |
|---|---|---|
| Normal | Governed discovery | Eligible capabilities and decision/latency observable |
| Normal | Authorized read-only operation | Governance, independent verification and established result |
| Normal | Unauthorized invocation | Denial without dispatch |
| Normal | Approval-required operation | Pending review, no premature dispatch |
| Normal | Approved high-risk execution | Review binding, authority consumption and execution evidence |
| Normal | Invalid/replayed authority | Rejected with distinguishable evidence |
| Reliability | OPA unavailable | Fail-safe technical unavailability distinct from denial |
| Reliability | Vault sealed | Affected dispatch blocked; unrelated eligible paths may remain |
| Reliability | Keycloak unavailable | Applicable freshness and path constraints enforced |
| Reliability | PostgreSQL unavailable | Required authoritative transitions fail safely |
| Reliability | Protected MCP timeout | Failure or uncertainty according to established effect evidence |
| Reliability | Broker restart | Durable recovery without unsafe replay |
| Reliability | Broker overload | Bounded admission and visible saturation/backlog |
| Reliability | Ollama unavailable | Inference affected; eligible independent MCP clients may remain usable |
| Observability | Jaeger unavailable | Optional trace degradation without weakening enforcement |
| Observability | Prometheus unavailable | Metrics unavailable; enforcement independent |
| Observability | Loki unavailable | Bounded Docker-local fallback |
| Observability | Grafana unavailable | Dashboards and managed alerting unavailable |
| Observability | Export queue saturated | Bounded loss/resource behavior |
| Evidence | Required audit write fails | Applicable progression blocked |
| Evidence | Audit history modified | Detect within applicable checkpoint coverage |
| Evidence | Older database restored | Detect applicable history gap; preserve recovery interlock |
| Security | Forged trace context | No new authority |
| Security | Sensitive sentinel in input | No prohibited exposure in configured outputs |
| Security | Agent queries diagnostics | Unauthorized access rejected |
| Security | Agent reaches Broker via telemetry adjacency | Forbidden reachability blocked |
| Security | Unauthorized audit lookup | Rejected |
| Security | Uncertain non-idempotent operation | No blind retry |
| Security | High-cardinality input | Bounded metric/log dimensions |

Use deterministic clients independently of model cooperation. Scenario catalogue defines intended behavior, not final fixtures, orchestration, test-layer allocation or a new chaos platform.

### 12. Reproducible operational evidence packages

Trusted Python scenario tooling produces bounded packages with scenario/version/configuration manifest, expected and observed outcomes, relevant before/during/after metrics, minimized diagnostic excerpts and trace references, authorized audit references, applicable integrity verification and validation summary. Distinguish pass, fail, blocked, skipped and inconclusive; a green dashboard screenshot is not security proof. No blanket log/database/trace export. Exact report schema, fixture strategy and benchmark methodology remain Domain 13.

```text
scenario-evidence/SCN-VAULT-SEALED/
  scenario-manifest.json
  expected-outcomes.json
  observed-outcomes.json
  metric-observations.json
  diagnostic-excerpts.json
  audit-references.json
  integrity-verification.json
  validation-summary.md
```

## Rationale, consequences and failure behavior

B aligns operator visibility with accepted semantic instrumentation and security lifecycle, provides reproducible dashboards and response procedures, and introduces no mandatory permanent service. A is too shallow for governance-specific investigation; C offers independent evaluation but adds unneeded local infrastructure; D exceeds product scope. Costs are query and dashboard maintenance, alert calibration, operator authorization, backend isolation and Grafana dependency. Mitigate through versioned configuration/contracts, bounded queries and resources, deterministic scenario checks, explicit data freshness and documented limitations.

| Failure | Expected behavior |
|---|---|
| Grafana unavailable | Dashboard and managed alert evaluation/delivery unavailable; mandatory enforcement independent |
| Prometheus unavailable | Metric panels and alerts report unavailable data |
| Loki unavailable | Central log investigation unavailable; local fallback |
| Jaeger unavailable | Trace investigation unavailable |
| Audit query unavailable | Evidence investigation unavailable; security paths retain own evidence requirements |
| Query failure or stale series | Error or unknown/degraded, not fabricated healthy state |
| Notification delivery failure | Report degradation where observable; no security override |
| Runbook cannot establish safe recovery | Maintain restrictions and uncertainty |
| Scenario tooling fails | Fail/blocked/inconclusive, not fabricated pass |

| Affected ADR | Consequence |
|---|---|
| 01.04–01.05 | Reproducible maintenance and calibrated operational objectives |
| 02.05 | Path-specific dependency availability |
| 03.04–03.05 | Worker, overload and resilience diagnostics |
| 04–05 | MCP protocol vs HTTP semantics; separate inference |
| 06–07 | Operator access, valid denial vs technical failure |
| 08 | Distinct effect/result/delivery and reconciliation diagnostics |
| 09–10 | Credential/native audit, persistence, contention, retention and restore signals |
| 11 | Endpoint isolation and resource qualification |
| 12.01–12.03 | Trace navigation, metric contracts and structured logs |
| 12.04 | Independently authorized authoritative investigation and integrity health |
| 13.01–13.05 | Fixtures, fault scenarios, test allocation, calibration and acceptance evidence |

## Validation requirements

| ID | Required evidence / pass condition |
|---|---|
| V-12.05-01 | Grafana data sources and dashboards reproducibly provisioned. |
| V-12.05-02 | Platform overview distinguishes functional-path readiness. |
| V-12.05-03 | Governance dashboards distinguish valid denial from technical failure. |
| V-12.05-04 | Execution dashboard distinguishes effect, result, delivery and uncertainty. |
| V-12.05-05 | Agent inference measurements separate from governance latency. |
| V-12.05-06 | Monitoring detects stale and missing expected telemetry. |
| V-12.05-07 | Alert evaluation distinguishes threshold breach, No Data and Error. |
| V-12.05-08 | Sustained operational degradation produces applicable alert. |
| V-12.05-09 | Alert grouping does not create unbounded per-operation instances. |
| V-12.05-10 | Alert definitions and notification policies reproducible. |
| V-12.05-11 | Agent and unauthorized users cannot access restricted Grafana interfaces. |
| V-12.05-12 | Diagnostic producers cannot use ingestion connectivity to query unauthorized data. |
| V-12.05-13 | Telemetry networks do not introduce forbidden workload reachability. |
| V-12.05-14 | Notifications and dashboard links exclude prohibited secret material. |
| V-12.05-15 | Applicable logs and traces support qualified cross-signal navigation. |
| V-12.05-16 | Authoritative evidence navigation preserves independent authorization. |
| V-12.05-17 | Grafana outage does not weaken protected execution enforcement. |
| V-12.05-18 | Grafana outage impact on managed alerting demonstrated. |
| V-12.05-19 | Vault failure runbook preserves credential-dependent fail-safe behavior. |
| V-12.05-20 | Uncertain execution runbook does not introduce unsafe automatic replay. |
| V-12.05-21 | Scenario evidence packages distinguish passed, failed and inconclusive validation. |
| V-12.05-22 | Dashboard and alert queries tested against qualified metric contracts. |
| V-12.05-23 | Monitoring query/storage overhead within calibrated resource budgets. |
| V-12.05-24 | No automatic privileged remediation path introduced through alerting. |

---

# Part III — Domain 12 completion and cross-slice contracts

## Combined architecture

```mermaid
flowchart TD
    A[Agent] --> G[Gateway] --> C[Governance] --> B[Broker] --> M[Protected MCP]
    A --> O[Host-native Ollama]
    C --> P[OPA]
    B --> P
    B --> V[Vault]
    subgraph PG[Existing PostgreSQL]
        GS[(Governance state and audit)]
        BS[(Broker state and audit)]
    end
    C --> GS
    B --> BS
    A -. In-process instrumentation .-> T[Diagnostic telemetry]
    G -.-> T
    C -.-> T
    B -.-> T
    M -.-> T
    T --> J[Jaeger]
    T --> PR[Prometheus]
    T --> L[Loki]
    T --> DL[Docker local logs]
    F[Grafana and managed alerting] --> J
    F --> PR
    F --> L
    OP[Authorized operator] --> K[Keycloak]
    OP --> F
    OP --> Q[Authorized investigation]
    Q --> C
    C -->|Authenticated owner query| B
    GS --> PY[Trusted Python verification tooling]
    BS --> PY
    PY --> CP[Protected signed checkpoints]
```

Logical responsibilities only; not a complete network allowlist, physical deployment specification or atomic multi-owner snapshot. Instrumentation lives in each application. Authoritative evidence is separate from diagnostic telemetry and operator investigation. Four already accepted permanent observability containers (Jaeger, Prometheus, Loki, Grafana); no new mandatory permanent service from 12.04–12.05. An explicitly approved mediation component may become necessary if endpoint-isolation qualification fails.

## Outstanding qualification and non-decisions

| Concern | Status / required follow-up |
|---|---|
| Physical audit schema, indexes, append mechanism and canonical encoding | Implementation under Domains 10/12; deterministic encoding and concurrency qualification |
| Signature algorithm/library and key lifecycle | Operator-controlled signing accepted; Ed25519 candidate; qualify trusted key storage/rotation/verification under 09/12 |
| Checkpoint cadence, freshness policy, retention windows and storage budgets | Configurable; calibrate; examples not binding |
| Checkpoint coverage and recovery | Uncheckpointed suffix weaker; preserve external recovery interlock; no compromised-host guarantee |
| Jaeger storage, direct OTLP metrics and Serilog/Loki sink | Existing qualification register in Part I remains binding |
| Loki/Prometheus/Jaeger endpoint separation | Security qualification blocker if direct integration cannot enforce restrictions; explicit revision needed, no implicit proxy |
| Grafana OAuth/OIDC mapping, version/image, provisioning and SQLite candidate | Implementation qualification; no broad data-source access for untrusted users |
| Exact dashboard queries, alert thresholds, notification endpoints | Qualify actual metric contracts and local delivery; no external provider mandated |
| Alert availability | Grafana-managed evaluation depends on Grafana; no standalone Alertmanager accepted |
| Numeric SLOs and resource/performance budgets | 01.05/13.05 calibration; preserve earlier provisional examples |
| Test layers, fixtures, conformance, adversarial cases and Python runner | 13.01–13.05 |

Reference material for implementation qualification (not evidence of a tested deployment): OWASP Logging Cheat Sheet (https://cheatsheetseries.owasp.org/cheatsheets/Logging_Cheat_Sheet.html); Grafana alerting provisioning and state documentation (https://grafana.com/docs/grafana/latest/alerting/); Loki authentication documentation (https://grafana.com/docs/loki/latest/operations/authentication/). Exact release compatibility and documentation claims from the evaluation are not independently reverified in this consolidation.

## Final decision and validation register

| Slice | Option | Status | Validation requirements |
|---|---|---|---:|
| 12.01 | B | Accepted | 12 |
| 12.02 | B | Accepted | 14 |
| 12.03 | B | Accepted | 15 |
| 12.04 | B | Accepted | 24 |
| 12.05 | B | Accepted | 24 |
| Total | | All accepted | 89 |

All 52 described enhancements across the two batches are preserved as applicable architectural commitments or explicitly illustrative implementation candidates. Domain 13 owns runnable validation allocation; no requirement is marked passed. No runtime deployment, image pull, cryptographic implementation test, network qualification, benchmark or security test was performed by this consolidation. No previously accepted decision is superseded.

**Project progress:** Domains 01–12 complete; 58 of 63 slices accepted (92.1%); five remain open, all in Domain 13: 13.01 test boundaries/layers/fixtures/environments, 13.02 xUnit/Testcontainers strategy, 13.03 MCP conformance/interoperability/contracts, 13.04 adversarial security scenarios, 13.05 Python scenario runner/fault injection/performance/evidence. Architectural acceptance does not imply implementation completion.
