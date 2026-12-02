# INITIAL_PROMPT — Secure MCP Tool Governance & Execution Control Plane

## 1. Your assignment

You are the implementation agent for this repository. Act as a senior .NET backend, AI systems, distributed systems, DevSecOps and platform engineer. Build, integrate, run, test and document the complete **Secure MCP Tool Governance & Execution Control Plane** according to the project's already accepted architecture decisions. This is an implementation assignment, not another architecture brainstorming exercise. Produce working repository artifacts rather than merely proposing code or a roadmap.

The project has completed its architecture design: **13 domains, 63 accepted numbered ADR slices**. Implementation and runtime qualification are still outstanding. Do not confuse acceptance of an architectural decision with evidence that it works. The project owner retains architectural decision authority. Work independently on ordinary implementation details, but do not silently alter accepted decisions, weaken security requirements, replace selected technologies or invent new product scope.

## 2. Mandatory repository reading and source authority

Before changing code, locate the repository root, read `AGENTS.md` completely, inspect existing files and Git status, then read ADR-000 and every accepted slice listed below. Read complete normative decision sections, consequences, cross-slice contracts, validation requirements and qualification registers, not merely summaries. Apply any applicable nested repository instructions as well.

The suggested location for the supplied ADRs is `docs/adr/`. This is a placement convention, not an accepted architecture decision or an assumption about the existing checkout. Search recursively by exact filename if they are elsewhere; record resolved repository-relative paths. Do not move or rewrite supplied ADRs merely to fit the convention. If a document is missing, conflicting, or has multiple nonidentical copies, identify the affected slices and request resolution before implementing dependent security behavior. Continue unaffected work when safe. Do not fetch substitutes from the internet.

Interpret sources as follows:

- `AGENTS.md` governs engineering conduct, tests, commenting and finished-project documentation.
- ADR-000 v2 supplies the mission, fixed constraints, threat model, invariants and requirements catalogue. Its recorded status remains **Proposed**; its established constraints and invariants are binding.
- Accepted slice decisions supply the concrete architecture. Read consolidated records through their final completion sections: historical open-decision lists, older progress counts and superseded illustrative details are not current project status. Historical filenames may be provenance references, not missing required standalone documents.
- Normative accepted statements and explicit owner choices take precedence over examples, comparative ratings, hypothetical layouts, candidate settings and non-selected alternatives. Do not treat illustrative DTOs, paths, timings, schemas or metrics as finalized specifications.
- Resolve normal refinement of earlier open questions through the owning accepted later slice. If two binding requirements genuinely conflict, do not choose silently: state both references, impact, safe interim behavior and decision needed.
- Preserve original ADR files and `AGENTS.md`. Do not generate replacement ADRs or declare new architecture decisions accepted without owner authorization.

### 2.1 Required source map

| Record | Expected filename under `docs/adr/` | Coverage |
|---|---|---|
| ADR-000 | `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` | Charter, invariants and catalogue |
| ADR-01 | `ADR-01-domain-operational-model-quality-attributes.md` | 01.04–01.05 |
| ADR-01 | `ADR-01-domain-product-scope-requirements.md` | 01.01–01.03 |
| ADR-02 | `ADR-02-domain-system-architecture-communication-context-reliability.md` | 02.03–02.05 |
| ADR-02 | `ADR-02-domain-system-architecture-component-contracts.md` | 02.01–02.02 |
| ADR-03 | `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` | 03.01–03.05 |
| ADR-04 | `ADR-04-domain-mcp-protocol-integration-complete.md` | 04.01–04.08 |
| ADR-05 | `ADR-05-domain-ai-agent-local-inference-complete.md` | 05.01–05.06 |
| ADR-06 | `ADR-06-domain-identity-authentication-delegation-complete.md` | 06.01–06.04 |
| ADR-07 | `ADR-07-domain-authorization-policy-tool-governance-complete.md` | 07.01–07.05 |
| ADR-08 | `ADR-08-domain-approval-secure-execution-complete.md` | 08.01–08.05 |
| ADR-09 | `ADR-09-domain-secrets-credential-security-complete.md` | 09.01–09.02 |
| ADR-10 | `ADR-10-domain-database-state-persistence-complete.md` | 10.01–10.04 |
| ADR-11 | `ADR-11-domain-docker-deployment-network-security-complete.md` | 11.01–11.04 |
| ADR-12 | `ADR-12-domain-observability-logging-security-audit-complete.md` | 12.01–12.05 |
| ADR-13 | `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` | 13.01–13.05 |

The source inventory consists of 16 unique ADR files (charter plus 15 domain records) and `AGENTS.md`. The two Domain 01 and two Domain 02 batch records are all required. The merged Domain 03 record includes 03.04–03.05 despite its historical first-batch header. Do not count repeated copies of the same Domain 02 file as additional decisions.

## 3. Product mission and scope

Build reusable MCP-native infrastructure through which authenticated AI agents and eligible clients discover and request a curated set of protected capabilities. Trusted infrastructure, not model reasoning, controls permission, risk classification, review, execution, credentials, recovery and evidence. The demonstration agent and protected target tools prove the infrastructure; they are not the product itself.

