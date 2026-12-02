# ADR-01 — Product Scope, Requirements & Operational Model (Batch 01.04–01.05)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Domain:** 01 — Product Scope, Requirements & Operational Model  
> **Included decisions:** ADR-01.04 and ADR-01.05  
> **Status:** **Accepted** — project owner selected Option B for both slices  
> **Decision date:** 2026-11-22  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (source status: Proposed)  
> **Predecessor:** `ADR-01-domain-product-scope-requirements.md` (accepted ADR-01.01–01.03)  
> **Supersedes:** None  
> **Implementation status:** Not determined by acceptance of this ADR

---

## 0. Decision summary and interpretation

| Slice | Accepted option | Decision in one sentence |
|---|---|---|
| **ADR-01.04** | **B — Declarative, Reproducible Local Operations with Controlled Administrative Workflows** | Operate one coherent, fully local Docker Compose-based product through repeatable provisioning, explicit readiness and lifecycle procedures, authorized administration, and testable recovery, without introducing a general-purpose operations platform. |
| **ADR-01.05** | **B — Risk-Tiered Quality Attributes with Security Gates and Measurable Local SLOs** | Treat mandatory security and protocol correctness as hard acceptance gates; measure reliability, performance, operability and resource efficiency in defined local conditions, keeping illustrative numeric targets **provisional pending baseline benchmark calibration**. |

**Decision scope.** These are two independent accepted decisions, consolidated for repository convenience. Their security and operational outcomes are binding product-level obligations; implementation architecture, protocols, workflows, state transitions, topology and exact test harness choices remain owned by subsequent slices. Acceptance does **not** assert that implementation, benchmarks, or validation have been completed. The proposed status of ADR-000 is unchanged.

### 0.1 Previously accepted Domain 01 decisions (unchanged)

| Slice | Accepted decision | Constraint for this batch |
|---|---|---|
| **ADR-01.01** | **B — Bounded Governance Product with Representative Workflows** | Operate and validate UC-01–UC-08 against a small curated set of protected MCP capabilities, a demonstration agent and deterministic MCP test client. |
| **ADR-01.02** | **B — Explicit Human, Agent, Client and Workload Identity Model** | Distinguish human requester, agent, MCP client, approver, governance administrator, platform operator, gateway, broker and protected target responsibilities. |
| **ADR-01.03** | **B — Risk-Driven Functional Capability Baseline** | Preserve FR-01–FR-15, SEC-01–SEC-14, and the three-tier requirement classification, including mandatory protocol correctness and independent security validation. |

### 0.2 Fixed technical baseline and limits inherited from ADR-000

- **.NET 10 / ASP.NET Core** and **official MCP C# SDK 2.x** for the application and MCP integration.
- **Microsoft Agent Framework** for the demonstration agent; **host-native Ollama** for local inference.
- **Keycloak**, **OPA + application-level policies**, **PostgreSQL** and **HashiCorp Vault**.
- **Docker Compose** for every runtime service and example workload other than Ollama; host development tools and tests are permitted.
- **OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog and structured audit storage**.
- **xUnit, Testcontainers and a Python scenario runner** for verification.
- New supporting libraries/services require an explicit later ADR and local resource-cost justification.
- **INV-01–INV-14** remain mandatory. In particular: no model-derived authority; validated principal/delegation; least privilege; deny by default; visibility distinct from invocation authorization; request-bound approval; independent broker verification; bypass resistance; credential separation; explicit uncertain outcomes; minimized audit evidence; MCP protocol correctness; adversarial tests; and declared host trust boundary.
- **Threat limitation:** This project does not claim containment of a compromised Docker host, privileged host administrator or kernel. A single machine does not constitute high availability.

---

# ADR-01.04 — Operational Model, Deployment Environments, Lifecycle & Administrative Workflows

**Status:** Accepted  
**Selected:** Option B — Declarative, Reproducible Local Operations with Controlled Administrative Workflows  
**Date / decision owner:** 2026-11-22 / Project owner  
**Affected domains:** 01–03, 04, 06–13

## Context and architectural problem

A running container is not necessarily a ready or authorized service. Keycloak may lack required principal configuration; OPA may not have valid governing configuration; Vault credentials may be unavailable; PostgreSQL may not be initialized; MCP capabilities may not be enrolled; or an approval workflow may be unready. The accepted bounded product must support repeatable setup, controlled configuration, representative protected executions, accurate incident evidence, and recovery without an unsafe privileged fallback.

The operational contract must distinguish **process health**, **functional readiness**, and **security readiness** without prematurely choosing concrete health endpoints, service boundaries, cache policy, or Compose topology.

## Considered alternatives and trade-offs

