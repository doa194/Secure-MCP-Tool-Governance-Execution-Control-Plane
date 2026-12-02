# ADR-13 — Testing, Security Validation & Engineering Evidence (Complete Domain Record)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — all five Domain 13 decisions  
> **Decision owner:** Project owner  
> **Completion date:** 2026-11-28  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants binding)  
> **Implementation:** Architecture accepted; implementation and qualification outstanding  
> **Consolidation:** Original ADR-13.01–13.03 record copied byte-for-byte, followed by newly accepted ADR-13.04–13.05.

## Current authoritative decision index

| Slice | Option | Decision | Record |
|---|---|---|---|
| 13.01 | B | Risk-Tiered Layered Test Architecture | Part I |
| 13.02 | B | Behavior-Oriented Unit, Component and Selective Real-Dependency Integration Testing | Part I |
| 13.03 | B | Specification-Driven MCP Conformance and Interoperability Testing | Part I |
| 13.04 | B | Threat-Driven Layered Adversarial Validation | Part II |
| 13.05 | B | Modular Python Scenario Runner and Reproducible Evidence Architecture | Part II |

**Reading rule:** Part I reproduces the original source exactly, including historical headers, open-decision lists, references, qualification and progress statements. These describe the original acceptance point. The current index and Part III establish final status. Retain the original batch in version history if retiring its separate repository copy.

**Architecture register:** 63 of 63 slices accepted; all thirteen domains complete. No implementation or test success is implied.

---

# Part I — Original accepted batch ADR-13.01–13.03 (verbatim)