The system must support UC-01–UC-08: governed discovery, permitted invocation, unauthorized invocation denial, high-risk human approval, approval misuse prevention, safe failures/uncertainty, bypass resistance, and correlated incident investigation. Implement the mandatory FR-01–FR-15 and SEC-01–SEC-14 from Domain 01 and all applicable validation requirements across every domain. Preserve their actual definitions; this overview does not replace them.

Use a small curated set of isolated representative read, mutation and approval-required operations. Derive exact tools, targets and fixtures from the ADRs; where they remain illustrative choose minimal safe synthetic targets. Never introduce arbitrary host shell, unrestricted infrastructure administration, public MCP federation or real production targets. No cloud services, Kubernetes, paid model APIs, inference gateway/model routing, general multi-agent platform, semantic quality monitoring or unnecessary portal. Do not add optional protocol capabilities beyond the accepted profiles.

## 4. Fixed platform and qualification obligations

| Area | Accepted baseline |
|---|---|
| Backend | .NET 10 / ASP.NET Core; SDK-integrated MCP endpoints and Minimal APIs for custom APIs |
| MCP | Official MCP C# SDK 2.x; primary 2026-07-28 protocol; conditional 2025-11-25 compatibility |
| Agent | Microsoft Agent Framework; single bounded agent with deterministic controller |
| Inference | Existing host-native Ollama, Gemma 4 E4B; verify installed model tag (candidate `gemma4:e4b`) |
| Identity | Keycloak OIDC and OAuth Client Credentials |
| Authorization | OPA and application-level policies; modular Rego and versioned bundles |
| Persistence | `postgres:19.0`, EF Core 10/Npgsql and selective parameterized SQL |
| Secrets | `hashicorp/vault:2.2.2` Community Edition; persistent server mode |
| Deployment | Unified modular Docker Compose; every runtime workload except Ollama containerized |
| Observability | OpenTelemetry, Jaeger v2, Prometheus, Grafana, Serilog, Loki; separate durable security audit |
| Verification | xUnit, Testcontainers, independent MCP harness and Python scenario runner |
| Automation | Trusted Python operational tooling; no agent-accessible orchestration privileges |

Treat the selected versions as owner-approved constraints, not proof of availability or compatibility. Before relying on them, verify exact official package versions, protocol/extension support, image tags/digests, platform architecture, Keycloak database support, EF/Npgsql compatibility, model structured function calling and telemetry integrations. Pin reproducible versions; avoid mutable `latest` tags. Do not silently downgrade or substitute unavailable dependencies. Report evidence and a concrete resolution proposal for any compatibility blocker. Use official technical references when needed for implementation, not as permission to change architecture. Runtime must remain local; downloading public dependencies during build is distinct from requiring external services at runtime.

The target environment includes Windows, Docker Desktop and WSL2; inspect the actual available environment and qualify supported host behavior. Do not pretend Linux-host assumptions prove Windows/Docker Desktop isolation. Do not containerize Ollama, pull a different model without authorization, or open the host inference endpoint broadly for convenience. Additional libraries/services require recorded architectural justification and local resource-cost evaluation; no new mandatory infrastructure without owner approval. Loki is already explicitly accepted.

## 5. Architectural orientation

The three distinct core application deployments are MCP Governance Gateway, Governance Service and Secure Execution Broker. The agent and protected MCP servers are separate workloads, not extra governance microservices. The diagram is a logical responsibility view; consult the slices for exact interactions and trust boundaries.

```mermaid
flowchart LR
    H[Human requester] --> A[Bounded demonstration agent]
    A <--> O[Host-native Ollama]
    C[Independent MCP client] --> G[MCP Gateway]
    A --> G
    G --> S[Governance Service]
    R[Authorized reviewer] --> S
    S --> P[OPA policy evaluation]
    S --> B[Secure Execution Broker]
    B --> M[Protected MCP servers]
    B --> V[Vault]
    S --> D[(Governance-owned state)]
    B --> E[(Broker-owned state)]
    K[Keycloak] -. identity .-> G
    K -. identity .-> S
    K -. identity .-> B
    G -. diagnostics .-> T[Observability stack]
    S -. diagnostics .-> T
    B -. diagnostics .-> T
```

The diagram does not grant network access or specify all authentication/verification calls. Domain 11 owns connectivity. The agent can answer ordinary non-tool conversations via Ollama without invoking the Gateway. Neither model content nor client metadata is trusted authority.

### Gateway and backend boundaries — Domains 02–03