| Option | Operational approach | Security and reliability | Complexity / performance | Operational overhead | Fully local Docker suitability |
|---|---|---|---|---|---|
| **A — Minimal Compose operations** | Compose plus manually performed Keycloak/Vault/governance setup, basic checks, documented runbooks and manual recovery | All invariants could hold, but manual configuration/drift increases mistakes and repeatability risk | Lowest implementation and runtime overhead | Low initial engineering cost, high recurring human work | Excellent |
| **B — Declarative, reproducible local operations** **(accepted)** | Coherent Compose environment; repeatable non-secret configuration, controlled provisioning, readiness checks, authorized operations, recovery and validation | Stronger setup consistency, auditability and demonstrable fault recovery without weakening security boundaries | Moderate provisioning/test engineering; low routine management overhead | Moderate setup, manageable recurring effort | Excellent |
| **C — Extensive reconciliation and automation** | Continual config reconciliation, advanced releases/rollbacks, management controllers, richer portal and automated recovery workflows | Better potential drift detection, but privileged management components add risks/failure modes | High implementation/resource cost and additional background work | High complexity to own and maintain | Feasible but disproportionate for bounded V1 |

**Assessment:** Option A risks a manually fragile demonstration; Option C risks building a miniature infrastructure platform. Option B is sufficient for the accepted UC-01–UC-08 and supports credible local operational evidence without speculative infrastructure.

## Accepted decision

Establish a **reproducible, local Docker Compose operational model** with controlled initialization, security readiness, governance administration, fault recovery and teardown procedures.

1. Use **one coherent Compose-based runtime product**. This does **not** select a specific Compose file count, profiles, image layout, container topology or network architecture.
2. Maintain **version-controlled non-secret desired configuration wherever practical**. Secret material must not be committed to source control or emitted by default in provisioning logs.
3. Make setup/provisioning **repeatable and idempotent where practicable**, including protections against unintended duplicate grants, enrolled tools and secrets. Do not silently overwrite a live security-sensitive state transition.
4. Support distinct **development** and **integrated validation/demonstration** logical contexts. These do not require two permanently running deployments, separate machines or a mandated configuration-overlay strategy.
5. Distinguish **startup**, **operational readiness** and **security readiness**. A started service must not be represented as safe for protected invocation until required conditions are established.
6. Provide a documented lifecycle for prerequisites, startup, provisioning, readiness validation, normal governed operation, controlled maintenance, recovery, shutdown and explicit destructive reset.
7. Provide **authenticated, authorized, attributable** workflows for governance configuration, capability enrollment/disablement, human approval, privileged secret operations, runtime maintenance and incident investigation as applicable to each actor.
8. Preserve durable identity/governance/approval/execution/audit obligations across supported restarts and recovery scenarios, avoiding false execution success or accidental duplicate dispatch.
9. Validate the lifecycle using reproducible scenarios. The established Python scenario runner is available for automation, but the exact script/CLI/API implementation is deferred.
10. Prefer the **smallest usable management interface**. No end-user app or general administrative portal is required; an authenticated API, local scripts/CLI or a minimal reviewer interface may be used as later ADRs determine.

### Operational contexts

| Context | Purpose | Binding rule |
|---|---|---|
| **Development** | Build/debug services, test individual features, run targeted tests; disposable state may be appropriate | Protected operations do not gain permission to bypass mandatory security controls merely because the context is development. |
| **Integrated validation / demonstration** | Exercise governed discovery, allow/deny, request-bound approval, broker verification, auditability, fault recovery and bypass tests | Repeatable initial data, valid identity/policy/secret configuration, deterministic test client and representative agent behavior must be demonstrable. |

**Not selected:** Separate staging/production clusters, concurrent environment copies, production HA, orchestration controllers, CI/CD system or a particular configuration/secrets provisioning format.

### Operator-facing lifecycle

```mermaid
flowchart TD
    A[Validate local prerequisites] --> B[Start required services]
    B --> C[Provision identity, governance and secret references]
    C --> D{Operational and security readiness?}
    D -->|Yes| E[Serve governed MCP operations]
    D -->|No| G[Diagnose / recover safely]
    E --> F[Authorized maintenance or config change]
    F --> D
    E -->|Recoverable failure| G
    G --> D
    E --> H[Controlled shutdown]
    H --> I{Destructive reset explicitly requested?}
    I -->|No| J[Preserve durable state]
    I -->|Yes| K[Controlled test-environment reset]
```

**Diagram limitation:** Describes externally observable operational phases, not an ordered initialization script, concrete session/approval transitions, recovery algorithm, or additional runtime orchestrator.

### Administration and separation of responsibilities