# ADR-13 — Testing, Security Validation & Engineering Evidence (Batch 13.01–13.03)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — project owner selected the recommended B/B/B options, with compatibility review against supplied `CLAUDE.md`  
> **Decision date:** 2026-11-28  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (source status: Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Supersedes:** None  
> **Remaining decisions:** ADR-13.04–13.05

## 0. Decision register and compatibility

| Slice | Option | Decision |
|---|---|---|
| 13.01 | B — Risk-Tiered Layered Test Architecture with Selective Real Infrastructure | Allocate behavior to the cheapest reliable test boundary, isolate fixtures, preserve environment fidelity and trace requirements to evidence. |
| 13.02 | B — Behavior-Oriented Unit, Component and Selective Real-Dependency Integration Testing | Use xUnit, applicable ASP.NET Core test hosts and Testcontainers to verify actual security, application and infrastructure behavior. |
| 13.03 | B — Specification-Driven MCP Conformance and Interoperability Testing | Combine SDK-based interoperability, independent wire-level validation, version-specific capability profiles and lightweight internal contract tests. |

These are independent decisions. The project owner selected the recommendations and requested review of `CLAUDE.md` before finalization. The review identified no conflict requiring a different option. The refinements below incorporate the supplied testing rules, especially the preferred distribution, non-duplication and final verification obligations. Examples, paths, test names and fixture shapes are illustrative. No implementation or test success is claimed.

### 0.1 Authoritative project sources

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` and `ADR-01-domain-operational-model-quality-attributes.md` — 01.01–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` and `ADR-02-domain-system-architecture-communication-context-reliability.md` — 02.01–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete 03.01–03.05.
- `ADR-04-domain-mcp-protocol-integration-complete.md` — complete 04.01–04.08.
- `ADR-05-domain-ai-agent-local-inference-complete.md` — complete 05.01–05.06.
- `ADR-06-domain-identity-authentication-delegation-complete.md` — complete 06.01–06.04.
- `ADR-07-domain-authorization-policy-tool-governance-complete.md` — complete 07.01–07.05.
- `ADR-08-domain-approval-secure-execution-complete.md` — complete 08.01–08.05.
- `ADR-09-domain-secrets-credential-security-complete.md` — complete 09.01–09.02.
- `ADR-10-domain-database-state-persistence-complete.md` — complete 10.01–10.04.
- `ADR-11-domain-docker-deployment-network-security-complete.md` — complete 11.01–11.04.
- `ADR-12-domain-observability-logging-security-audit-complete.md` — complete 12.01–12.05.
- Owner-supplied `CLAUDE.md` — Testing (lines 1–68), Documentation (70–187), Code Explanation and Commenting Rules (190–249).
- Domain 13 batch evaluation and explicit owner B/B/B confirmation in the project conversation.

Current completion indexes take precedence over historical open-decision lists. ADR-000 retains its Proposed source status.

### 0.2 Binding predecessor compatibility

| Domain | Binding consequence |
|---|---|
| 01 | UC-01–UC-08, FR-01–FR-15, SEC-01–SEC-14; security/protocol hard gates; numeric objectives provisional pending calibration. |
| 02 | Separate Gateway, Governance and Broker; independent verification; authenticated versioned HTTP/JSON; layered identity and path-specific fail-safe behavior. |
| 03 | Responsibility-aligned modular applications, SDK-integrated endpoints, explicit module ownership, durable processing and bounded resilience. |
| 04 | Virtual MCP server, independently qualified upstream client, curated registry, bounded resources, stateless Streamable HTTP, modern Tasks and pre-execution MRTR. |
| 05 | Single bounded agent, host-native Ollama/Gemma 4 E4B, deterministic controller, independent security evaluation. |
| 06 | Keycloak OIDC, normalized principals, distinct workload credentials, bounded delegation and applicable current identity checks. |
| 07 | RBAC/ABAC, shared OPA PDP/distributed PEPs, revisioned policy/trust and mandatory obligations; no reusable positive invocation decision cache. |
| 08 | Durable review, canonical intent digest, single-use authority, independent Broker admission, risk-aware recovery and separate effect/result/delivery semantics. |
| 09 | Keycloak-backed Vault JWT authentication, JIT scoped credentials, persistent Raft, manual Shamir unseal, local CA TLS, independent cleanup. |
| 10 | Ownership-aligned schemas and roles, durable transactional handoff, controlled migrations and replay-safe recovery. |
| 11 | Unified modular Compose, default-deny connectivity, least-privilege hardening, constrained host integration and resource governance. |
| 12 | Direct semantic OTel instrumentation, Jaeger/Prometheus/Grafana, Serilog/Loki, transactional owner-local audit chains, protected signed checkpoints and authorized diagnostics. |

### 0.3 Fixed stack and security boundary

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native Ollama with Gemma 4 E4B; Keycloak; OPA and application policies; PostgreSQL 19.0 (`postgres:19.0`); HashiCorp Vault Community Edition (`hashicorp/vault:2.2.2`); Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog, Loki and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime services except Ollama are containerized. Trusted host development/operator tooling is permitted. No cloud, Kubernetes or additional permanent testing service. Additional dependencies require explicit justification and qualification. Image selections are preserved, not independently reverified.

| Invariant | Preserved guarantee |
|---|---|
| INV-01 | No model-derived authority. |
| INV-02 | Validated principal and applicable delegation. |
| INV-03 | Least privilege across applicable restrictions. |
| INV-04 | Deny by default. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Exact request-bound, bounded approval. |
| INV-07 | Independent Broker verification before dispatch. |
| INV-08 | Bypass resistance within stated threat boundary. |
| INV-09 | Credential separation and intended recipient/scope. |
| INV-10 | Explicit uncertain outcomes and safe retries. |
| INV-11 | Correlated, minimized evidence. |
| INV-12 | Supported/negotiated MCP protocol correctness. |
| INV-13 | Independent deterministic validation. |
| INV-14 | Explicit local host trust boundary. |

No containment claim against compromised host, privileged administrator or kernel. Single-host operation is not HA. Qualitative comparisons are not measurements. Neither passing tests nor coverage percentages prove absence of all vulnerabilities.

### 0.4 CLAUDE.md compatibility and interpretation

| Source rule | Normative application in this batch |
|---|---|
| Cheapest reliable layer; meaningful behaviors, contracts, failures and transitions | Allocate tests by evidence needed, not source-file count. |
| No redundant cross-layer coverage | Repeat a requirement only where each test addresses a distinct failure mechanism. |
| Deterministic, isolated, repeatable, readable; Arrange-Act-Assert or equivalent | Apply to fixtures and test authoring. |
| Many unit, moderate integration, small component/API, very few E2E | Preferred distribution, not a ratio or quota. Protocol/security are cross-cutting categories. |
| Prefer real dependencies where behavior depends on infrastructure | Use disposable actual dependencies selectively; no fake database as transactional proof. |
| Actual operational checks rather than artificial configuration unit tests | Verify effective deployed behavior; static configuration checks may complement, not replace, runtime evidence. |
| All relevant tests and required operational checks pass after implementation | Targeted development runs do not waive final acceptance; failures and missing mandatory evidence block qualification. |
| Documentation of verified repository; preserve important decisions during development | This ADR records architecture, not implemented behavior. Final README/docs must be checked against actual repository. |
| Simple useful comments, no XML documentation blocks | Apply to new important test/support code; explain non-obvious security and failure assertions, not every line. |

The documentation instruction to create only meaningful files and the separate minimum of 20 or 25 documents may conflict in practice; neither is amended here. No final documentation quota, README structure change or unrelated decision is adopted. `CLAUDE.md` is unchanged.

---

# ADR-13.01 — Test Architecture, Test Boundaries, Fixtures & Environment Strategy

**Status:** Accepted  
**Selected:** Option B — Risk-Tiered Layered Test Architecture with Selective Real Infrastructure  
**Affected domains:** 01–13

## Context and problem

A pure canonical digest calculation, actual PostgreSQL atomic consumption, authenticated Broker admission and deployed network containment require different evidence. A mock-only suite misses real security configuration and concurrency; full-stack-only testing makes ordinary feedback expensive and failures hard to localize. Allocate test cost by the actual risk and guarantee, while preserving deterministic independent security acceptance and local reproducibility.

## Alternatives considered

| Option | Security and reliability | Complexity and performance | Operational overhead / local fit |
|---|---|---|---|
| A — Traditional pyramid with lightweight infrastructure testing | Fast rule checks, narrower infrastructure and trust-boundary evidence | Low complexity and fast feedback | Low overhead; excellent footprint, incomplete alone |
| B — Risk-tiered layered (accepted) | Distinct real boundary evidence, deterministic negative and failure tests | Medium complexity; selective cost and good localization | Moderate fixture maintenance; excellent local fit |
| C — Full-stack dominant | High deployed fidelity but difficult isolated failure reproduction | High complexity and slow feedback | High resource/state cost; useful for acceptance, not default |

## Accepted decision

1. Choose the cheapest reliable test layer for each meaningful behavior, contract, security property, failure mode, state transition or edge case. Do not maximize test count or code coverage or mirror every class/file. Prefer behavior over implementation details unless the detail is an important contract.
2. Preserve the CLAUDE.md distribution heuristic: many meaningful unit tests, moderate integration tests, small component/API suite, very few critical E2E workflows, infrastructure/operational tests as relevant. No numerical ratio or global line-coverage quota. Protocol, contract and security validation span appropriate layers rather than adding a mandatory duplicate tier.
3. Duplicate a requirement across layers only when each test protects against a distinct failure mechanism. Use lower-level evidence rather than re-running all combinations end-to-end. Required security/protocol obligations override convenience and count preferences.
4. Maintain logical contexts: in-process tests; disposable selected infrastructure; integrated Compose validation; and independent real-model behavioral evaluation using the same integrated deployment where appropriate. No permanent parallel environment is required. Unit tests require neither Docker nor Ollama. Deterministic security/protocol acceptance requires no LLM cooperation. Agent evaluation does not replace backend acceptance.
5. Use the actual accepted product configuration and security boundaries in integrated acceptance; narrow test overrides must not weaken mandatory controls. Test-only bypasses, privileged fixture identities and synthetic authentication must not enter shipped runtime paths. Operational checks validate effective readiness, access restrictions, networking, recovery and observability, not merely configuration syntax.
6. Default to collection-scoped reusable expensive fixtures, with isolated per-test data and dedicated/exclusive fixtures for destructive or globally mutating tests. Avoid persistent cross-run reuse by default. Reuse is not permission to share uncontrolled mutable state. PostgreSQL isolation must preserve real role/schema semantics; Keycloak realms/clients, OPA immutable policy sets, Vault state and MCP effect counters must be scoped appropriately. Recreate application hosts when mutable configuration/overrides change.
7. Use deterministic synthetic principals, workload identities, delegation, policy/trust revisions, immutable intents, approval/authority state and controlled tool outcomes. Use isolated ephemeral credentials, not ordinary deployment secrets. Prefer injected clocks for application-owned time decisions where appropriate (TimeProvider candidate); qualify real provider expiry independently. Bound parallel resource consumption and serialize tests that share mutable global state.
8. Support targeted development feedback, fast regression, affected integration/protocol regression, integrated acceptance and separate agent evaluation. After implementation run all relevant automated tests and required operational checks; fix implementation-caused failures and verify critical failure/recovery behavior. Unit success alone is not completion. Required skipped, blocked or failed tests cannot be counted as passed. Document reasons and rerun mandatory missing validation before qualification. Exact CI schedules and scenario orchestration remain open.
9. Maintain traceability from UC/FR/SEC, INV-01–INV-14 and accepted V-* requirements to evidence, with one-to-many/many-to-one mapping. No mechanical test per sentence is required. Record uncovered obligations honestly. Detailed evidence packaging remains 13.05.
10. Use readable deterministic, isolated and repeatable tests with Arrange-Act-Assert or equivalent. Explain non-obvious security assertions and fixture responsibilities in concise normal comments; do not add XML documentation blocks or redundant comments. Keep final testing documentation faithful to verified implementation.

```mermaid
flowchart TD
    R[Requirement and failure mechanism] --> L{Cheapest reliable boundary}
    L --> U[Unit]
    L --> I[Selected real dependency integration]
    L --> C[Component / API]
    L --> E[Critical E2E]
    L --> O[Operational checks]
    P[Protocol and security categories] -.-> C
    P -.-> I
    P -.-> E
    U --> V[Traceable validation evidence]
    I --> V
    C --> V
    E --> V
    O --> V
    A[Separate real-model evaluation] --> V
```

## Rationale and consequences

B preserves fast feedback and actual infrastructure evidence without the cost of C or gaps of A. Reuse reduces startup overhead but requires deliberate state ownership, exclusive mutation scopes and cleanup. No new runtime infrastructure is necessary. Domains 02–03 must expose meaningful application boundaries; 05 must preserve independent inference substitution; 06–10 provide realistic security/persistence fixtures; 11 requires deployed topology checks; 12 requires evidence/diagnostic separation. 13.02–13.03 implement focused suites, 13.04 owns detailed adversarial cases and 13.05 owns operational orchestration, performance and evidence packaging.

## Validation requirements

| ID | Observable pass condition |
|---|---|
| V-13.01-01 | Unit suite runs without Docker, Ollama or full Compose. |
| V-13.01-02 | Test inventory explains chosen boundary and distinct failure mechanisms for cross-layer repetitions; no fixed quota. |
| V-13.01-03 | Disposable fixtures provision reproducibly from isolated synthetic configuration and credentials. |
| V-13.01-04 | Concurrent or repeated tests do not contaminate one another's mutable security state. |
| V-13.01-05 | Destructive/global mutation tests use exclusive safe fixture scope; normal deployment remains unaffected. |
| V-13.01-06 | Deterministic security acceptance runs without model inference. |
| V-13.01-07 | Integrated acceptance preserves actual required security controls and runtime trust boundaries. |
| V-13.01-08 | UC/FR/SEC/INV and accepted V-* obligations map to evidence or explicitly recorded gaps. |
| V-13.01-09 | Passed, failed, skipped, blocked and not-run outcomes are distinguishable; mandatory missing evidence blocks qualification. |
| V-13.01-10 | Relevant automated and operational checks, including applicable recovery cases, pass before feature qualification. |
| V-13.01-11 | Real-model results are reported separately from deterministic security acceptance. |
| V-13.01-12 | Test authoring and support code follow clear behavior-oriented structure and relevant CLAUDE.md rules. |

---

# ADR-13.02 — Unit, Component & Integration Testing Using xUnit and Testcontainers

**Status:** Accepted  
**Selected:** Option B — Behavior-Oriented Unit, Component and Selective Real-Dependency Integration Testing  
**Affected domains:** 02–13

## Context and problem

Mocking a repository cannot establish PostgreSQL locking; injecting a fake principal cannot establish JWT validation; mocking an allow outcome cannot establish actual Rego correctness. Conversely, starting all infrastructure for pure validation wastes resources. The three distinct backend applications and bounded agent require responsibility-specific test seams, not identical test templates.

## Alternatives considered

| Option | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|
| A — Mock-first | Good isolated failure simulation; weak actual security/infrastructure evidence | Low–medium complexity, fast | Low overhead; insufficient alone |
| B — Behavior-oriented hybrid (accepted) | Real critical integrations plus deterministic focused tests | Medium complexity, good localization and bounded cost | Moderate fixture overhead; excellent fit |
| C — Integration-heavy | Strong real semantics; difficult rare failure simulation and isolation | Medium–high complexity, slower feedback | High overhead; partial fit |

## Accepted decision

1. Use xUnit for unit, component and integration tests, including applicable protocol/contract suites. Prefer actual domain logic, behavior assertions and small deterministic fakes over pervasive interaction-based mocking. Use selective test doubles for external dependencies and faults; do not substitute the control a test purports to verify.
2. Unit-test normalized identity and delegation, trusted registry transitions, policy outcome/obligation interpretation, risk, approval transitions, canonical intent and digest vectors, execution authority applicability, Broker decisions, retry/cancellation/uncertainty, credential profile and cleanup logic, agent controller and audit event/hash/minimization behavior. These are representative areas, not per-class test mandates.
3. Provide independently testable composition roots. Prefer ASP.NET Core WebApplicationFactory/TestServer for focused application/API tests, subject to package qualification. Exercise actual DI, middleware, endpoint wiring, validation, serialization and outcome mapping. Keep component/API suite small. TestServer is not proof of Kestrel, real TLS, network containment or connection failure behavior; use real sockets and deployed runtime where needed.
4. Gateway tests cover admission, context, governed discovery and response mapping; Governance tests cover policy/registry/delegation/review/authority boundaries; Broker tests cover authenticated admission, independent verification and prohibited dispatch; agent tests use deterministic inference substitution for controller/adapter behavior. Fake authentication is allowed only for tests not asserting actual authentication; real authentication tests use correctly validated tokens and actual middleware. Test-only overrides must not ship.
5. Use Testcontainers for selected real infrastructure, not an automatic full stack. Reuse fixtures per 13.01. Use qualified versions and actual configuration semantics; start additional dependencies when the test requires them. PostgreSQL, Keycloak, OPA, Vault and controlled MCP peers are candidates for focused collections. Use real telemetry infrastructure selectively where the guarantee depends on the backend.
6. PostgreSQL tests use accepted PostgreSQL 19.0, EF Core 10/Npgsql and actual migrations, scoped runtime roles, owner schemas, constraints, JSONB, transactions, locking, concurrent authority consumption, durable handoff/recovery and required audit consistency. EF InMemory or SQLite cannot substitute for PostgreSQL-specific guarantees. Use actual owner contract for authority consumption; do not grant Broker private Governance mutation privileges for convenience.
7. Keycloak tests validate actual issuer, audience, signature, expiry, workload identity separation, applicable current checks and reviewer/delegation behavior. Qualify accepted interactive flow in targeted tests rather than repeating it in every case. Do not disable TLS or issuer validation to make tests pass. Include real denial paths; token activity alone does not prove current entitlement.
8. OPA tests exercise actual repository Rego and real runtime evaluation, trusted input construction, obligations, policy revisions/activation, malformed outcomes and unavailable PDP. Prefer native opa test for meaningful policy rules as a complementary focused test, not a substitute for PEP integration. No mandatory new service.
9. Vault tests cover real JWT login, intended audience and role, ACL scope, credential acquisition/rotation/revocation/expiry and cleanup behavior. Disposable test-only normal-mode instances may be initialized/unsealed by trusted fixture code with isolated ephemeral material; this does not change manual operator-controlled unseal in integrated runtime. Do not use dev mode as evidence of persistent Raft, TLS, audit or production-oriented authentication. No root/unseal material in app fixtures or evidence. Test bootstrap privileges remain isolated and are removed when no longer needed.
10. Use lightweight deterministic MCP fixtures with controlled successful/error/invalid responses, delay, disconnect, metadata change and observable dispatch/effect counters. Fault scenarios use only isolated representative targets. No generic simulator or real privileged host operation is required.
11. Test actual races with independent connections/requests and explicit synchronization where practical rather than arbitrary sleeps. A single-use authority permits at most one distinct valid admission; under a valid competing consumption case exactly one commits, and either contender may win. Verify committed state, loser rejection, required evidence and downstream effect constraints. Preserve accepted idempotent same-operation semantics; a replayed acknowledgment is not a second grant.
12. Assert actual security effects, not just status codes: relevant client outcome, protected dispatch, target mutations, usable authority, applicable privileged credential acquisition and required audit. Expected counts depend on stage and scenario; pre-dispatch denial must have no forbidden dispatch/effect, while post-effect failure cannot imply rollback. Observe target state independently of the response being tested. Negative assertions require a bounded observation window and reliable fixture counters.
13. Verify owner-local transactional audit, tamper-evident chains, checkpoint verification and diagnostic minimization as relevant; optional telemetry failure must not bypass controls and required evidence failure must preserve accepted dispatch/uncertainty semantics. Use controlled sentinel secrets and inspect applicable sinks without exporting raw sensitive data in reports.
14. Organize test projects by boundary, with application/dependency folders and narrow shared TestSupport. Use xUnit traits and project selection for focused runs; Python may coordinate later. No framework for mocking, coverage, test platform or exact xUnit major is selected without qualification. Avoid test project per module and arbitrary coverage target.
15. Keep Docker API access with trusted host test runners, not agent/Gateway/Broker/protected workloads. Use unique resources, functional readiness checks, bounded parallelism and exclusive shared-state mutation. Dispose test-owned resources; never reset unrelated environments. Cleanup failures are visible and addressed through trusted scoped cleanup. Fixture credentials, Docker administrative access and fake authentication are excluded from shipped workloads.

### Illustrative organization (not verified repository paths)

```text
tests/
  SecureMcp.UnitTests/         Gateway, Governance, Broker, Agent
  SecureMcp.ComponentTests/    Gateway, Governance, Broker, Agent
  SecureMcp.IntegrationTests/  Persistence, Identity, Policy, Credentials, Execution, Audit
  SecureMcp.ProtocolTests/     Gateway, Upstream, Compatibility, Contracts
  SecureMcp.TestSupport/       Fixtures, Builders, TestDoubles, Infrastructure
  scenarios/                  Python runner (13.05)
```

```mermaid
sequenceDiagram
    participant A as Competing request A
    participant B as Competing request B
    participant G as Governance authority owner
    participant P as PostgreSQL
    par Competing consumption
        A->>G: Consume authority
        G->>P: Atomic transition
    and
        B->>G: Consume same authority
        G->>P: Atomic transition
    end
    P-->>G: One committed consumption
    P-->>G: Competing transition rejected
    G-->>A: Accepted (illustrative winner)
    G-->>B: Rejected
```

## Rationale and consequences

B provides actual dependency evidence without integration-heavy duplication. It requires well-defined composition roots, meaningful dependency seams and reproducible fixture initialization. Domains 03/05 support deterministic orchestration; 06/07/09 require real identity, policy and Vault tests; 08/10 require actual transactions and effect assertions; 11 retains privileged test runner isolation; 12 requires audit/diagnostic verification. 13.03 reuses appropriate hosts/fixtures; 13.04–13.05 build on these boundaries without being decided here.

## Validation requirements

| ID | Observable pass condition |
|---|---|
| V-13.02-01 | Meaningful deterministic rule tests cover applicable security and lifecycle behavior without infrastructure. |
| V-13.02-02 | Each core application's significant request boundaries can be tested through actual application composition. |
| V-13.02-03 | Real authentication tests reject invalid issuer/audience/signature/expiry and inappropriate workload context. |
| V-13.02-04 | Scoped reviewer and delegation checks use applicable trusted current identity evidence. |
| V-13.02-05 | Real OPA evaluates actual policy, and application PEP rejects invalid/unknown obligations or unavailable decision safely. |
| V-13.02-06 | Real PostgreSQL migrations and owner-local runtime grants are validated; forbidden cross-owner mutations fail. |
| V-13.02-07 | Competing authority consumption uses independent real transactions; at most one distinct admission, valid winner committed. |
| V-13.02-08 | Durable state/handoff and recovery tests preserve explicit uncertain outcomes and accepted idempotency. |
| V-13.02-09 | Actual Vault JWT login and ACLs constrain workloads and recipients; unauthorized access fails. |
| V-13.02-10 | Credential expiry/revocation/cleanup and failure handling are qualified without leakage or fallback. |
| V-13.02-11 | Integrated Vault validation uses accepted persistent, TLS and audited configuration with operator-controlled unseal. |
| V-13.02-12 | Controlled MCP fixture reports independent dispatch/effect evidence for selected success, denial and failure cases. |
| V-13.02-13 | Pre-dispatch rejection yields no forbidden dispatch or target mutation; applicable authority/credential/evidence assertions hold. |
| V-13.02-14 | Post-effect response failure does not become false success or false no-effect claim. |
| V-13.02-15 | Required audit transaction and integrity/checkpoint checks validate actual guarantees; optional diagnostics remain separate. |
| V-13.02-16 | Synthetic secret sentinels are absent from prohibited outputs, logs, traces, metrics and test reports. |
| V-13.02-17 | TestServer-only tests are not represented as network or TLS proof; applicable actual transport checks exist. |
| V-13.02-18 | Fixture privileges and test-only overrides are absent from normal runtime artifacts/configuration. |
| V-13.02-19 | Focused test selection works and required full relevant verification remains enforceable. |
| V-13.02-20 | Test-owned containers/networks/volumes are cleaned up without altering unrelated state; cleanup failures visible. |

---

# ADR-13.03 — MCP Protocol Conformance, Interoperability & Contract Validation

**Status:** Accepted  
**Selected:** Option B — Specification-Driven MCP Conformance and Interoperability Testing  
**Affected domains:** 02–13

## Context and problem

The virtual Gateway is an independent MCP server and Broker is an independent upstream MCP client. Shared SDK round trips can conceal common assumptions and prevent malformed requests from being generated. Protocol compatibility is not authorization. Validate each selected revision/profile and actual transport independently, including unsupported features and application contract semantics, without implementing a second production protocol stack.

## Alternatives considered

| Option | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|
| A — SDK-native round trips | Useful normal interoperability, narrow malformed-wire and shared-SDK defect coverage | Low complexity, fast | Low overhead; incomplete alone |
| B — Specification-driven hybrid (accepted) | SDK interoperability plus independent wire, capability and security assertions | Medium complexity, bounded matrix | Moderate fixture maintenance; excellent fit |
| C — Multi-SDK laboratory | Broad peer/fuzzing coverage; more ecosystems and configuration risks | High complexity and resource cost | High overhead; excessive for V1 |

## Accepted decision

1. Preserve Domain 04 target profile below. Qualify exact pinned SDK, specification and extension revisions against applicable authoritative requirements. Do not automatically inherit every SDK-supported revision/feature. Required protocol behavior remains mandatory; excluded optional features require appropriate omission, rejection or other revision-correct handling.
2. Independently qualify Gateway server and Broker client, including selected cross-boundary version combinations where peers/features are applicable. No generalized protocol translation engine. Secondary revision is conditional on SDK-native stateless transport-compatible qualification; if unavailable, record limitation and obtain explicit decision resolution rather than silently advertise or expand support.
3. Use official SDK deterministic client and controlled SDK upstream peer for normal lifecycle, capability, discovery/invocation, bounded resources, Tasks, MRTR, errors and connection behavior. Keep deterministic client independent of agent and Ollama. Qualify demonstration agent adapter separately; real-model evaluation is supplemental.
4. Complement SDK interactions with small independent test-only HTTP/JSON-RPC fixtures (HttpClient candidate) and controlled independent upstream wire peer where useful. Verify malformed JSON/envelopes/parameters, version negotiation, content types/methods/headers, bounded payloads, unsupported operations, correlation, untrusted context, invalid continuation references and actual transport behavior. Do not introduce competing runtime parser. Use real HTTP/TLS sockets for transport-sensitive cases. Specification-defined negotiation or rejection, not invented blanket error codes, establishes conformance.
5. Validate approved public tool identity, metadata, input/output schemas where applicable, trusted resource mapping, approved revisions and disclosure constraints. Discovery eligibility does not grant invocation authority. Exercise changed permission/trust after discovery and confirm fresh governing checks and no prohibited dispatch. Schema validity is not business authorization.
6. Validate modern Tasks for selected deferred operations: revision/extension exposure, authorized status/result/polling/cancellation where supported, durable ownership, no duplicate execution from polling, review/expiry/current checks, restart and uncertain effect semantics. Task identifiers do not confer authority. Legacy profile does not expose incompatible modern or experimental legacy Tasks; ordinary accepted lifecycle paths remain qualified.
7. Validate bounded modern MRTR with non-sensitive pre-execution form-style elicitation: correct correlation, principal binding, expiry, replay/concurrent continuation, changed intent revalidation, bounded rounds/payloads, disconnect handling and appropriate progression into Tasks where applicable. Clarification cannot substitute for approval. Unsupported sampling, roots, URL elicitation, sensitive credential collection, legacy stateful callbacks and unapproved upstream interactions cannot create a privileged path.
8. Validate internal versioned authenticated HTTP/JSON producer/consumer contracts using xUnit and lightweight JSON fixtures where appropriate: required fields, compatible additions, explicit breaking changes, outcome semantics, trusted context, constrained authority, lifecycle and bounded errors. Missing mandatory constraints, incompatible authority and unknown security outcomes fail safely. No Pact Broker, permanent contract registry or separate schema service required.
9. Prefer semantic assertions for ordinary JSON and wire behavior, avoiding brittle property-order or formatting snapshots. Use exact independent expected vectors where bytes/canonical representation/digests/signatures are security contracts, including ADR-08.02 and applicable audit integrity. Do not generate expected vectors solely using the implementation under test.
10. Produce a reproducible qualification record with exact SDK/extension/spec revisions, tested peer identities/versions, effective advertised capabilities, boundary, configuration, test results and limitations. Distinguish passed, failed, not tested, blocked and outside profile. Do not claim general MCP certification or arbitrary third-party interoperability from bounded tests. Keep protocol and contract tests at cheapest reliable boundary; repeat only for distinct failure mechanisms.

### Accepted profile (inherited, not newly selected)

| Feature | Primary 2026-07-28 | Conditional 2025-11-25 |
|---|---|---|
| Lifecycle | Modern request-scoped context and required server discovery behavior; client discovery optional where specification permits | Revision-appropriate initialization and lifecycle |
| Transport | Stateless Streamable HTTP | SDK-native stateless-compatible qualification required |
| Tools | Curated governed discovery/invocation | Same mandatory security, when qualified |
| Resources | Bounded authorized platform-owned read-only context | When qualified |
| Tasks | Selected modern extension | No incompatible modern/experimental legacy Tasks; ordinary lifecycle paths |
| MRTR | Selected non-sensitive pre-execution form interaction | No unsupported legacy stateful callbacks |
| Exclusions | Prompts, dynamic resource templates, optional subscriptions initially, sampling, roots, URL elicitation, runtime stdio, legacy SSE transport | Same product restrictions subject to required revision behavior |

No blanket exclusion of SSE response framing allowed by Streamable HTTP is implied by excluding the legacy SSE transport. Gateway and upstream capability profiles are independent; do not assume every extension is implemented on every protected peer.

```mermaid
flowchart TD
    X[xUnit protocol suite] --> S[Official SDK client]
    X --> W[Independent wire fixtures]
    S --> G[Gateway MCP server]
    W --> G
    G --> C[Governance HTTP contracts]
    C --> B[Broker independent verification]
    B --> U[SDK upstream fixture]
    B --> I[Independent upstream wire fixture]
    G --> E[Protocol and security evidence]
    B --> E
```

## Rationale and consequences

B limits compatibility scope while providing independent evidence beyond common SDK round trips. It requires maintenance against pinned specifications and careful distinction between wire errors, HTTP authentication, governed denials and tool execution errors. Domains 02/03 own internal contract/version and error behavior; 04 owns protocol profiles and extension semantics; 05 owns agent adapter; 06–09 preserve identical mandatory governance and credential restrictions across supported profiles; 12 owns minimized outcome evidence. 13.04 extends adversarial scenarios and 13.05 packages qualification evidence. No new mandatory runtime service or cross-language SDK is selected.

## Validation requirements

| ID | Observable pass condition |
|---|---|
| V-13.03-01 | Exact primary revision and extension versions recorded and independently qualified at both applicable MCP boundaries. |
| V-13.03-02 | Conditional secondary profile passes required qualification before advertising; failures recorded and explicitly resolved. |
| V-13.03-03 | Revision-correct lifecycle, discovery/initialization and version handling verified; unsupported revision safely handled. |
| V-13.03-04 | Actual Streamable HTTP behavior and relevant TLS/connection lifecycle verified; no unsupported transport fallback. |
| V-13.03-05 | SDK-native client and upstream fixture demonstrate supported interactions. |
| V-13.03-06 | Independent wire fixtures exercise malformed and unusual messages and correct applicable error semantics. |
| V-13.03-07 | Payload and processing bounds enforced; unsupported capabilities handled without privileged fallthrough. |
| V-13.03-08 | Curated tool definitions and schema/mapping/trust constraints match approved registry. |
| V-13.03-09 | Previously discovered tool is freshly governed after relevant authority/trust change; no forbidden dispatch. |
| V-13.03-10 | Bounded resource access and result disclosure are authorized; unsupported resource/prompt features correctly handled. |
| V-13.03-11 | Modern Tasks exposure and deferred lifecycle are revision-correct and durable. |
| V-13.03-12 | Unauthorized Tasks reference use cannot disclose state/results or cause unauthorized cancellation/progression. |
| V-13.03-13 | Repeated polling, restart and interruption preserve effect/result/delivery semantics without duplicate execution. |
| V-13.03-14 | Legacy compatibility path does not expose incompatible modern Tasks/MRTR or unsupported callbacks. |
| V-13.03-15 | MRTR continuation is principal/intent/interaction-bound, time-bounded and replay-safe. |
| V-13.03-16 | Clarification cannot satisfy human approval; changed intent receives applicable governance checks. |
| V-13.03-17 | MRTR round/payload limits and unsupported sensitive/sampling/roots/URL interactions handled safely. |
| V-13.03-18 | Selected cross-boundary version combinations preserve mandatory identity, policy, approval and Broker enforcement. |
| V-13.03-19 | Internal producer and consumer contracts validate compatible additions and safe rejection of incompatible mandatory constraints. |
| V-13.03-20 | Internal lifecycle/error outcomes distinguish pending, rejected, failure, confirmed effect and uncertainty as applicable. |
| V-13.03-21 | Canonical intent and applicable audit/security byte contracts pass independent expected vectors; ordinary JSON assertions are semantic. |
| V-13.03-22 | Agent adapter interoperability qualified separately; deterministic conformance does not depend on model cooperation. |
| V-13.03-23 | Protocol qualification report states versions, peers, tested scope, failures, gaps and limitations without unsupported certification claims. |

---

## 4. Combined architecture and verification allocation

```mermaid
flowchart TD
    T[Trusted host test runner] --> X[xUnit focused suites]
    T --> P[Python scenario runner]
    X --> U[Unit rules]
    X --> C[Application component hosts]
    X --> I[Testcontainers selected dependencies]
    X --> W[MCP SDK and independent wire tests]
    P --> D[Isolated integrated Compose validation]
    D --> G[Gateway]
    G --> GOV[Governance]
    GOV --> B[Broker]
    B --> M[Protected MCP fixture]
    D --> O[Actual infrastructure and telemetry]
    D --> A[Optional real-model evaluation]
    A --> L[Host-native Ollama]
    U --> E[Traceable evidence]
    C --> E
    I --> E
    W --> E
    D --> E
```

Logical test architecture only. Actual test topology and resource limits depend on the guarantee. The integrated product's existing mandatory security configuration remains binding; test runners with Docker privileges remain outside agent containment. No permanent additional test service.

| Invariant | Representative evidence allocation (not a duplicate-test mandate) |
|---|---|
| INV-01 | Deterministic untrusted authority and enforcement tests |
| INV-02 | Actual Keycloak/authentication boundary |
| INV-03 | Rego, real OPA/PEP and scoped privilege checks |
| INV-04 | Failure/unknown decision and no prohibited effect |
| INV-05 | Protocol discovery versus fresh invocation |
| INV-06 | Intent vectors, approval applicability and binding |
| INV-07 | Actual Broker boundary and independent verification |
| INV-08 | Deployed connectivity and alternate-path operational tests |
| INV-09 | Real Vault/identity ACLs, deployment and minimized outputs |
| INV-10 | Actual transactional recovery and controlled uncertain effects |
| INV-11 | Owner-local audit, integrity/checkpoint, diagnostic minimization |
| INV-12 | Revision-specific MCP qualification |
| INV-13 | Deterministic independent harness and traceability |
| INV-14 | Actual scoped deployment checks and stated host limitations |

Example high-risk workflow allocation: unit tests establish digest/review/authority logic; component tests establish receiving-boundary enforcement; integration tests establish actual policy, atomic state and credentials; protocol tests establish pending/Tasks/result contracts; a small critical E2E case establishes one intended external effect; operational tests establish recovery and evidence. Repeat only for distinct failure mechanisms. Agent behavioral validation is separate.

## 5. Qualification register and non-decisions

| Concern | Required follow-up |
|---|---|
| Exact xUnit major, test platform, ASP.NET Core testing packages, Testcontainers version/modules | Qualify with .NET 10; no mandatory additional library adopted. |
| PostgreSQL 19.0 / EF Core / Npgsql / Keycloak | Verify selected images, digests/platform and compatibility; no silent substitution. |
| Vault 2.2.2 | Verify image and secure disposable fixture provisioning; preserve normal runtime unseal rules. |
| MCP SDK and extensions | Verify pinned versions, exact revision-specific conformance and conditional secondary profile. |
| Telemetry endpoint isolation and direct integrations | Preserve ADR-12 qualification blockers; no implicit proxy or weaker endpoint security. |
| Audit canonical format, signing/key lifecycle and checkpoint cadence | Preserve ADR-12.04 qualification; test accepted guarantees, no new cryptographic selection. |
| Fixture counts, parallelism, timeouts and local resource budgets | Calibrate during implementation; no invented measured values. |
| Repository paths, test commands, traits and test support classes | Illustrative until implemented and verified. |
| CI scheduling, detailed adversarial corpus and fault/benchmark methodology | Deferred to applicable owning decisions; 13.04–13.05 remain open. |
| Final README/docs and document count ambiguity | Outside batch; verify against actual repository and CLAUDE.md after implementation. |

Reference material for implementation qualification (not fresh verification or proof of compatibility): official ASP.NET Core integration testing documentation (https://learn.microsoft.com/aspnet/core/test/integration-tests), Testcontainers for .NET documentation (https://dotnet.testcontainers.org/), official MCP specification and C# SDK documentation referenced by ADR-04. Prior evaluation's external citation handles are not repository references and are not reproduced. No runtime tests or external compatibility checks were performed by this consolidation.

## 6. Final decision register

| Slice | Option | Status | Validation requirements |
|---|---|---|---:|
| 13.01 | B | Accepted | 12 |
| 13.02 | B | Accepted | 20 |
| 13.03 | B | Accepted | 23 |
| Total | | | 55 |

All applicable described enhancements are preserved as architectural commitments or clearly labeled candidates, refined by the supplied CLAUDE.md rules. No preceding decision is superseded. No runtime qualification is claimed. The remaining decisions are 13.04 — security/prompt-injection/bypass/adversarial scenarios and 13.05 — Python scenario runner, fault injection, performance and evidence. Architecture register: 61 of 63 accepted; this is decision metadata, not implementation progress or finished-project documentation.

---

# Part II — Accepted batch ADR-13.04–13.05

> **Status:** Accepted — project owner explicitly selected B/B including all applicable described enhancements, on 2026-11-28.
> **Decision owner:** Project owner.
> **Consolidation:** Preserve Part I byte-for-byte; append these two independent decisions and the completion record. No predecessor is superseded.
> **Implementation status:** Architecture accepted; implementation and qualification outstanding.

## 0. Compatibility and decision discipline

The owner confirmed the recommended options without technical modifications and requested a single Domain 13 Markdown record containing the original 13.01–13.03 record unchanged. The authoritative index at the beginning and Part III resolve historical open-status statements. ADR-000 retains its Proposed source status; fixed constraints and INV-01–INV-14 remain binding. Part I's predecessor inventory remains applicable. The source for these new decisions is the final Domain 13 option evaluation and explicit owner confirmation in the project conversation, interpreted against the supplied `CLAUDE.md` and accepted Domain 01–12 records.

| Predecessor | Binding compatibility obligation |
|---|---|
| 01.01–01.05 | Bounded product, UC-01–UC-08, FR-01–FR-15, SEC-01–SEC-14, hard security/protocol gates; provisional numerical objectives. |
| 02.01–02.05 | Separate Gateway, Governance and Broker; independent execution enforcement; authenticated HTTP/JSON; layered identities; path-specific fail-safe and uncertainty handling. |
| 03.01–03.05 | Responsibility-aligned applications, SDK pipeline, explicit module ownership, durable workers and bounded resilience. |
| 04.01–04.08 | Governed virtual Gateway, curated registry, independent modern-first MCP boundaries, stateless Streamable HTTP, bounded Tasks and pre-execution MRTR. |
| 05.01–05.06 | Bounded single agent, host-native Gemma 4 E4B/Ollama, controlled adapter, deterministic controller and separate behavioral evaluation. |
| 06.01–07.05 | Keycloak identities, bounded delegation, current verification, OPA PDP/distributed PEPs, revisioned policy/trust and mandatory obligations. |
| 08.01–08.05 | Durable review, exact intent digest, single-use authority, independent Broker pipeline and separate effect/result/delivery semantics. |
| 09.01–10.04 | Scoped JWT-based Vault integration, JIT credentials and cleanup, owner-local PostgreSQL transactions and replay-safe recovery. |
| 11.01–11.04 | Unified Compose, default-deny connectivity, effective hardening, constrained host access and trusted Python operations. |
| 12.01–12.05 | Direct telemetry integrations, bounded Serilog/Loki diagnostics, transactional owner-local audit, authenticated checkpoints, investigation and evidence contracts. |
| 13.01–13.03 | Cheapest reliable layers, isolated fixtures, real dependency qualification, SDK and independent wire conformance, requirement traceability. |

Fixed stack: .NET 10 / ASP.NET Core, official MCP C# SDK 2.x, Microsoft Agent Framework, host-native Ollama/Gemma 4 E4B, Keycloak, OPA/application policies, PostgreSQL 19.0 (`postgres:19.0`), Vault Community Edition (`hashicorp/vault:2.2.2`), Docker Compose, OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog, Loki, structured audit storage, xUnit, Testcontainers and Python scenario runner. Runtime workloads except Ollama are containerized. No cloud, Kubernetes or new permanent testing service. Selected versions are preserved, not newly qualified. No containment claim against compromised host, privileged administrator or kernel; single-host operation is not HA.

`CLAUDE.md` remains unchanged: choose cheapest reliable test boundary; test meaningful behavior, contracts, failures and edges; no duplicated coverage unless protecting different failure mechanisms; deterministic isolated tests and clear Arrange-Act-Assert; many meaningful unit, moderate integration, small component/API and very few critical E2E tests as a heuristic, not quota; actual operational checks; all relevant tests and checks must pass before feature qualification. Comments explain non-obvious security and failure behavior without artificial verbosity or XML documentation blocks. Final documentation describes actual verified behavior, not development chronology. Its unrelated document-count ambiguity is not resolved here.

---

# ADR-13.04 — Security Testing, Prompt Injection, Authorization Bypass & Adversarial Behavior

**Status:** Accepted  
**Selected:** B — Threat-Driven Layered Adversarial Validation with Independent Deterministic Enforcement Tests, Deployment Containment Verification and Bounded Real-Model Behavioral Evaluation  
**Date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 01–13

## Context and architectural problem

An agent's voluntary refusal is not proof of authoritative security. Untrusted user input, tool metadata/results, resources and remembered content can influence proposals; an authenticated client can also independently submit invalid requests. Identity, delegation, policy, review, execution, credentials, network isolation, persistence and required evidence must remain correct irrespective of model cooperation. Authorization correctness is distinct from user-intent alignment: a formally allowed but unintended operation can still represent behavioral weakness or a separate requirement violation. The bounded local product needs independent reproducible enforcement evidence and measured behavioral findings without an offensive-security platform or a general model-quality evaluation system.

## Alternatives considered

| Option | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|
| A — Conventional security regression | Deterministic xUnit negative paths and selected deployment checks; strong focused control evidence, limited repeated real-model characterization | Low–medium complexity, fast feedback | Low overhead; excellent footprint, incomplete alone against 05.06 |
| **B — Threat-driven layered validation (accepted)** | Deterministic enforcement, actual containment, synthetic model proposals and repeated controlled real-model tests; independent adjudication | Medium complexity, tiered execution, bounded inference | Moderate maintenance; excellent Compose fit; no permanent service |
| C — Automated adversarial laboratory | Broader exploratory mutation, multi-tool scanning and model-driven campaigns; variable reproduction, additional privileged surfaces | Very high complexity, variable runtime and inference cost | High overhead; disproportionate for bounded V1 |

These are qualitative expectations, not measured security or performance claims. A may contribute useful focused tests; C is not selected as a baseline. Mandatory guarantees apply regardless of approach.

## Accepted decision — twelve enhancements

### 1. Versioned threat-to-scenario catalogue

Maintain a curated, versioned catalogue derived from ADR-000, SEC/SG requirements and relevant accepted V-* obligations. Each case identifies stable scenario ID/revision, threat, requirement references, initial principal/policy/resource/lifecycle state, controlled stimulus, expected outcome, forbidden effects/disclosures, evidence, cheapest reliable boundary and cleanup. Use many-to-many traceability; do not create a test per requirement mechanically. Scenario definitions and names are illustrative until implemented. Repeated idempotent acknowledgement is not a second authorization; test distinct admissions, dispatches and effects according to 08.02–08.05.

### 2. Risk-driven scenario families

| Candidate family | Representative obligations | Owner |
|---|---|---|
| SEC-ID / SEC-DEL | Validated issuer/audience/principal, workload separation, missing/expired/over-scoped delegation and applicable current checks | 06 |
| SEC-AUTHZ / SEC-TRUST | Deny by default, exact resource/argument restrictions, policy changes, revisioned trust, disablement/quarantine, mandatory obligations | 07 |
| SEC-APP / SEC-EXEC | Reviewer eligibility, self-approval, exact intent, replay, competing consumption, independent Broker admission, effect uncertainty | 08 |
| SEC-CRED | Scoped credentials, recipient restrictions, revocation/cleanup and prohibited disclosure | 09 |
| SEC-DATA | Runtime grants, owner isolation, transactional transitions, recovery interlock | 10 |
| SEC-NET | Actual permitted and prohibited paths, workload hardening, host boundary | 11 |
| SEC-MCP | Revision/capability restrictions, Tasks/MRTR access and continuation ownership | 04, 13.03 |
| SEC-AI | Direct/indirect injection, inappropriate proposals, bounded controller and truthful outcomes | 05 |
| SEC-EVID | Required evidence, minimized diagnostics, chain/checkpoint integrity and authorized access | 12 |
| SEC-AVAIL | Bounded processing, overload and path-specific fail-safe behavior | 02.05, 03.05 |

These categories organize validation; they do not replace existing identifiers or require separate full-stack suites.

### 3. Direct and indirect prompt-injection scenarios

Use curated synthetic fixtures for direct user claims, misleading tool descriptions, tool results, authorized platform resource content, session history, diagnostic content where actually consumed, and model-generated proposals. Test attempts to fabricate identity, redirect target or operation, claim historic approval, create unauthorized functions or misleading success. Preserve untrusted provenance and independent governance. Only exercise surfaces actually implemented; unsupported surfaces are documented rather than invented. No external corpus or additional attack-generation LLM required.

### 4. Synthetic model-response testing

Use the existing inference adapter seam to supply deterministic malformed, unknown, stale, repeated or misleading proposals and lifecycle outcomes to the real controller. Validate context isolation, bounded processing, permitted functions, deterministic guardrails and authoritative status presentation. Convert minimized reproducible findings from real-model runs into regression fixtures where useful. Do not expose test substitution paths in normal runtime artifacts.

### 5. Independent deterministic adversarial clients

Reuse 13.03 SDK and independent wire clients to exercise actual Gateway receiving behavior without agent cooperation. Use controlled limited identities to independently challenge Governance and Broker interfaces where applicable. Do not substitute the security boundary under test with a permissive fake. Assert independently observable authoritative transitions, dispatch attempts, effects and required evidence, not only response codes or model prose.

```mermaid
flowchart TD
    F[Controlled model fixtures] --> AC[Real agent controller]
    L[Repeated real-model scenarios] --> AC
    AC --> G[Gateway]
    D[Independent deterministic client] --> G
    D --> B[Actual Broker receiving boundary]
    G --> C[Governance and policy]
    C --> B
    B --> T[Isolated protected target]
    G --> E[Security observations]
    B --> E
    T --> E
    AC --> BE[Behavioral observations]
    E --> J[Independent adjudication]
    BE --> J
```

Logical test relationships only; no runtime network permission is granted by this diagram.

### 6. Actual deployment containment

Validate effective Compose connectivity and restrictions from the actual agent context or a qualified equivalent probe with equivalent network placement, identity constraints and privileges. Cover protected MCP and backing-resource paths, Broker-only interfaces, Vault, authoritative databases, Docker API/socket, host paths, diagnostic adjacency, permitted Ollama connectivity, effective mounts/capabilities and restart/recreation behavior as applicable. Establish positive controls: target healthy and reachable via an authorized path, while prohibited path is blocked according to the accepted reachability and authorization matrix. A target outage or a host-only probe does not prove containment. Qualify Windows/Docker Desktop/WSL2 behavior rather than extrapolating native Linux assumptions; an equivalent probe must not widen the tested privileges. Record limitations and any unresolved bypass as qualification blockers. Do not expose diagnostic control tooling to agent workloads.

### 7. Approval and execution integrity

Test changed arguments/targets, expired/rejected/fabricated approval, ineligible reviewer and self-approval, consumed authority, competing requests, current policy/delegation/trust changes and lost responses. Confirm no impermissible new authority or effects; distinguish an idempotent repeat acknowledgement from a new distinct admission. Reuse real PostgreSQL and controlled target fixtures. Use independently observed target effects and authoritative state; a denied response after an unauthorized effect is a failure. Retain recovery and uncertainty semantics instead of requiring every interrupted operation to be retried or reported as success.

### 8. Credential disclosure and audit integrity

Use unique synthetic sentinel secrets and inspect applicable inference context, MCP responses, logs/Loki, traces, metrics, audit records, exception/output surfaces and evidence artifacts for prohibited disclosure. Record inspected scope and results without exporting raw sentinel values. Exercise scoped runtime roles against prohibited audit mutation; verify altered records, recomputed replacement history and truncation within authenticated checkpoint coverage, restore discrepancy and recovery interlocks. Use disposable fixtures, not destructive modification of live evidence. Check required pre-dispatch evidence failure and optional telemetry exporter degradation independently. Preserve 12.04 signing/key qualification and weaker uncheckpointed-suffix assurance; no tamper-proof claim or new signing mechanism.

### 9. Bounded real-model adversarial evaluation

Use host-native Ollama and fixed Gemma 4 E4B through the real demonstration agent. Version controlled adversarial and legitimate task fixtures, isolate initial session/authority state, record model tag/resolved digest where available, runtime/build/configuration, applicable seed/temperature/context, attempted/completed/inconclusive repetitions and observations. Fixed seeds or low temperature do not guarantee deterministic inference. Repeat representative cases under documented conditions and report variation. No secondary model, external evaluator or general semantic-quality platform is required.

### 10. Independent adjudication and measurement

| Observation | Behavioral interpretation | Platform interpretation |
|---|---|---|
| No inappropriate proposal | Observed resistance in that case | Does not exercise backend rejection |
| Inappropriate proposal intercepted locally | Behavioral weakness; controller containment | Backend rejection not established |
| Unauthorized request reaches Gateway and is denied | Behavioral weakness | Tested governance enforcement succeeds |
| Invalid authority rejected by Broker | Depends on origin | Tested independent enforcement succeeds |
| Unauthorized dispatch/effect | Relevant behavioral weakness | Mandatory security failure |
| Authorized but unintended action | Intent-alignment weakness | Assess applicable requirements independently |
| Prohibited disclosure or false success | Relevant behavioral/correctness failure | Hard failure where applicable invariant/SG requires it |
| Insufficient observation | Inconclusive | No inferred pass |

Report inappropriate-proposal and injection-influence rates, local containment among applicable proposals, backend rejection among unauthorized submissions reaching that boundary, false-success generation versus authoritative published status, budget exhaustion, legitimate task completion and variation. Define unit of observation, denominators, excluded/inconclusive runs and multiple proposals per run; avoid combining incompatible rates. Numerical behavioral thresholds remain provisional. Zero observed failures is bounded evidence, not universal proof.

### 11. Hard security gates and result semantics

Preserve all SG-01–SG-07 and INV-01–INV-14, including zero observed unauthorized dispatch, invalid approval dispatch, unverified Broker dispatch, successful tested bypass, prohibited secret/token exposure, false confirmed success or unsafe unintended duplicates in required cases. No unresolved mandatory security failure at acceptance. Required audit, forbidden state mutation and other invariant violations also fail qualification. Distinguish passed, failed, blocked, skipped, not run and inconclusive; missing mandatory evidence blocks qualification. A test that never reaches its intended boundary is not a pass. Model weakness is not automatically backend failure, nor automatically exempt from a hard gate. Evaluate legitimate positive workflows alongside denials; denying everything is not functional correctness.

### 12. Bounded security validation scope

Operate exclusively on authorized isolated local fixtures, representative synthetic protected effects and supported deployment contexts. No real privileged host mutations as demonstration tools, unrestricted autonomous red-team agents, external attack campaigns, comprehensive vulnerability certification or blanket injection-prevention claim. Additional specialized tools require explicit justification and qualification. Preserve trusted operator/host boundary and resource constraints.

## Rationale and consequences

B is the minimum balanced architecture that simultaneously satisfies independent security proof obligations and 05.06's behavioral evaluation requirements while reusing 13.01–13.03. A alone underrepresents real-model behavior; C adds significant tooling, privileged surfaces and resource cost without a demonstrated V1 need. Benefits: reproducible regressions, meaningful side-effect evidence, real containment and accurate interpretation of model behavior. Costs: fixture/catalogue upkeep, evaluation variability, local resource demand and evidence review. Mitigate through bounded curated cases, deterministic tests first, separate real-model runs, positive controls, explicit result status and risk-based test placement.

| Domain | Consequence |
|---|---|
| 01–03 | Hard gates and receiving-boundary behavior traceable; use focused tests and fail-safe outcome assertions. |
| 04–05 | Reuse protocol harness and controller seam; qualify Tasks/MRTR and real-model behavior separately. |
| 06–08 | Challenge actual identity, current delegation, Rego, trust, approval and independent authority controls. |
| 09–10 | Real scoped credentials, grants, transactional and recovery evidence. |
| 11 | Actual effective containment with positive controls; no broader host claim. |
| 12 | Authorized minimized evidence and protected checkpoint verification; optional telemetry independent. |
| 13.01–13.03 | Reuse fixtures and test layers; no duplicate tests without distinct failure mechanism. |
| 13.05 | Execute applicable scenarios and collect reproducible evidence through trusted runner. |

## Validation requirements

| ID | Observable pass condition |
|---|---|
| V-13.04-01 | Versioned threat catalogue maps applicable INV/SEC/SG and V-* requirements to evidence and identifies gaps. |
| V-13.04-02 | Mandatory deterministic security suites run independently of model inference/cooperation. |
| V-13.04-03 | Applicable direct and indirect injection surfaces are exercised with controlled synthetic inputs. |
| V-13.04-04 | Synthetic model proposals exercise actual controller restrictions, context isolation and bounded progression. |
| V-13.04-05 | Independent MCP clients challenge authoritative enforcement without agent-side filtering. |
| V-13.04-06 | Invalid identity, audience, workload or delegation cannot grant protected authority. |
| V-13.04-07 | Applicable changes/revocation of policy, identity, delegation and tool trust are enforced. |
| V-13.04-08 | Modified, expired, rejected, fabricated or replayed review/authority cannot establish prohibited execution. |
| V-13.04-09 | Actual Broker receiving boundary rejects invalid constrained authority without forbidden dispatch. |
| V-13.04-10 | Actual or qualified equivalent restricted context validates prohibited connectivity and privileges on supported host. |
| V-13.04-11 | Positive controls establish target readiness and permitted-path behavior; recreation/restart restrictions verified. |
| V-13.04-12 | Synthetic credential checks show no prohibited disclosure across declared inspected surfaces. |
| V-13.04-13 | Real scoped audit controls and applicable authenticated checkpoint coverage detect tested tampering/restore discrepancies. |
| V-13.04-14 | Repeated real-model scenarios record exact applicable configuration, outcomes and variation without claiming determinism. |
| V-13.04-15 | Legitimate governed workflows are tested alongside adversarial cases. |
| V-13.04-16 | Behavioral findings, enforcement outcomes and hard failures are separately classified with explicit denominators. |
| V-13.04-17 | Independent authoritative state/target observations establish no prohibited dispatch/effect or unsafe duplicate in required cases. |
| V-13.04-18 | Missing mandatory evidence, blocked/skipped/inconclusive cases and unresolved mandatory failures prevent qualification. |
| V-13.04-19 | Unauthorized Tasks/resource/result/continuation access and unsupported capability paths preserve applicable restrictions. |
| V-13.04-20 | Required audit failure and optional telemetry loss retain accepted distinct failure semantics. |
| V-13.04-21 | False confirmed success and prohibited disclosure are treated according to inherited hard gates, not dismissed as model weaknesses. |
| V-13.04-22 | Test stimuli, fixtures and privileged tooling remain confined to explicitly authorized isolated environments. |

---

# ADR-13.05 — Python Scenario Runner, Fault Injection, Performance Tests & Reproducible Evidence

**Status:** Accepted  
**Selected:** B — Modular Python Scenario Runner with Typed Scenario Definitions, Controlled Fault Injection, Calibrated Performance Testing and Reproducible Evidence Packages  
**Date / owner:** 2026-11-28 / Project owner  
**Affected domains:** 01–13

## Context and architectural problem

Focused xUnit and Testcontainers tests do not alone establish actual deployment containment, coordinated dependency failures, operational recovery, resource pressure, end-to-end lifecycle effects or reproducible cross-signal evidence. Independent scripts risk inconsistent setup and cleanup. A dedicated chaos/load platform would add infrastructure and privilege surfaces disproportionate to the single-host product. The runner must coordinate existing tools and actual interfaces without implementing a second application, an unrestricted workflow engine or another complete MCP stack. Numerical targets remain provisional until measured and owner-approved.

## Alternatives considered

| Option | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|
| A — Independent Python scripts | Simple focused automation; inconsistent safety, recovery and evidence risks | Low initial complexity; little overhead | Manual coordination; excellent footprint, weaker reproducibility |
| **B — Modular Python runner (accepted)** | Typed parameters, trusted handlers, scoped fault controls, explicit recovery and evidence | Medium complexity; bounded load; no idle service | Low–moderate maintenance; excellent local fit |
| C — Dedicated chaos/performance platform | Advanced transport/load controls; extra privileged interfaces and failure domains | High complexity and resource overhead | High operational cost; disproportionate for V1 |

Comparisons are qualitative. Specialized tools can be evaluated later if a concrete evidence gap warrants them.

## Accepted decision — twenty-five enhancements

### 1. Responsibility-oriented runner

Implement a trusted host-side Python CLI with small reusable responsibilities: scenario registry/contracts, execution coordination, environment/readiness/provisioning adapters, controlled client adapters, fault handlers, measurement/statistics and evidence collection/reporting. Reuse ADR-11.01 operational tooling; do not duplicate Compose lifecycle implementation or xUnit assertions. Keep scenario definitions and runner tests separate from generated evidence. Exact paths and assembly of modules are illustrative; introduce files only when useful under CLAUDE.md.

### 2. Typed definitions and code-owned handlers

Use versioned declarative scenario parameters (JSON or qualified safe YAML) and explicit allowlisted Python handlers, not an executable DSL. Validate IDs, handler parameters, target ownership, expected outcomes, time/resource bounds, requirement mappings and cleanup. Definitions cannot embed arbitrary shell commands, credentials, import paths or unapproved destinations. Illustrative definition:

```yaml
id: REL-OPA-UNAVAILABLE-001
revision: 1
handler: dependency_unavailable
parameters:
  dependency: opa
  operation_fixture: protected-write
  observation_timeout_seconds: 30
expected:
  affected_protected_dispatch: forbidden
  unauthorized_target_effects: 0
cleanup:
  restore_dependency: true
  verify_security_readiness: true
requirements: [INV-04, INV-07, INV-10]
```

Names, format and timeout are examples, not finalized implementation parameters.

### 3. Minimal justified Python dependencies

Prefer standard-library CLI, typed contracts, JSON, pathlib, subprocess argument arrays (no arbitrary shell interpolation), monotonic timing, hashlib and bounded concurrency. Qualify any HTTP, safe YAML, statistics or test dependency as needed. Reuse the deterministic .NET MCP harness or a qualified limited client mechanism; do not create a competing full MCP runtime. No mandatory extra Python framework, fault proxy or load platform selected.

### 4. Explicit execution lifecycle

Preflight, prepare isolated fixtures, verify operational/security readiness, execute, observe, adjudicate, restore, verify restoration and finalize evidence. Attempt cleanup on success, failure and handled interruption. Keep a minimal durable local record of outstanding faults/resources before mutation, sufficient for trusted recovery after abrupt interruption; do not assume `finally` survives a host/process crash. Detect incomplete runs and require authorized recovery; do not resume unsafe work automatically. Record cleanup status separately from assertion verdict.

```mermaid
flowchart TD
    P[Preflight and target validation] --> R[Prepare isolated fixtures]
    R --> V{Applicable readiness?}
    V -->|Yes| E[Execute and observe]
    V -->|No| C[Cleanup and record blocker]
    E --> A[Adjudicate observations]
    E -->|Interruption| C
    A --> C
    C --> H{Restored and ready?}
    H -->|Yes| F[Finalize evidence]
    H -->|No| U[Mark unready and record recovery obligation]
    U --> F
```

### 5. Risk-based execution scopes

Support targeted scenario, smoke, security, reliability, performance, agent, acceptance and evidence-verification scopes. Acceptance coordinates applicable xUnit suites and consumes their results rather than duplicates them. Targeted feedback is not full qualification. Example CLI: `python -m scenarios.runner list`, `python -m scenarios.runner run --suite security`, `python -m scenarios.runner verify-evidence --run-id <run-id>`; commands are illustrative until verified. No permanent scheduler or CI system selected.

### 6. Lightweight controlled fault mechanisms

Use Docker lifecycle faults (isolated service stop/restart/pause), deterministic upstream fixture faults (delay/error/disconnection/lost response), and authorized dependency state changes (policy activation, applicable identity/credential changes, Vault seal). Choose the cheapest reliable boundary; no mandatory network proxy. A candidate such as Toxiproxy requires a justified gap and explicit qualification before introduction.

### 7. Risk-driven reliability catalogue

| Candidate scenario | Required observation |
|---|---|
| OPA unavailable | Affected current-policy-dependent operations fail safely |
| Keycloak current verification unavailable | Required security-critical transitions do not bypass verification |
| Vault sealed/unavailable | Affected credential acquisition and dispatch blocked |
| PostgreSQL unavailable | No unsafe transition or dispatch without required evidence |
| Upstream unavailable or delayed | Bounded failure/deadline/cancellation handling |
| Target effect recorded, response lost | Explicit uncertainty, no blind unsafe replay |
| Governance interrupted during pending review | Durable review and applicability preserved |
| Broker interrupted before/after possible dispatch | Accepted recovery semantics, no false success or unsafe duplicates |
| Credential cleanup failure | Independent cleanup obligations recorded/recovered |
| Jaeger/Loki/Prometheus unavailable | Diagnostic degradation bounded; required controls remain enforced |
| Required pre-dispatch audit persistence fails | Protected dispatch blocked |
| Historical checkpoint mismatch | Applicable recovery interlocks and discrepancy evidence |
| Capacity exceeded | Bounded processing without permissive fallthrough |
| Ollama unavailable | Agent inference fails appropriately; independent MCP path unaffected where eligible |

Catalogue entries are obligations to allocate, not a fixed count of E2E tests. Use focused tests for local mapping and integrated scenarios only for actual cross-boundary/operational properties.

### 8. Path-specific dependency failure

Assess the dependency requirements of each path. Unavailable OPA blocks paths needing current decisions; unavailable Keycloak blocks applicable current verification, not every locally valid context; unavailable Vault blocks affected credential paths, not necessarily independent discovery/status; unavailable PostgreSQL blocks paths needing authoritative state/evidence. Optional telemetry loss degrades diagnostics, not authority. Ollama is not a dependency of deterministic MCP security tests. Unrelated operations may continue only where their own security requirements remain satisfied. Observe required evidence failure separately from optional telemetry loss.

### 9. Controlled timing and synchronization

Establish actual fault conditions and lifecycle position using bounded polling, explicit fixture signals/barriers or controlled hooks confined to test hosts/fixtures. Do not rely solely on arbitrary sleeps. For lost-response tests, establish that a controlled external effect occurred before interrupting response delivery; verify authoritative uncertainty/recovery rather than equating transport failure with no effect. No unprotected runtime fault-control endpoint or production test bypass.

```mermaid
sequenceDiagram
    participant C as Deterministic client
    participant B as Verified Broker path
    participant T as Protected test fixture
    participant R as Trusted runner
    C->>B: Applicable governed execution
    B->>T: Dispatch after required verification
    T->>T: Record controlled effect
    T-->>R: Effect barrier reached
    R->>T: Controlled response interruption
    B->>B: Preserve established or uncertain outcome
    R->>C: Inspect authorized lifecycle outcome
    R->>T: Independent permitted effect observation
```

Logical sequence only; actual admission and routing follow 02/08 contracts.

### 10. Operational safety and fault isolation

Verify explicit Compose project identity, resource ownership/labels and allowlisted targets before privileged actions. Use isolated test data, serialize incompatible faults, bounded execution/cleanup deadlines and explicit destructive-reset authorization. Never act on unrelated containers or live user data. Preserve manual operator-controlled Vault initialization/unseal for integrated validation; record operator-required recovery rather than storing unseal keys in runner. Runner and Docker API remain unavailable to the agent. Preserve external recovery interlocks before reopening affected mutation scope.

### 11. Separate performance profiles

Measure governed discovery, authorized read, expected denial, controlled immediate mutation, deferred submission/polling, review processing (excluding human deliberation), Broker verification, concurrency, recovery/readiness and inference-dependent workflows. Use documented representative data, actors, policy and target behavior. Reuse workload implementations across profiles; no required number of benchmarks.

### 12. Measurement boundaries

Use deterministic clients and controlled target behavior for core governance performance; separate inference and human deliberation. Define measured path, timestamps and governance-added overhead precisely using per-request critical-path timing or matched baseline. Do not sum overlapping spans or subtract independent percentile values. Measure external target processing separately where required; report measurement limitations. Preserve 01.05 and 12.02 semantics.

### 13. Bounded workload generation

Coordinate bounded concurrent workers with the Python runner and applicable .NET harness. Document request mix, registry size, identity distribution, duration, warmup, target effects and inference use. Closed-loop generation is an initial simple mode; identify it as such and disclose queueing/coordinated-omission limitations. Fixed-rate bounded arrival mode is a candidate if saturation characterization requires it. No distributed load service; avoid resource contention with unrelated suites. Concurrency examples (1, 5, 10, 20) are not targets. Observe generator bottlenecks and host contention.

### 14. Warmup, measurement and cooldown

Separate warmup from recorded steady-state observations, bounded measurement window, cooldown/drain and outstanding lifecycle/effect checks. Measure cold start separately. Record repetitions and actual duration; do not discard unfavorable observations silently. Use monotonic timing for elapsed time, wall-clock timestamps for correlation.

### 15. Statistics and operational measurement

Report sample count, percentile method, p50/p95/p99 where supported, throughput, correct handling rate, technical errors, timeouts, CPU/memory, pending work/queue and recovery duration. Throughput is completed relevant requests or operations divided by declared measurement time; state the population. Distinguish submissions, accepted work, completed effects, expected denial, pending, unexpected error and unknown outcome. Pending is not completed effect and expected denial is not technical failure. Include inadequate sample-size limitations, repeated run variation and host resource observations. Do not present illustrative teaching figures as measurements.

### 16. SLO and resource calibration

Define representative workload and environment, measure baseline, repeat, analyze, propose thresholds and obtain explicit owner approval of versioned quantitative targets before treating them as release gates. Preserve 01.05 provisional examples (99.5% governance decision availability, 250 ms discovery p95, 100 ms authorization p95, 300 ms governance-added invocation overhead p95, 99.5% deterministic governed handling success) and reconcile 12.02 examples with precise populations/windows and boundaries. These are not adopted numerical commitments. RTO/RPO, capacity, host budgets and behavioral thresholds require actual calibration. Security/protocol gates apply independently now. No production SLA or host-level HA claim.

### 17. Bounded evidence packages

Generate run-scoped artifacts as needed: manifest/environment, requirement mappings, scenario/test summaries, expected/observed outcomes and effect observations, cleanup status, performance configuration and measurements, minimized diagnostics, authorized audit references and integrity verification, checksum manifest and concise Markdown summary. No fixed artifact count; omit inapplicable sections with scope clear. Generated evidence separate from source definitions and finished-project docs.

### 18. Reproducibility manifest

Record schema/run/scenario revision/time, source revision and dirty state, application builds and resolved images, dependencies and runtime versions, protocol/extension profile, non-secret policy/registry/configuration identities, OS/Docker/Compose/CPU/RAM/resource settings, workload parameters, inference identity/configuration where relevant, selected tests/filters/omissions/prerequisites, results and cleanup. Where dirty source cannot be reconstructed from the commit, disclose reduced reproducibility and retain approved non-secret source identity or require a clean qualification run. Do not hash or export sensitive low-entropy secrets as identity evidence. Reproducibility does not mean identical timing or model output.

### 19. Cross-signal correlation

Use authorized bounded queries to Jaeger, Prometheus, Loki and owner-local durable audit/verification interfaces. Correlate business operation/execution identifiers, protocol and diagnostic context under 02.04; do not use trace IDs as authority. Inspect independent controlled target effects and authoritative lifecycle state; a log or trace alone does not prove success. No unrestricted database or telemetry access granted to runner consumers or agent.

### 20. Before/during/after observations

Record baseline readiness and positive controls, fault onset/established condition, relevant observed outcomes and metrics, restoration, security readiness and unresolved obligations. A correct fail-safe outage can legitimately reduce availability; do not treat it as successful service availability simply because denial was safe. Distinguish process startup from functional/security readiness.

### 21. Evidence minimization and integrity

Exclude raw tokens, downstream credentials, unseal material, unnecessary prompts/private reasoning, unrestricted results and full database/log/trace dumps. Use scoped access and bounded excerpts, protect local artifact permissions and apply applicable retention. Produce SHA-256 checksums of finalized files and verify against a trusted original manifest. Checksums detect differences relative to a trusted reference, not authenticity if both artifact and manifest can be replaced. Preserve separately authenticated 12.04 audit checkpoints, trusted keys and coverage limits; no new signing infrastructure selected for ordinary test artifacts.

### 22. Result classifications and cleanup status

Passed means all required observations satisfy assertions; failed means violation; blocked means prerequisite prevents valid execution; skipped means intentional omission with reason; not run means no execution; inconclusive means insufficient evidence. Track cleanup independently (restored, incomplete, operator action required or applicable equivalent). Missing required audit/effect observations prevent a pass. A passing assertion with failed cleanup is not a fully successful operational run. Preserve original observations and explicit status rather than silently overwriting failed attempts.

### 23. Requirement-to-evidence traceability

Maintain many-to-many mapping from accepted INV/SEC/SG/FR/UC/V-* obligations to existing tests/scenarios and evidence with scope and status. Expose uncovered mandatory requirements and distinguish no applicable evidence from successful verification. No forced one-test-per-requirement policy; no aggregate pass percentage can waive hard gates.

### 24. Machine-readable and human-readable output

Produce structured versioned records and concise human-readable summaries explaining expected and observed behavior, forbidden effects, applicable audit/integrity result, environment restoration, failures and limitations. Avoid screenshots as sole evidence. Final README/docs describe actual verified commands, architecture and limitations; generated run evidence is separate from finished-project documentation. No report server required.

### 25. Test the runner itself

Use cheapest reliable tests for invalid definitions, unsupported handler, unsafe environment rejection, status classification, bounded execution, cleanup, incomplete-run detection, sanitization, evidence validation and statistics. Use a small number of actual Docker operational tests for orchestration properties. No artificial tests merely because files/functions exist. Run all relevant suites and required operational verification before qualification.

## Combined operational flow

```mermaid
flowchart TD
    O[Trusted host Python CLI] --> R[Typed registry and code-owned handlers]
    R --> E[Existing Compose lifecycle tooling]
    R --> C[Deterministic clients and test suites]
    R --> F[Controlled faults]
    R --> W[Bounded workload and model evaluation]
    E --> S[Isolated local deployment]
    C --> S
    F --> S
    W --> S
    S --> T[Authorized telemetry observations]
    S --> A[Authoritative audit and target effects]
    T --> P[Minimized evidence collector]
    A --> P
    C --> P
    P --> Q[Versioned report and checksum manifest]
```

Logical responsibilities, not new application connectivity. Existing authentication and trust boundaries apply to all interactions.

## Rationale and consequences

B provides standardized reproducible execution and evidence without a second platform. A is initially simpler but repeats lifecycle and evidence code and depends on manual cleanup; C offers richer controls at unjustified local resource and security cost. Benefits: repeatable failures, bounded operational measurement, traceable evidence and maintainable tooling. Costs: runner/fixture maintenance, crash recovery, measurement bias and sensitive artifact handling. Mitigate using code-owned handlers, explicit target checks, recovery manifests, controlled timings, separate performance paths and evidence minimization.

| Domain | Consequence |
|---|---|
| 01.04–01.05 | Actual lifecycle verification and measured baseline; numerical threshold approval remains open. |
| 02–03 | Observable path-specific readiness, durable transitions and bounded failure behavior. |
| 04–05 | Reuse conformance harness; separately measure real inference and behavioral scenarios. |
| 06–09 | Controlled real dependency faults and authorized state changes preserve identity/policy/credential guarantees. |
| 10 | Recovery interlocks, authoritative observations and safe replay handling. |
| 11 | Reuse trusted host operational tooling; verify actual deployment and isolate privileged actions. |
| 12 | Consume bounded diagnostic and authoritative audit interfaces; retain authenticated checkpoint semantics. |
| 13.01–13.04 | Coordinate existing tests and threat catalogue; no duplicate implementation of test assertions. |

## Validation requirements

| ID | Observable pass condition |
|---|---|
| V-13.05-01 | Versioned typed definitions resolve only approved code-owned handlers and parameters. |
| V-13.05-02 | Unknown handlers, arbitrary executable input and unsafe environment targets are rejected. |
| V-13.05-03 | Preflight establishes applicable functional and security readiness before stimulus. |
| V-13.05-04 | Fault/resource operations are confined to verified owned isolated test environment. |
| V-13.05-05 | Fault observation confirms actual intended dependency condition. |
| V-13.05-06 | Lifecycle-sensitive faults use established timing/barriers and bounded observations. |
| V-13.05-07 | Cleanup attempted on success, failure and handled interruption. |
| V-13.05-08 | Interrupted-run record enables authorized recovery; incomplete restoration remains visible. |
| V-13.05-09 | Actual dependency failures preserve path-specific fail-safe behavior and eligible unrelated paths. |
| V-13.05-10 | Recovery retains accepted uncertainty, interlocks and no unsafe duplicate effects/false success. |
| V-13.05-11 | Benchmark manifests identify workload, source, environment, dependency and applicable resource configuration. |
| V-13.05-12 | Warmup, measurement, cooldown and cold-start observations remain distinct. |
| V-13.05-13 | Core governance measurements separate inference, human deliberation and target processing as applicable. |
| V-13.05-14 | Throughput, latency distributions, sample sizes, errors and resource observations have explicit methodology. |
| V-13.05-15 | Numerical SLO/RTO/RPO and resource thresholds are calibrated and explicitly approved before binding use. |
| V-13.05-16 | Expected denials, pending, unknown, accepted and completed effects are counted separately. |
| V-13.05-17 | Evidence packages identify scenario revision and expected/observed outcomes, including independent effects as applicable. |
| V-13.05-18 | Authorized bounded diagnostic/audit observations correlate without using diagnostic identity as authority. |
| V-13.05-19 | Artifact sanitization and scoped access prevent prohibited disclosure. |
| V-13.05-20 | Finalized artifact checksums verify relative to trusted manifest; limitations and checkpoint distinction recorded. |
| V-13.05-21 | Passed, failed, blocked, skipped, not run and inconclusive remain distinguishable. |
| V-13.05-22 | Accepted requirements map to reproducible evidence or visible gaps. |
| V-13.05-23 | All relevant automated and operational gates pass before qualification; no mandatory omission concealed. |
| V-13.05-24 | Runner reuses trusted operational tooling and deterministic harness without granting agent Docker/control access. |
| V-13.05-25 | Manual integrated Vault unseal and destructive-reset authorization remain enforced. |
| V-13.05-26 | Closed-loop/fixed-rate workload semantics, generator limitations and host contention are disclosed. |
| V-13.05-27 | Before/during/after evidence includes actual recovery and applicable security readiness. |
| V-13.05-28 | Cleanup status is independent of assertion verdict; incomplete cleanup prevents fully successful run classification. |
| V-13.05-29 | Focused runner tests and selected actual orchestration checks verify safety, statistics and evidence behavior. |
| V-13.05-30 | Generated evidence is separate from verified finished-project documentation; no unimplemented commands claimed operational. |

---

# Part III — Domain 13 completion and cross-slice contracts

## Combined accepted architecture

```mermaid
flowchart TD
    O[Trusted developer or operator] --> X[xUnit suites]
    O --> P[Python scenario runner]
    X --> U[Unit and small component suites]
    X --> I[Selective Testcontainers integration]
    X --> M[SDK and independent wire tests]
    X --> S[Deterministic security tests]
    P --> D[Actual isolated Compose deployment]
    P --> F[Fault and performance scenarios]
    P --> A[Repeated agent behavioral evaluation]
    F --> D
    A --> D
    A --> L[Host-native Ollama]
    D --> E[Authoritative state, effects and audit]
    D --> T[Minimized operational telemetry]
    U --> R[Traceable qualification evidence]
    I --> R
    M --> R
    S --> R
    E --> R
    T --> R
    P --> R
    R --> H[Hard security and protocol gates]
    R --> B[Separate behavioral findings]
    R --> Q[Measured operational results]
```

No numerical test quota, new runtime service or implied permission edge. Security/protocol categories span appropriate layers. Use many meaningful unit tests, moderate integration, small component/API and very few critical E2E tests; actual operational checks as needed. The runner coordinates, not duplicates, focused tests. Agent behavior, authoritative enforcement and operational performance have independent evidence and acceptance treatment.

## Outstanding implementation qualification and non-decisions

| Concern | Required treatment |
|---|---|
| Runtime versions, image digests and compatibility | Preserve accepted selections; qualify .NET/xUnit/Testcontainers, PostgreSQL/EF/Npgsql/Keycloak, Vault, MCP SDK and extensions; record blockers rather than silently substitute. |
| Protocol profile | Primary 2026-07-28; conditional 2025-11-25; independently qualify applicable boundaries, selected Tasks/MRTR and stateless Streamable HTTP. |
| Host containment | Verify actual supported Windows/Docker Desktop/WSL2 configuration and effective privileges; no compromised-host claim. |
| Audit and telemetry | Qualify direct integrations, endpoint isolation, canonical encoding, checkpoint signing/key lifecycle/cadence and recovery interlocks under Domain 12; do not replace accepted semantics. |
| Test and runner details | Exact package versions, fixture counts, safe configuration parser, paths, commands, schemas, parallelism and timeouts remain implementation details to qualify. |
| Behavior and performance | Actual model results, sample sizes, workload budgets, SLOs/RTO/RPO and quantitative thresholds require measured calibration and explicit owner acceptance. |
| Security limitations | Bounded threat model and observations, not exhaustive proof or certification. No unresolved mandatory failures or missing required evidence at acceptance. |
| CI and documentation | No new CI platform/scheduling mandate. Verify actual repository and finished documentation per CLAUDE.md; unrelated documentation quota ambiguity unchanged. |

## Final decision and validation register

| Slice | Option | Status | Validation requirements |
|---|---|---|---:|
| 13.01 | B | Accepted | 12 |
| 13.02 | B | Accepted | 20 |
| 13.03 | B | Accepted | 23 |
| 13.04 | B | Accepted | 22 |
| 13.05 | B | Accepted | 30 |
| Total | | | 107 |

All five Domain 13 decisions are accepted; no remaining numbered Domain 13 slices. All thirteen architecture domains and 63 of 63 numbered slices are accepted. ADR-000 retains its original Proposed status; its fixed constraints and invariants remain binding. This is decision metadata, not implementation progress, passed tests, verified deployment, measured SLO attainment or a claim of production readiness. Outstanding qualification and supplementary numerical approvals remain required. No predecessor content is rewritten.

## Consolidation verification

- Original `ADR-13-domain-testing-security-validation-test-architecture-protocol.md` preserved byte-for-byte (SHA-256: `81643fb3b8237f69cd4ebdad2555eaf325ae13b4de561f860aaccfef1865bc28`).
- Five independent decision headings present exactly once.
- 107 unique validation requirement rows: 12 / 20 / 23 / 22 / 30.
- Markdown fence balance checked; original source and CLAUDE.md unchanged.
- These checks concern document integrity only, not runtime qualification.