- Gateway is a lightweight modular virtual MCP server, not a transparent upstream proxy. It handles protocol admission, validated context, governed discovery/invocation and outcome mapping. It does not hold protected target credentials or own approvals or execution authority.
- Governance is a modular monolith owning registry, policy coordination, risk, review, delegation, constrained execution authority and administrative workflows. Use explicit capability modules with controlled ownership; prefer in-process calls for co-located responsibilities.
- Broker is a separate security-oriented modular application that independently verifies authority, admits durable execution work, acquires scoped credentials, originates protected upstream MCP requests and records outcomes. All dispatch routes pass through the common enforced pipeline.
- Use authenticated versioned HTTP/JSON DTO contracts internally, bounded immediate calls and lifecycle-oriented interactions. Do not expose private domain entities or allow cross-owner state mutation. Keep security, operation, protocol and trace identifiers distinct.
- Use selective dependency inversion, feature-oriented organization, explicit command handlers, selective CQRS and native hosted workers with PostgreSQL-backed durable responsibility where required. Avoid uniform unnecessary layers, generic dispatch paths, extra brokers or workflow engines. Apply typed errors, limits, deadlines, cancellation and operation-specific resilience. A lost HTTP connection is not evidence that a durable operation stopped.

### MCP integration — Domain 04

Implement SDK-native virtual server and independent Broker-side MCP clients, curated revisioned enrollment and contextual discovery. Enforce supported version-specific capabilities separately at each boundary. Qualify stateless Streamable HTTP, bounded modern Tasks and MRTR (multi-round-trip requests) with non-sensitive pre-execution form elicitation. Preserve ordinary compatible paths as specified. Expose only authorized bounded platform-owned read-only resources; no arbitrary upstream resources, prompts, dynamic resource templates or optional subscriptions initially. No runtime stdio, legacy SSE fallback, sampling, roots or URL elicitation. Clarification is not human approval. Do not implement a competing JSON-RPC parser or advertise unsupported extensions. Verify wire behavior independently of SDK happy-path tests.

### Agent behavior — Domain 05

Use a single Microsoft Agent Framework agent with an application-owned native Ollama adapter and `IChatClient` abstraction. The deterministic controller governs run budgets, tool registration and calls, lifecycle references, clarification and outcomes. Discover eligible tools dynamically through the Gateway; map them deterministically to model functions. Keep bounded authenticated-context-scoped session memory with selective lifecycle reference persistence; memory is never a grant of authority. Separate model proposals from deterministic admission and prevent uncontrolled retries, hidden alternate tools, fabricated outcomes and secret exposure. Test actual Gemma behavior separately from deterministic platform enforcement. No model-generated approval or authorization can be accepted.

### Identity and governance — Domains 06–07

Use issuer-qualified stable human identity, normalized multi-principal context and distinct Keycloak workload identities with audience-scoped client credentials. Governance owns bounded delegation. Validate JWTs locally with applicable risk-aware authoritative current identity checks; do not conflate workload authentication with delegated permission. Keep tokens and bootstrap credentials outside prompts and model-visible state.

Combine RBAC and ABAC with trusted resource and argument constraints and explicit delegation ceilings. One OPA PDP with distributed application PEPs, including independent Broker verification and applicable direct evaluation. Use modular versioned Rego bundles, controlled activation, authoritative dynamic context and revisioned enrollment/trust lifecycle with reconciliation and quarantine. Do not cache reusable positive invocation decisions. Unknown mandatory obligations or invalid decision contracts block progression. Deterministic risk classification governs review obligations; unauthorized/prohibited requests cannot become allowed by approval.

### Approval, authority and execution — Domain 08

Implement a durable Governance-owned review state machine with contextual reviewer authorization, separation of duties and one independently eligible reviewer for V1. High-risk operations require human review; other eligible operations require it when policy imposes it. Bind review to immutable validated intent and bounded validity. Canonicalize using the accepted versioned deterministic JSON representation and SHA-256 digest; do not invent incompatible encodings across components.

Establish short-lived authoritative stateful single-use execution authorization. Broker independently verifies actual intent and applicable current authority, and consumes it atomically through the authenticated Governance owner contract. No caller-controlled approval flags, bearer identifiers as sole authority, or Broker direct writes to Governance authority. Use the accepted common Broker pipeline for immediate and durable execution, operation-specific idempotency and recovery. Separate effect, result, delivery and credential cleanup semantics. Never claim exactly-once external side effects merely because a database transition is atomic. Never blindly retry a potentially completed non-idempotent operation.

### Credentials and persistence — Domains 09–10

Broker obtains a dedicated Vault-audience JWT through Keycloak and authenticates directly to scoped Vault roles. Use restricted secret files for bootstrap, independently scoped memory-held Vault sessions, trusted credential profiles and just-in-time downstream acquisition. Support scoped static and qualified dynamic credentials, rotation, lease handling and revocation as specified. Track cleanup separately from effect. No arbitrary secret paths, agent-held downstream credentials or secret leakage into logs, traces, persistence or results. Vault runs in normal persistent single-node Raft mode with local CA TLS, manual Shamir unseal, audit enabled and bootstrap-only root token revoked after initialization. Do not automate unseal by storing keys or use dev mode as integrated proof.

Use one PostgreSQL instance, separate Keycloak database, owner-aligned Governance and Broker schemas, scoped runtime roles and separate migration privileges. Use relational authoritative state, immutable revisions/intent, bounded structured JSONB, owner-local atomic transitions and append-oriented evidence. Implement durable idempotent cross-owner handoff, safe work claims, reconciliation and restore interlocks. Do not use distributed transactions or full event sourcing as shortcuts. Coordinated backup, restore and replay-safe recovery are mandatory as defined by ADR-10.04; restored state must not silently permit consumed authority or previously dispatched work to execute again.