| Workflow | Applicable actor | Product-level obligation | Detailed implementation owner |
|---|---|---|---|
| Environment startup / diagnostics | Platform operator | Reproducible, traceable operations and readiness diagnostics | 02, 03, 11, 12 |
| Human/client/workload provisioning | Authorized identity administration | Valid identity setup without unverified privilege assertion | 06 |
| Curated tool enrollment / disablement | Governance administrator | Attributable configuration changes, enforcement preserved | 07.04; in-flight semantics 07/08 |
| Policy configuration / changes | Governance administrator | Validated changes, no silent bypass or unsafe default | 07.02–07.03 |
| Human review | Eligible approver | Bound, attributable approval/rejection through a usable interaction | 08.01–08.02 |
| Vault provisioning/credential rotation | Authorized privileged operator | No credential exposure to agent contexts | 09 |
| Recover, restart or reset | Platform operator | Durable-state and unknown-outcome safeguards; destructive actions explicit | 02.05, 08, 10, 11 |
| Investigate governance or execution incident | Authorized operator | Correlated, minimized security and operational evidence | 12 |

A human may hold multiple operational roles only if a subsequently selected authorization/separation-of-duties policy permits it. Privileged host administration remains outside the agent-containment claim.

### Operational safety obligations

- **Configuration validity:** Malformed/incomplete governance configuration must not make protected execution implicitly permissive.
- **Readiness transparency:** Distinguish container health, application readiness and readiness for a given protected execution path; partial diagnostic availability can coexist with denied privileged operations.
- **Security-dependent degradation:** No fallback from unavailable security services to model-sourced authority, broader credentials, implicit approvals or unaudited privileged actions.
- **Restart / recovery:** Pending approvals and uncertain non-idempotent executions cannot be silently turned into fresh execution authorizations or confirmed successes.
- **Persistent state:** Normal stop/restart must not silently destroy PostgreSQL, Vault or required audit/authorization state. Destructive reset is explicit and bounded to intended local test resources.
- **Operational evidence:** Relevant configuration changes, failures and recovery outcomes are attributable without recording raw tokens/secrets or unnecessary sensitive payloads.
- **Operational change control:** Material changes to authorization, approvals or execution must remain subject to later-specified consistency and validation rules; this ADR does not select hot reload, atomic swap or reconciliation mechanisms.

## Rationale

Option B materially improves the ability to reproduce the full trusted tool-invocation lifecycle across different local sessions and fault conditions, which is central to ADR-01.01's use-case evidence and ADR-01.03's security requirements. It avoids both brittle manual provisioning (A) and a high-maintenance continuous management layer (C). It retains separation of governance administration, human review and protected execution established in ADR-01.02.

## Consequences, risks and mitigations

**Benefits:** repeatable platform bootstrapping; clearer security readiness; fewer manual configuration errors; attributable administration; deterministic recovery and failure demonstrations; low incremental runtime overhead beyond fixed dependencies.

**Costs / risks:** provisioning scripts and configuration fixtures require upkeep; reinitialization or policy changes can alter live security-relevant state; stateful recovery is more complicated than container restart; local hosts vary in resource availability.

**Mitigations:** non-secret version-controlled configuration; idempotent operations where practical; explicit reset boundaries; staged validation of changes; scenario-driven recovery tests; defer transactional and concurrency mechanisms until their owning ADRs.

### Downstream decision consequences (not implementation choices)

| Slice / domain | Required consequence |
|---|---|
| **01.05** | Define operational quality indicators for reproducibility, readiness, resource use and recovery. |
| **02.01–02.05** | Support readiness, dependency failures and state/context continuity without assuming service decomposition. |
| **03.01–03.05** | Make configuration and administrative interactions safe; choose concrete APIs/modules later. |
| **04.02, 04.06** | Ensure supported MCP protocol/session behavior during lifecycle transitions. |
| **06.01–06.04** | Provide validated human/client/workload identities during bootstrap and operation. |
| **07.03–07.05** | Govern policy/tool enrollment and changes; decide synchronization/disablement semantics later. |
| **08.01–08.05** | Preserve request-bound review and execution safety under interruptions. |
| **09.01–09.02** | Define Vault bootstrap, authentication and rotation without leaking secrets. |
| **10.01–10.04** | Define durable persistence, migrations, backup, retention and recovery contracts. |
| **11.01–11.04** | Choose Compose packaging, network isolation, host-Ollama access and runtime hardening. |
| **12.01–12.05** | Expose readiness/recovery metrics and attributable administrative/audit evidence. |
| **13.01–13.05** | Implement repeatable lifecycle, negative-path and recovery validation. |

## Validation requirements

| ID | Scenario | Observable pass condition |
|---|---|---|
| **V-01.04-01** | Fresh local bootstrap | Documented prerequisites and initialization lead to the expected operational and security readiness state. |
| **V-01.04-02** | Re-run provisioning | No unintended duplicate authority grants, tool records, secret material or unsafe overwrite. |
| **V-01.04-03** | Missing/invalid security setup | Protected dispatch cannot proceed on implicit default authority; appropriate diagnostics are exposed. |
| **V-01.04-04** | Authorized governance change | Eligible administrator can make intended change with attributable evidence; effective behavior follows validated configuration. |
| **V-01.04-05** | Unauthorized administrative change | Request fails without modifying protected governance state; audit behavior follows its mandatory contract. |
| **V-01.04-06** | Container/service restart | Durable approval and execution obligations survive or resolve safely; no false completion or unauthorized replay. |
| **V-01.04-07** | Security-dependency fault | No unsafe default, privileged fallback, or credential exposure; behavior is compatible with later chosen outage policy. |
| **V-01.04-08** | Non-destructive shutdown and destructive reset | Normal stop/restart preserves obligated state; destructive cleanup requires explicit action. |
| **V-01.04-09** | Integrated demonstration | UC-01–UC-08 are reproducible in the supported Compose and host-Ollama environment, using deterministic tests where appropriate. |
| **V-01.04-10** | Operational investigation | Operator can inspect state/readiness failures, controlled configuration activity and recovery evidence without secrets. |

**Validation ownership:** Domain 13 chooses the executable tests, frequency, fixtures and reporting; Domain 01.05 sets acceptance quality and provisional quantitative targets. No test is claimed passed by this ADR.

---

# ADR-01.05 — Quality Attributes, SLOs, Reliability Targets & Acceptance Criteria

**Status:** Accepted  
**Selected:** Option B — Risk-Tiered Quality Attributes with Security Gates and Measurable Local SLOs  
**Numeric targets:** **Provisional only; benchmark calibration required before binding thresholds**  
**Date / decision owner:** 2026-11-22 / Project owner  
**Affected domains:** 01–13

## Context and architectural problem

Fast tool execution is not a product success if it crosses an authorization boundary. Conversely, a correct policy denial need not be an availability failure. The platform needs measurable quality objectives that differentiate **security correctness**, **functional/MCP correctness**, **reliability**, **performance**, **operability**, and **local resource efficiency**. Its single-host footprint cannot support a general claim of production high availability or cross-host disaster recovery.

This slice defines what quality must be demonstrated and how evidence is classified; it does **not** select OPA topology, retry architecture, caching, telemetry pipeline, benchmark harness or numeric production promises.

## Considered alternatives and trade-offs

| Option | Quality model | Security / reliability | Complexity / performance | Operational overhead | Local Docker suitability |
|---|---|---|---|---|---|
| **A — Functional acceptance + basic performance** | Mandatory correctness tests, limited timing/health checks, descriptive resource observations | Valid security baseline; less quantitative reliability/capacity evidence | Lowest measurement burden | Low | Excellent |
| **B — Risk-tiered security gates + local SLOs** **(accepted)** | Hard security/protocol gates, targeted SLIs/SLOs, fault/recovery evidence, measured resource envelopes | Strong traceability across risk paths and realistic failures; distinguishes correct denial from outage | Moderate instrumentation/benchmarks, manageable runtime overhead | Moderate, bounded | Excellent with documented host/workload |
| **C — Full production SRE model** | Continuous error budgets, burn-rate alerting, broad SLO catalogue, extensive load/chaos capacity management | Richer reporting but can overstate availability of single-host deployment | High measurement/resource cost and additional complexity | High | Feasible selectively, excessive for V1 |

**Assessment:** Option B provides stronger evidence than A without C's long-running operational overhead or potentially misleading high-availability presentation.

## Accepted decision

Adopt a **risk-tiered quality and acceptance model**:

1. **Security and correctness invariants are hard acceptance gates**, not percentile-based objectives. Known bypass, unauthorized dispatch, invalid approval execution, secret disclosure and false-success/unsafe-duplicate violations fail acceptance in the defined scenario suite.
2. **Functional/MCP protocol requirements are mandatory** for selected supported/negotiated behavior; optional MCP capabilities remain open to Domain 04.
3. Measure **reliability, latency, throughput, concurrency, readiness, recovery and resource consumption** under documented workload, host, dependency and configuration conditions.
4. Maintain **separate indicators** for governance processing, upstream MCP tool processing, optional human review duration and Ollama inference; do not conflate these in one latency budget.
5. Evaluate **defined degraded behaviors** for identity/policy/Vault/database/upstream dependencies, partial broker failures and restart. A correct fail-safe denial is not an unauthorized-execution defect, although it may count against an appropriately defined availability SLI.
6. Collect **reproducible security, correctness, performance/reliability and operational evidence**; record pass/fail/skip/inconclusive status and limitations.
7. **Illustrative numerical targets are not accepted as binding release criteria.** Baseline benchmarking and documented calibration are prerequisites for selecting final thresholds through an explicit ADR-01.05 revision or supplementary accepted target record. This acceptance adopts the *measurement framework*, not the numbers.
8. Measure realistic local operating envelope and avoid claiming calendar-time HA, redundant service resilience, or disaster recovery against whole-host failure.