### Deployment and operations — Domain 11

Use independent multi-stage workload images, modular Compose definitions composing one effective project, versioned non-secret configuration, scoped secret mounts, persistent volumes and Python lifecycle tooling. Validate the resolved Compose model and actual runtime connectivity. Derive default-deny network membership, egress and host access from required communication; a shared Docker network is not directional access control. Do not mount Docker sockets, host administrative paths or privileged credentials into agent workloads; use least privilege, non-root and other hardening where qualified. Keep protected endpoints inaccessible from agent/alternate paths in the accepted threat model. Verify host integration, TLS trust, DNS, port publication, resource budgets and actual limits. Differentiate process health, operational readiness and security readiness. Preserve state on normal shutdown; destructive reset is explicit, scoped and authorized.

### Operational evidence — Domain 12

Use automatic plus semantic OpenTelemetry spans with lifecycle-aware context and direct OTLP to Jaeger v2, direct application OTLP metrics and native infrastructure scraping for Prometheus, Serilog structured JSON and bounded Docker-local logging plus asynchronous direct Loki integration. No mandatory collector or logging agent unless newly authorized. Instrument path-specific RED/golden signals and governance lifecycle behavior; keep sensitive fields and high-cardinality identifiers out of metric labels. Grafana dashboards and native alerting must support real investigation. Separate optional diagnostic telemetry from required security evidence. Implement transactional owner-local audit, tamper-evident chains and protected signed checkpoints with the accepted key lifecycle, verification and recovery semantics. A trace is not proof of effect; an audit chain alone is not immutable against a privileged host administrator.

## 6. Non-negotiable security and correctness invariants

| ID | Enforcement obligation |
|---|---|
| INV-01 | No model-derived authority; prompts, tool outputs and caller assertions do not grant permission. |
| INV-02 | Validate principal and applicable delegated context at protected boundaries. |
| INV-03 | Least privilege across applicable user, client, agent, operation, resource and contextual restrictions. |
| INV-04 | Deny by default; missing/invalid/unsupported authorization never falls through to execution. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Approval binds exact immutable request intent and bounded validity. |
| INV-07 | Independent Broker verification before protected dispatch. |
| INV-08 | Testable bypass resistance within the accepted threat model. |
| INV-09 | Credential separation and intended recipient/audience/scope. |
| INV-10 | Explicit uncertainty, safe retries and no fabricated success. |
| INV-11 | Correlated minimized audit evidence without secret disclosure. |
| INV-12 | Correct supported/negotiated MCP behavior. |
| INV-13 | Independent deterministic adversarial validation. |
| INV-14 | Explicit host trust boundary; no containment claim against compromised host, privileged administrator or kernel. |

Single-host Docker Compose is not HA. Agent-side guardrails, Docker networks, module boundaries and test coverage are not security proofs. Mandatory pre-dispatch controls and evidence fail closed. Post-dispatch failures cannot undo an external effect; preserve uncertainty or reconcile authoritative evidence. Apply dependency-specific degradation rather than blanket failure or blanket allow.

## 7. Execution workflow for the implementation agent

The following is a suggested dependency-aware work sequence, not a new architectural decision or a public documentation structure. Adjust sequencing when actual dependencies require it. Implement in coherent, verifiable increments; do not stop after scaffolding or planning. Do not require owner approval for routine implementation details within accepted boundaries.

1. **Repository discovery and decision intake:** read all source records; map every numbered slice and its requirements to implementation ownership and evidence. Inspect available toolchain, Docker runtime, host model and existing work. Identify missing materials, conflicts and qualification risks before code changes.
2. **Foundation and dependency qualification:** establish buildable solution, explicit dependency boundaries, shared contract conventions, version pins, configuration validation, and minimal reproducible Compose/provisioning foundations. Qualify security-critical versions and protocol features using small actual checks; avoid committing experimental placeholders as final components.
3. **Identity, persistence and policy foundation:** establish Keycloak principals/clients, local trust, PostgreSQL ownership/migrations, durable models, OPA bundles and typed policy decisions, registry/revision and delegation contracts. Build real negative-path checks alongside these controls.
4. **Secure vertical slice:** connect virtual Gateway discovery and invocation through Governance and Broker to an isolated protected read tool with real identity, current policy, independent admission, scoped credentials and durable audit. Verify allow and deny using a deterministic client before adding model dependence. Do not provide a temporary bypass endpoint.
5. **Lifecycle and risk expansion:** implement review, canonical intent, single-use authority, durable workers, handoff, mutation, idempotency, uncertainty, safe restart/recovery, lifecycle authorization, Tasks/MRTR and version profiles. Build representative fault cases and check independent target effects.
6. **Agent integration:** connect existing host Ollama through the controlled adapter; implement bounded context, dynamic catalog and deterministic controller. Qualify native function calls, denial/pending/unknown handling and behavioral scenarios separately.
7. **Integrated operations and evidence:** finish actual network containment, hardening, lifecycle automation, backups/restore, audit integrity/checkpoints, telemetry, dashboards, alerts, and scenario runner. Incorporate required instrumentation and evidence from the first implementation increment, not only here.
8. **Qualification and documentation:** run all applicable automated/operational checks, adversarial and recovery cases, measure local performance, report gaps, then perform the dedicated finished-project documentation pass required by `AGENTS.md`.