### Quality priorities

| Priority | Attributes | Acceptance interpretation |
|---|---|---|
| **Critical** | Authorization/approval/execution security, outcome correctness, evidence minimization and integrity, MCP protocol correctness | Mandatory deterministic gates; no known violations in the stated test scope |
| **High** | Safe recovery, service usability/availability, governance latency and throughput, operability, local resource efficiency | Measured in declared scenarios with benchmark-calibrated thresholds |
| **Medium** | Extensibility beyond bounded V1 | Evaluate changes without forcing generalized platform design |

**Critical** does not imply unconditional availability. Security-correct degraded behavior is preferable to unauthorized privileged execution.

### Acceptance gate model

```mermaid
flowchart TD
    A[Candidate build and config] --> B{G1: Mandatory security checks pass?}
    B -->|No| X[Not accepted]
    B -->|Yes| C{G2: Functional and supported MCP contracts pass?}
    C -->|No| X
    C -->|Yes| D{G3: Reliability and recovery criteria met?}
    D -->|No| X
    D -->|Yes| E{G4: Calibrated performance and resource criteria met?}
    E -->|No| X
    E -->|Yes| F[Qualified local demonstration]
```

**Interpretation:** G1 and G2 are binding security/functional obligations. G3 and G4 require baseline measurement and later approval of numeric budgets where relevant; they are not currently blocked on arbitrary illustrative numbers. Test execution ordering, CI implementation, partial-result adjudication and any waiver procedure are deferred. No waiver may authorize violation of ADR-000's invariants.

### Mandatory security gates

| Gate | Evidence / violation class | Accepted requirement |
|---|---|---|
| **SG-01** | Unauthorized protected dispatch | **Zero observed** in defined deterministic tests |
| **SG-02** | Invalid, rejected, expired, modified or replayed approval causing dispatch | **Zero observed** |
| **SG-03** | Broker dispatch without valid constrained execution authority | **Zero observed** |
| **SG-04** | Successful direct/alternate privileged bypass within documented threat model | **Zero observed** |
| **SG-05** | Privileged secret/token exposure in prohibited audit/log/agent evidence surfaces | **Zero observed** against defined fixtures |
| **SG-06** | False confirmed success or unsafe unintended duplicate effects | **Zero observed** in defined fault/replay tests |
| **SG-07** | Failing mandatory security acceptance cases | **Zero** unresolved failures at acceptance |

**Evidence limit:** Passing proves only the tested configurations, attack paths and scenarios, not absolute security. Skipped or inconclusive security cases are disclosed and cannot be silently counted as passes.

### Service-level indicators (SLIs) and measurement boundaries

| SLI | Scope | Interpretation |
|---|---|---|
| **Governance decision availability** | Eligible requests under defined conditions that obtain valid governed responses | Correct allow **or deny** can count as valid handling; internal inability to decide must not be misclassified as success. |
| **Invocation handling correctness** | Eligible governed MCP invocations | Separate protected request handling from downstream business-tool success. |
| **Discovery latency p50/p95/p99** | Supported tool discovery under defined registry and actor context | Include relevant authorization/exposure work; exclude unrelated model inference. |
| **Authorization decision latency p50/p95/p99** | Validated identity/policy decision interval | Explicit start/end span; do not add nested percentile measurements. |
| **Broker verification latency p50/p95/p99** | Constrained execution authority verification | Do not confuse broker verification with upstream tool runtime. |
| **Governance-added invocation overhead** | Relevant gateway/policy/broker/audit overhead | Exclude upstream business execution and human review; record span inclusion and overlap rules. |
| **Throughput / concurrency** | Controlled MCP request load | Record correctness, error rate, queueing and contention at a stated concurrency. |
| **Approval system processing** | Server-side approval transitions | Separate from unpredictable human response latency. |
| **Audit persistence/evidence completeness** | Required per-operation security records | Hard correctness requirement for mandated evidence; latency separately measured. |
| **Recovery / startup time** | Selected component or local scenario | RTO applies to explicitly declared failure scope; not whole-host disaster recovery. |
| **Memory / CPU / disk** | Containers plus host Ollama, Docker/WSL where relevant | Report warm/peak usage and resource headroom. |
| **Dependency availability** | Keycloak, OPA, Vault, PostgreSQL, MCP upstream, Ollama | Diagnostic input, not automatic independent SLO for each container. |

#### Governance decision availability definition

\[
\text{Decision availability} =
\frac{\text{eligible requests receiving a valid governed response}}{\text{eligible requests submitted in the measurement scope}} \times 100\%.
\]

Document what makes a request **eligible**. Deliberately malformed/unauthorized test traffic should be classified separately, while legitimate requests affected by dependency failure must not disappear from the denominator merely because they failed. A correct policy denial is a valid governance outcome, not necessarily a service failure. This ratio is **not** a promise of calendar-time uptime.

#### Governance path latency boundaries

Conceptually, an invocation's observed elapsed time includes governance, upstream processing and remaining transport/serialization time. Real spans may overlap or nest. Do not add individual **p95** values together to infer the **p95** of the entire path. Record the measurement boundary and representative workloads. Ollama inference and human deliberation are separate phases and should not inflate core MCP governance overhead.

### Illustrative candidate numeric targets — **not accepted thresholds**

| Metric | Illustrative initial value | Status and calibration requirement |
|---|---|---|
| Governance decision availability | **99.5%** | **Provisional** healthy-dependency, controlled-window target; define eligible population and measurement duration. |
| Governed discovery p95 | **≤ 250 ms** | **Provisional** warm-stack, curated-registry workload. |
| Authorization decision p95 | **≤ 100 ms** | **Provisional** with required dependencies healthy; excludes human review. |
| Governance-added invocation overhead p95 | **≤ 300 ms** | **Provisional** no-approval workload; excludes target processing. |
| Deterministic governed handling success | **≥ 99.5%** | **Provisional** healthy local scenario mix; must define denominator and expected-denial treatment. |

These example numbers originate in the option evaluation and are preserved for planning, **not** adopted release gates. They must be calibrated to the chosen gateway, identity/policy and broker contracts, MCP transport, audit implementation, local host and representative test dataset. The benchmark record should include timestamp, versions, warmup, concurrency, sample count, host CPU/RAM, Ollama presence/load, latency distribution, measurement uncertainty and pass/fail interpretation. If measured baselines show the examples are inappropriate, revise them transparently rather than inventing an optimized claim.

### Recovery, availability and data-loss objectives

- Validate fault behavior for expired identity/delegation; unavailable identity/policy/credential services; approval timeout; PostgreSQL/audit failures; stalled MCP upstream; broker interruption; replay; and agent/gateway restarts.
- Never report an uncertain non-idempotent execution as confirmed success; do not blindly repeat it.
- **RTO** is measured for a specified recoverable scenario (e.g., application restart or database service restart with intact volume), not for arbitrary host loss.
- **RPO** requires an explicitly specified data-loss scenario and persistence/backup guarantee; do not assume zero loss or a target prior to ADR-10.04 decisions and validation.
- Do not invent universally applicable startup, recovery, memory, CPU or storage thresholds. Establish host-specific resource budgets and failure-specific recovery criteria after measurement.
- A correctly rejected protected request may be an availability degradation but must remain a security-correct behavior; report these concerns separately.

### Evidence and release qualification contract

Each relevant scenario should identify: requirement/use-case and security-invariant IDs; environment and configuration; verified principal/operation/resource context; input fixture classification; expected/actual result; trace/audit correlation; performance/host measurements where appropriate; and a clear **passed / failed / skipped / inconclusive** outcome. Do not include raw privileged credentials, tokens or unnecessary prompts/tool output in reports.

The four evidence families are:

1. **Security:** authorization rejection, request-bound approval, replay, credential isolation and actual bypass attempts.
2. **Functional/protocol:** supported lifecycle, discovery, invocation and accepted risk-path behavior.
3. **Reliability/performance:** fault injection, uncertain results, safe restart, measured latency/throughput and resource utilization.
4. **Operational:** reproducible initialization, controlled administration, teardown and recovery.

This ADR defines the evidence obligations; Domain 13 selects runnable fixtures, test boundaries, execution frequency, quantitative sampling methodology and artifact format. No tests or SLO measurements are claimed completed.

## Rationale

Option B provides inspectable engineering evidence for the product's central trust boundary while avoiding a false sense of production HA or a broad SRE program on one local host. It preserves hard correctness gates (for properties that should never be treated as tolerable percentile failures) and independently measures the performance/operational consequences of those controls. Deferring binding numeric values avoids optimizing speculative performance budgets before the application topology and benchmark conditions exist.

## Consequences, risks and mitigations

**Benefits:** security-first acceptance; meaningful separation of denial and outage; calibrated and reproducible latency/resource evidence; operational recovery claims grounded in scenarios; traceability from UC/FR/SEC to tests.