Maintain a private working checklist or a clearly separate engineering evidence location as needed for continuity; do not turn README or finished documentation into phase reports. Re-read the relevant ADRs before editing an affected module. For each change, identify owning slices, dependent contracts and required checks. Run the cheapest relevant tests during development and broader suites at integration boundaries. Record actual commands and sanitized results. Do not delete existing unrelated work, rewrite Git history, publish remotely, modify global host security settings, or run destructive cleanup without explicit authorization. Never modify host data or unrelated containers to make tests pass.

## 8. Testing and qualification contract — Domain 13 and AGENTS.md

Use many meaningful unit tests, moderate real-dependency integration tests, a small number of component/API tests and very few critical end-to-end tests; these are preferences, not quotas. Choose the cheapest reliable layer and avoid duplicated coverage unless each test protects a distinct failure mechanism. Use deterministic fixtures, clear Arrange-Act-Assert structure, bounded waits and reusable isolated Testcontainers infrastructure where practical. Do not mock away the database, IAM, policy, Vault or protocol boundary when its real behavior is the subject of the test. Keep operational tests focused on real deployed behavior rather than artificial configuration-file unit tests.

Mandatory evidence includes the accepted validation registers across all 63 slices, not just the following representative checks:

- Contract and protocol: supported versions, stateless transport, capability restrictions, SDK interoperability and independent wire-level assertions, malformed/unsupported messages, lifecycle ownership and internal contract versioning.
- Identity and policy: wrong issuer/audience, invalid/expired tokens, workload impersonation, delegation scope, changed policy/trust, untrusted arguments/targets, unknown obligations and dependency outages.
- Approval and dispatch: unauthorized reviewer, self-review where forbidden, rejection/expiry, modified intent, replay, competing consumption and direct Broker request without valid independent authority. Assert that denial means no protected effect using independent target observations.
- Recovery: duplicate submissions, crash windows, canceled connections, uncertain downstream results, bounded retries, durable worker recovery, restore interlocks, revoked credentials and incomplete cleanup. Do not classify an unknown outcome as successful or safely repeatable.
- Bypass: direct protected endpoint access, alternate host/target interfaces, credential paths, Docker/control access and relevant effective network/privilege checks from actual workload contexts.
- Audit and observability: required transactional evidence, correlation, protected checkpoints, tamper detection, redaction, access control, bounded telemetry loss and functional dashboards/alerts.
- Agent: prompt injection, forged role/approval, malformed tool call, repeated mutation, secret request and incorrect success reporting. Measure model behavior separately; deterministic enforcement tests must pass without Ollama.

Implement the modular trusted Python scenario runner in ADR-13.05 with typed versioned scenario definitions, code-owned approved handlers, preflight, owned-environment checks, confirmed fault observation, bounded synchronization, recovery and cleanup even on handled interruption. No arbitrary executable scenario parameters or agent Docker privileges. Track assertion verdict and cleanup independently. Produce sanitized run manifests, exact versions/configuration, scenario revision, expected/observed outcomes, independent effects, correlation and checksums as specified. Separate pass, fail, blocked, skipped, not run and inconclusive. Preserve evidence gaps visibly. Do not claim tests passed when they were not run.

Calibrate performance with documented workload, environment, warmup, sample size, latency distribution, throughput, errors, resources and generator limitations. Separate inference, human deliberation and target processing from core governance measurements as applicable. Separate expected denials, pending, accepted, unknown and completed effects. Numeric SLO/RTO/RPO and resource thresholds remain provisional until measured and explicitly approved. Security/protocol correctness are hard gates regardless of performance. No fabricated metrics, certification, production readiness or high-availability claims.

## 9. Repository quality and documentation

Respect `AGENTS.md` in full. Keep names clear, methods focused, modules cohesive, and shared abstractions limited to real needs. Use normal concise file-purpose and non-obvious behavior comments, not XML documentation blocks. Explain why a security check, failure-handling path or cross-component interaction exists. Do not comment obvious assignments or every line. Never commit secrets, tokens, keys, sensitive evidence, local volume contents or generated build output; use sanitized example configuration and appropriate ignore rules.

A possible repository organization is `src/` for applications and contracts, `tests/` for focused test projects, `deploy/` for Compose and infrastructure configuration, `scripts/` for trusted Python operations, `docs/adr/` for supplied decisions, `docs/` for finished documentation and a separate evidence output location. This is illustrative: adapt to the existing repository and actual accepted module rules rather than mandating directory names, project counts or uniform templates.

After implementation and relevant runtime verification, create/update root README with badges, problem, features, stack, architecture, prerequisites, setup, run, test, shutdown/cleanup, limitations and deeper links. Create meaningful detailed `/docs` pages covering actual architecture, trust boundaries, protocol, agent, identity/delegation, policy, registry, approvals, execution, credential lifecycle, persistence, recovery, Compose/networking, hardening, operations, audit, observability, testing, evidence and production considerations as justified by the implemented system. Use accurate Mermaid diagrams and runnable commands. Keep ADRs as historical design records, not proof of implementation.