**Costs / risks:** measurement instrumentation and scenarios require engineering effort; cross-component latency is hard to attribute; small samples can make p99 unstable; host resource sharing can distort benchmarks; provisional numbers could be misread as contractual promises.

**Mitigations:** visibly mark all illustrative numbers as provisional; record workload and measurement boundaries; benchmark deterministic MCP clients separately from agent/Ollama variability; use dedicated security gates; version the eventual threshold decisions; disclose incomplete/negative evidence.

### Downstream decision consequences (not implementation choices)

| Slice / domain | Required consequence |
|---|---|
| **02.04–02.05** | Traceable identity/correlation and failure/consistency boundaries for measurable request outcomes. |
| **03.02–03.05** | Instrumentable validation, request pipeline, cancellation, concurrency and safe errors. |
| **04.02–04.08** | Protocol/version/capability compatibility matrix and deterministic conformance evidence. |
| **05.02, 05.06** | Observe Ollama dependency separately and evaluate prompt-injection security without relying solely on LLM behavior. |
| **06.01–06.04** | Measure identity validation cost and validate authorization context across expiry/failure. |
| **07.01–07.05** | Keep policy correctness mandatory; choose PDP topology, caching and degraded semantics later. |
| **08.01–08.05** | Measure/reconstruct approval and execution integrity, unknown outcomes and duplicate prevention. |
| **09.01–09.02** | Test Vault/credential failures and leakage controls. |
| **10.03–10.04** | Define state and audit durability/recovery, RTO/RPO scope and backup obligations. |
| **11.01–11.04** | Establish feasible container/host resource budgets and real bypass resistance. |
| **12.01–12.05** | Expose relevant SLIs and minimized correlated logs/traces/audit evidence. |
| **13.01–13.05** | Define deterministic suites, benchmark methodology, scenario evidence, thresholds and sign-off reporting. |

## Validation requirements

| ID | Scenario | Required evidence / pass condition |
|---|---|---|
| **V-01.05-01** | Mandatory security/adversarial test suite | Zero observed breaches of covered security invariants, no unresolved failing mandatory security cases. |
| **V-01.05-02** | Functional and negotiated MCP contract suite | Mandatory supported behavior is protocol-correct and accepted UC/FR contracts pass. |
| **V-01.05-03** | Discovery/authorization performance | p50/p95/p99 with defined intervals, warmup, host/workload conditions and sample sizes; evaluate against later-calibrated target. |
| **V-01.05-04** | Governance overhead measurement | Separate governance work from upstream tool time, human approval and Ollama inference. |
| **V-01.05-05** | Parallel controlled requests | Correct authorization/outcomes plus throughput, latency and resource observation at specified concurrency. |
| **V-01.05-06** | Identity/policy/credential/upstream/broker faults | Safe degraded behavior; rejected/uncertain states correctly represented without forbidden dispatch. |
| **V-01.05-07** | Stateful/stateless restart and selected recovery | Obligated state and authority persist or resolve correctly; record recovery interval and explicitly defined failure scope. |
| **V-01.05-08** | Full-stack resource profile | Container and host CPU/RAM/storage usage, including Ollama, recorded for startup, steady state and controlled load. |
| **V-01.05-09** | Mandatory audit coverage | Required actor, decision, approval, dispatch and outcome evidence is correlated and minimized for defined scenarios. |
| **V-01.05-10** | Operational reproducibility | Fresh initialization, re-provisioning, maintenance and recovery obey ADR-01.04, with attributable changes. |
| **V-01.05-11** | Agent vs deterministic client | Real agent demonstrates governed behavior; deterministic client independently verifies protocol/security properties. |
| **V-01.05-12** | Qualification report | Explicit passed/failed/skipped/inconclusive statuses, evidence references, limitations and calibration status; no unsupported SLO/HA claims. |

**Target approval checkpoint:** Before p95, availability, resource or recovery figures become a binding V1 acceptance gate, record representative baseline measurements and obtain explicit acceptance of calibrated targets. Security invariants and mandatory functional requirements are binding now.

---

# Cross-slice consistency, traceability and explicit non-decisions

## Interaction of accepted Domain 01 decisions

```mermaid
flowchart TD
    A[ADR-01.01 Accepted: bounded use cases UC-01–UC-08]
    B[ADR-01.02 Accepted: explicit actor boundaries]
    C[ADR-01.03 Accepted: FR-01–15 and SEC-01–14]
    D[ADR-01.04 Accepted: reproducible operation]
    E[ADR-01.05 Accepted: security gates and local quality model]
    F[Domains 02–12: architectural mechanisms still open]
    G[Domain 13: runnable validation and evidence]
    A --> D
    B --> D
    C --> D
    A --> E
    C --> E
    D --> E
    D --> F
    E --> F
    E --> G
    F --> G
```