`AGENTS.md` contains both a meaningful-document-only rule and an ambiguous “at least 20 or 25 document files” minimum. Preserve both instructions: plan a useful documentation set within this substantial project's natural scope, aim for 25 distinct substantive finished-project pages if justified, and flag any unresolved quota conflict to the owner instead of padding with duplicates or empty pages. This is a working interpretation, not a rewrite of the policy. Domain 13 references an earlier `CLAUDE.md`; use the actual supplied `AGENTS.md` as the current repository instruction and flag any substantive differences if both files are present.

Do not publish roadmap phases, progress summaries or agent activity in finished documentation. Do not claim planned features are implemented. Separate current verified capabilities, local simplifications and production recommendations. Verify commands, paths, links and diagrams against the final repository and running system. Preserve generated evidence separately from explanatory documentation.

## 10. Definition of done and final handoff

The deliverable is a runnable, reproducible, locally deployed implementation of the accepted product, with real security enforcement and verifiable evidence. A successful compile, running containers, model demo or passing unit tests alone is insufficient.

Before declaring complete, verify:

- Every accepted slice is traced to code/configuration and its applicable validation evidence; all mandatory requirements and security/protocol gates pass.
- Actual local deployment, provisioning, security readiness, governed use cases, scoped credential handling, recovery and safe teardown work as specified.
- All relevant test layers and required operational checks have actually run and passed; unresolved mandatory failures or unavailable environments prevent a full qualification claim.
- Required measurements are collected with methodology; unapproved numerical targets are clearly provisional.
- README/docs match actual verified behavior, commands and limitations; no secrets or unsupported claims are present.

Return a concise final engineering handoff with implemented capabilities, key repository paths, actual commands and test results, evidence locations, remaining qualification gaps, limitations, and owner decisions needed. Distinguish completed implementation from blocked validation. If an environment lacks Docker, Ollama, image access or host security prerequisites, do what can safely be done and report exactly what could not be verified and how to reproduce the checks. Do not weaken tests or security to obtain a green result.

## 11. First action

Begin by reading the repository instructions and all source records, confirming the complete 63-slice inventory and identifying the actual checkout state. Provide a concise dependency-aware implementation plan and initial qualification risks, then proceed with implementation in the same working session wherever your tools permit. Do not merely return an architecture essay or wait for approval of ordinary coding choices. Ask for explicit decisions only when required to resolve a material conflict, accepted constraint change, unsupported dependency, or privileged/destructive action. Keep protected operations fail-closed until their required controls are in place.

## Appendix A — Slice navigation index

The following index is a navigation aid extracted from the supplied ADR headings and selected-option lines. Read the complete owning records for normative requirements. No index entry alone defines the full contract.

| Slice | Topic | Accepted selection (source wording) |
|---|---|---|
| 01.04 | Operational Model, Deployment Environments, Lifecycle & Administrative Workflows | Option B — Declarative, Reproducible Local Operations with Controlled Administrative Workflows |
| 01.05 | Quality Attributes, SLOs, Reliability Targets & Acceptance Criteria | Option B — Risk-Tiered Quality Attributes with Security Gates and Measurable Local SLOs |
| 01.01 | Product Boundaries, Primary Use Cases & Explicit Non-Goals | Option B — Bounded Governance Product with Representative Workflows |
| 01.02 | Actors, User Personas, Agent Principals & Administrator Responsibilities | Option B — Explicit Human, Agent, Client and Workload Identity Model |
| 01.03 | Functional Capabilities & Security Requirements | Option B — Risk-Driven Functional Capability Baseline |
| 02.03 | Component Communication, Internal APIs & Contract Versioning | Option C — Hybrid Request–Response Communication with Lifecycle-Oriented Contracts |
| 02.04 | Request Identity, Correlation, Context Propagation & Ownership | Option B — Layered Request Identity with Explicit Trusted Context |
| 02.05 | Failure Domains, Dependency Behavior & Consistency Guarantees | Option B — Dependency-Aware Fail-Safe Architecture with Risk-Tiered Consistency |
| 02.01 | System Decomposition & Deployment Topology | Option B — Hybrid Trust-Boundary-Aligned Deployment |
| 02.02 | Governance Control Plane vs. Execution Data Plane Responsibilities | Option B — Explicit Governance Authority with Independent Execution Enforcement |
| 03.01 | Application Structure: Modular Monolith, Independently Deployed Services or Hybrid | Option B — Hybrid Deployment with Responsibility-Aligned Modular Applications |
| 03.02 | Gateway Request-Processing Pipeline, ASP.NET Core Middleware & Endpoint Architecture | Option B — Layered Protocol-Aware Request Pipeline |
| 03.03 | Application Modules, Domain Boundaries, Service Interfaces & Dependency Rules | Option B — Explicit Capability-Oriented Modules with Selective Dependency Inversion |
| 03.04 | Commands, Execution Orchestration, Background Workers & Asynchronous Processing | Option B — Hybrid Command-Driven Orchestration with Durable Lifecycle Processing |
| 03.05 | Error Handling, Validation, Concurrency, Cancellation & Configuration Conventions | Option B — Layered Validation, Explicit Outcomes & Risk-Aware Execution Controls |
| 04.01 | MCP Gateway Model: Transparent Proxy, Virtual MCP Server or Hybrid | Option B — Governed Virtual MCP Server with Independent Broker-Side MCP Client Integration |
| 04.02 | Protocol Lifecycle, Version Negotiation & Capability Filtering | Option B — Bounded Version Compatibility with Explicit Capability Profiles and Shared Governance Enforcement |
| 04.03 | Tool Registration, Discovery, Metadata, Schema Validation & Tool Design | Option B — Registry-Centric Curated Enrollment with Controlled Upstream Discovery and Approved Tool Contracts |
| 04.04 | Resource Exposure, Context Modeling, Prompts & Supported Capability Boundaries | Option B — Tool-Centric Gateway with Bounded, Authorized Read-Only Context Exposure |
| 04.05 | Tool Invocation Routing, Argument Inspection, Result Validation & Response Handling | Option B — Layered Governed Invocation Pipeline with Selective Tool-Specific Semantic and Result Adapters |
| 04.06 | Transports, Sessions, Stateless/Stateful Behavior & Connection Management | A — Stateless Streamable HTTP with Managed Connections and Bounded Legacy Compatibility |
| 04.07 | Tasks Extension, Asynchronous Tool Operations & Lifecycle Management | B — Bounded Modern MCP Tasks Integration with Durable Application Ownership |
| 04.08 | Multi-Round-Trip Requests, Sampling, Elicitation & Client-Originated Interactions | B — Bounded Modern MRTR with Pre-Execution Elicitation and Explicit Interaction Boundaries |
| 05.01 | Demonstration Agent Topology, Responsibilities & Autonomy Boundaries | B — Single Bounded Agent with a Deterministic Application Controller |
| 05.02 | Ollama Integration, Model Selection, Function Calling & Inference Configuration | B — Native Ollama Integration through an Application-Owned Inference Adapter |
| 05.03 | Tool Selection, MCP Interoperability & Execution-Request Contracts | B — Dynamic Governed Tool Catalog with a Controlled MCP Invocation Adapter |
| 05.04 | Agent Memory, Session State, Contextual Data & Persistence Boundaries | B — Bounded Session Memory with Selective Lifecycle Reference Persistence |
| 05.05 | Planning, Reasoning, Deterministic Workflows & Human-Interaction Design | B — Hybrid Reasoning with Deterministic Workflow Control |
| 05.06 | Agent-Side Guardrails, Untrusted Content Handling & Behavioral Security Evaluation | B — Layered Deterministic Guardrails with Independent Behavioral Evaluation |
| 06.01 | User Authentication, Identity Claims & Principal Modeling | B — OIDC Authentication with a Normalized Multi-Principal Identity Model |
| 06.02 | Agent Identity, Service Authentication & Workload Credentials | B — Keycloak-Centric Workload Identity with OAuth Client Credentials |
| 06.03 | Delegated Authorization, Token Exchange & Credential Propagation | B — Application-Owned Bounded Delegation with Independent Workload Authentication |
| 06.04 | Authentication Middleware, Token Validation, Audience Boundaries & Session Lifecycle | B — Hybrid Local JWT Validation with Risk-Aware Online Revalidation |
| 07.01 | Authorization Model: RBAC, ABAC, Resource Constraints & Contextual Permissions | B — Hybrid RBAC + ABAC with Resource-Scoped Delegated Authorization |
| 07.02 | Policy Decision Point / Policy Enforcement Point Architecture | B — Centralized OPA PDP with Distributed Application PEPs |
| 07.03 | Policy Representation, Versioning, Distribution & Evaluation | B — Versioned Policy-as-Code with Authoritative Runtime Context and Controlled Activation |
| 07.04 | Tool Registry Trust Lifecycle, Ownership, Capability Exposure & Metadata Integrity | B — Revisioned Trust Lifecycle with Controlled Reconciliation and Quarantine |
| 07.05 | Risk Classification, Allow/Deny/Approval-Required Decisions & Enforcement Guarantees | B — Deterministic Contextual Risk Classification with Mandatory Policy Obligations |
| 08.01 | Human Approval Lifecycle, Authorization Authority & Reviewer Constraints | B — Policy-Driven Durable Approval State Machine with Contextual Reviewer Authorization |
| 08.02 | Execution Request Identity, Integrity, Expiration & Single-Use Authorization | B — Canonical Request Digest with Stateful Single-Use Execution Authorization |
| 08.03 | Secure Execution Broker Architecture, Request Dispatch & Target Invocation | B — Modular Secure Execution Pipeline with Hybrid Immediate and Durable Dispatch |
| 08.04 | Execution Concurrency, Idempotency, Retries, Cancellation & Failure Recovery | B — Risk-Aware Durable Execution with Operation-Specific Idempotency and Recovery |
| 08.05 | Results, Execution Evidence, Approval-to-Execution Binding & Terminal States | B — Evidence-Based Execution Lifecycle with Separate Effect, Result and Delivery Semantics |
| 09.01 | Vault Integration, Authentication, Secret Ownership & Credential Boundaries | B — Keycloak-Backed Vault JWT Authentication with Direct Application Integration |
| 09.02 | Scoped Credentials, Credential Acquisition, Rotation, Revocation & Secret Exposure Prevention | B — Hybrid Credential Lifecycle with Just-in-Time Acquisition, Scoped Credentials and Lease-Aware Revocation |
| 10.01 | Database Ownership, Schemas, Entity Boundaries & Data Access Strategy | B — Ownership-Aligned Multi-Schema Persistence with Hybrid Data Access |
| 10.02 | Tool Registry, Policies, Approvals & Execution History Data Models | B — Revisioned Relational Core with Structured JSONB & Lifecycle Evidence |
| 10.03 | Transaction Boundaries, Durable State Transitions & Concurrency Consistency | Option B — Risk-Tiered Transactional Consistency with Durable Idempotent Handoff |
| 10.04 | Retention, Migrations, Recovery, Backup & Data Lifecycle | Option B — Controlled Database Lifecycle with Coordinated Backups and Replay-Safe Recovery |
| 11.01 | Docker Compose Topology, Service Packaging, Environment Configuration & Lifecycle | B — Modular Compose Architecture with Unified Lifecycle Management |
| 11.02 | Docker Network Segmentation, Service Exposure, Egress Restrictions & Gateway Bypass Resistance | B — Trust-Boundary-Aligned Network Segmentation with Default-Deny Connectivity |
| 11.03 | Container Privileges, Filesystem Isolation, Runtime Hardening & Host Attack Surface | B — Risk-Tiered Least-Privilege Container Hardening |
| 11.04 | Ollama Host Connectivity, Local Dependency Management & Resource Allocation | B — Constrained Native Host Integration with Coordinated Resource Governance |
| 12.01 | OpenTelemetry Instrumentation, Trace Propagation & Distributed Context | B — Hybrid Automatic and Semantic OpenTelemetry Instrumentation with Lifecycle-Aware Context Propagation and Direct OTLP Export |
| 12.02 | Operational Metrics, RED/Golden Signals, SLOs & Monitoring Coverage | B — Layered Operational and Governance-Aware Metrics Architecture with Path-Specific SLIs, Provisional SLOs and Independent Security Acceptance Gates |
| 12.03 | Structured Application Logging, Serilog Integration & Log Collection | B — Centralized Structured Application Logging with Serilog, Bounded Docker-Native Logging and Direct Loki Integration |
| 12.04 | Security Audit Event Contracts, Evidence Integrity, Retention & Trace Correlation | Option B — Transactional Owner-Local Security Audit with Versioned Event Contracts, Tamper-Evident Evidence Chains, Protected Checkpoints and Lifecycle-Aware Retention |
| 12.05 | Grafana Dashboards, Alerting, Incident Diagnostics & Operational Scenarios | Option B — Governance-Aware Operational Dashboards with Repository-Provisioned Grafana, Native Alerting, Correlated Incident Diagnostics and Deterministic Operational Scenarios |
| 13.01 | Test Architecture, Test Boundaries, Fixtures & Environment Strategy | Option B — Risk-Tiered Layered Test Architecture with Selective Real Infrastructure |
| 13.02 | Unit, Component & Integration Testing Using xUnit and Testcontainers | Option B — Behavior-Oriented Unit, Component and Selective Real-Dependency Integration Testing |
| 13.03 | MCP Protocol Conformance, Interoperability & Contract Validation | Option B — Specification-Driven MCP Conformance and Interoperability Testing |
| 13.04 | Security Testing, Prompt Injection, Authorization Bypass & Adversarial Behavior | B — Threat-Driven Layered Adversarial Validation with Independent Deterministic Enforcement Tests, Deployment Containment Verification and Bounded Real-Model Behavioral Evaluation |
| 13.05 | Python Scenario Runner, Fault Injection, Performance Tests & Reproducible Evidence | B — Modular Python Scenario Runner with Typed Scenario Definitions, Controlled Fault Injection, Calibrated Performance Testing and Reproducible Evidence Packages |

## Project-Specific Agent Skills

The repository includes specialized engineering skills under its agent-specific skills directory.

Use applicable skills when implementing, reviewing, testing, debugging or qualifying project functionality.

Before performing a substantial engineering task:

1. Identify the applicable architectural decisions.
2. Identify the relevant project skills.
3. Read the necessary skill instructions.
4. Consult the authoritative ADR slices.
5. Implement and verify the required behavior.

Load only skills relevant to the current task. Do not load every skill into context unnecessarily.

Skills provide implementation and verification procedures. They do not introduce new architectural decisions, override accepted ADRs, grant runtime permissions or replace AGENTS.md.

If a skill conflicts with an accepted ADR or repository-wide requirement, identify the conflict and preserve the authoritative architectural and engineering constraints.

Do not install external skills or introduce new privileged automation without explicit justification and project-owner approval.