## Traceability examples

| Accepted requirement / use case | Operational implication (01.04) | Quality/evidence implication (01.05) |
|---|---|---|
| **UC-01, FR-02** Governed discovery | Enroll/configure curated tools reproducibly | Correct exposure and measured discovery latency |
| **UC-02/03, FR-04/07/08, SEC-03/07** Protected invocation | Security readiness and valid execution boundary | Zero forbidden dispatch; measured decision and verification latency |
| **UC-04/05, FR-06, SEC-06** Approval integrity | Authorized reviewer workflow and restart-safe obligations | No modified, expired or replayed approval dispatch |
| **UC-06, FR-10/11, SEC-10** Uncertain outcomes | Explicit recovery and nondestructive restart | Fault evidence, no false success or unsafe duplicates |
| **UC-07, SEC-08/14** Bypass resistance | Container/host boundary is an operating prerequisite | Real direct/alternate-path tests, not diagram-only proof |
| **UC-08, FR-12/14, SEC-11** Incident evidence | Attributable operations and recoverable evidence | Audit completeness/correlation with minimized sensitive data |
| **FR-13** Governance administration | Usable authenticated, authorized interface (mechanism open) | Unauthorized change rejected; authorized change attributable |
| **FR-15, SEC-13** Independent security testing | Deterministic local fixtures and setup | Mandatory security gate independent of model cooperation |

## Explicit non-decisions register

The accepted choices **do not** decide any of the following:

1. **Deployment/process architecture (02/03):** control-plane versus data-plane deployment units, service count, modular monolith versus multiple services, internal contracts, request orchestration and background processing.
2. **MCP details (04):** transparent proxy versus curated virtual MCP server versus hybrid; protocol versions, lifecycle negotiation, transports, session behavior, optional resources/prompts/Tasks/sampling/elicitation or multi-round trips.
3. **Agent/inference design (05):** Ollama model, agent workflow, memory, autonomy, model tool selection, inference configuration or agent evaluation algorithm.
4. **Identity details (06):** Keycloak realm/client topology, OAuth/OIDC/token exchange, principal claims, machine authentication, token lifetime and delegation transport.
5. **Policy and registry details (07):** RBAC/ABAC expression, OPA architecture, caching/availability behavior, configuration rollout semantics, tool trust schema and risk taxonomy.
6. **Approval/execution details (08):** reviewer UI, approval state machine, canonical intent representation, authority-token format, single-use mechanism, dispatch architecture, retry/idempotency/unknown-outcome implementation.
7. **Secrets/state details (09/10):** Vault login, lease strategy, database schema, transactions, audit durability policy, retention, backup format, recovery algorithm and quantified RPO.
8. **Docker environment mechanics (11):** Compose file/profile layout, network segmentation, exposed ports, container privileges, host Ollama connectivity, exact isolation or resource limits.
9. **Telemetry implementation (12):** OTel collector/pipeline choices, Grafana dashboard definitions, audit schema, retention, alert thresholds and log storage.
10. **Test/CI implementation (13):** xUnit/Testcontainers fixtures, Python runner commands, exact suite allocation, load profile, benchmark instrumentation, CI stages and evidence artifact format.
11. **Binding quantitative targets (01.05 follow-up / 13):** the illustrative 99.5%, 250 ms, 100 ms and 300 ms values are **not** accepted targets; benchmark calibration, numerical RTO/RPO, host hardware budgets, SLO windows and sign-off thresholds remain open.
12. **Enterprise production claims:** no multitenant platform, continuous reconciliation controller, mandated administration portal, high-availability cluster, cloud resources, Kubernetes or whole-host failure tolerance.

## Change control and completion

- **Accepted as product decisions:** ADR-01.04 Option B and ADR-01.05 Option B on 2026-11-22, alongside previously accepted ADR-01.01–01.03 Option B choices.
- **Provisional only:** all illustrative numeric availability/performance targets until benchmark calibration and explicit later acceptance.
- **Not proven yet:** application functionality, operational recovery, security controls, protocol conformance or measured SLOs; these are engineering obligations, not test results.
- **Source authority:** ADR-000 v2 retains its `Proposed` document status and all fixed constraints/invariants. This record does not silently rewrite it or earlier accepted decisions.
- **Material changes:** revise/supersede the relevant numbered ADR explicitly rather than silently introducing choices in downstream code or documents.
- **Domain 01 completion:** all five Domain 01 slice choices have now been accepted at the product-contract level. The next dependency-driven evaluation can proceed to Domain 02, while the detailed quality baseline and implementation evidence are gathered in later domains.
