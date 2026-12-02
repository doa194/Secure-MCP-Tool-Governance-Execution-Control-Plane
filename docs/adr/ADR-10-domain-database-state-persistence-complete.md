# ADR-10 — Database, State & Persistence Architecture (Complete Domain Record)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — all four Domain 10 decisions  
> **Decision owner:** Project owner  
> **Completion date:** 2026-11-28  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Consolidation:** Original ADR-10.01–10.02 batch copied byte-for-byte, followed by accepted ADR-10.03–10.04 and completion record.

## Current authoritative decision index

| Slice | Option | Decision | Record |
|---|---|---|---|
| 10.01 | B | Ownership-Aligned Multi-Schema Persistence with Hybrid Data Access | Part I |
| 10.02 | B | Revisioned Relational Core with Structured JSONB & Lifecycle Evidence | Part I |
| 10.03 | B | Risk-Tiered Transactional Consistency with Durable Idempotent Handoff | Part II |
| 10.04 | B | Controlled Database Lifecycle with Coordinated Backups and Replay-Safe Recovery | Part II |

**Reading rule:** Part I reproduces the original file exactly, including historical open-decision lists, date, version assertions, references and progress statements. Parts II and III resolve the remaining Domain 10 decisions and establish current status. No original decision is rewritten. Keep the original batch in repository history if retiring its separate copy.

**Project progress:** Domains 01–10 complete; 49 of 63 slices accepted (77.8%); 14 remain open.

---

# Part I — Original accepted batch ADR-10.01–10.02 (verbatim)

# ADR-10 — Database, State & Persistence Architecture (Batch 10.01–10.02)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — project owner explicitly selected B/B without additional modifications  
> **Decision date:** 2026-11-27  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Supersedes:** None  
> **Remaining Domain 10 decisions:** ADR-10.03 and ADR-10.04 remain open

## 0. Decision register and compatibility

| Slice | Accepted option | Decision |
|---|---|---|
| ADR-10.01 | B — Ownership-Aligned Multi-Schema Persistence with Hybrid Data Access | Use one PostgreSQL 19 Docker instance, a platform database with owner-aligned Governance and Broker schemas, a separate Keycloak database, scoped runtime roles, and EF Core 10/Npgsql with selective parameterized SQL. |
| ADR-10.02 | B — Revisioned Relational Core with Structured JSONB & Lifecycle Evidence | Maintain normalized authoritative state, immutable revisions and intent, bounded structured JSONB, explicit lifecycle records and correlated append-oriented evidence, without full Event Sourcing. |

The owner confirmed both recommendations and their described enhancements without modifications. These remain two independent decisions consolidated for repository convenience. No predecessor is rewritten. Example names, fields, diagrams, types and index candidates are illustrative rather than a finalized physical schema. No implementation, benchmark or security qualification is claimed.

### 0.1 Authoritative predecessors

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
- Domain 10 batch evaluation and explicit project-owner B/B selection in the project conversation.

Current completion indexes take precedence over historical open-decision lists in merged records.

| Predecessor | Accepted options | Binding consequence |
|---|---|---|
| 01.01–01.05 | B/B/B/B/B | Bounded product, explicit actors, UC-01–UC-08, FR-01–FR-15, SEC-01–SEC-14; reproducible operations; hard security/protocol gates; numeric targets provisional. |
| 02.01–02.05 | B/B/C/B/B | Separate Gateway, Governance and Broker; independent enforcement; authenticated versioned HTTP/JSON; layered identity; path-specific gating and authoritative transitions. |
| 03.01–03.05 | B/B/B/B/B | Responsibility-aligned modular applications, explicit module ownership, durable command processing with PostgreSQL and native hosted workers where needed, bounded operation-specific resilience. |
| 04.01–04.08 | B/B/B/B/B/A/B/B | Governed virtual MCP Gateway, curated registry, bounded compatibility/context, Broker-owned upstream integration, stateless Streamable HTTP, bounded Tasks and non-sensitive pre-execution MRTR. |
| 05.01–05.06 | B/B/B/B/B/B | Single bounded agent, host-native Ollama/Gemma 4 E4B, governed catalog, bounded memory, deterministic workflow and independent evaluation. |
| 06.01–06.04 | B/B/B/B | Keycloak OIDC, normalized issuer-qualified principals, workload credentials, Governance-owned delegation and applicable current identity verification. |
| 07.01–07.05 | B/B/B/B/B | RBAC/ABAC, shared OPA PDP/distributed PEPs, versioned Rego, controlled activation, revisioned trust, contextual risk and obligations; no reusable positive invocation decision cache. |
| 08.01–08.05 | B/B/B/B/B | Durable review, canonical SHA-256 intent binding, Governance-owned single-use consumption contract, common Broker pipeline, risk-aware retries and separate effect/result/delivery semantics. |
| 09.01–09.02 | B/B | Keycloak-backed Vault JWT authentication, scoped just-in-time credentials, bounded retention and independent cleanup lifecycle. |

### 0.2 Fixed stack and qualification

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native Ollama with Gemma 4 E4B; Keycloak; OPA plus application policies; PostgreSQL 19; HashiCorp Vault Community Edition (`hashicorp/vault:2.2.2`); Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime services except Ollama are containerized. No cloud, Kubernetes, general inference gateway or additional mandatory runtime service. Additional dependencies require explicit justification and qualification.

The accepted evaluation selects PostgreSQL 19.0 and the Docker Official Image baseline:

```yaml
image: postgres:19.0
```

Use persistent Docker storage; exact volume layout, initialization and recovery remain open. Do not use the mutable `latest` tag. PostgreSQL 19.0 release status was rechecked against the official release announcement and version policy on 2026-11-27. Image tag/digest/platform availability, Npgsql and EF Core 10 compatibility, and the selected Keycloak release's PostgreSQL 19 support require implementation qualification. No image pull or compatibility test was performed. A compatibility failure is a recorded blocker requiring explicit resolution, not permission to silently substitute a major version or add a database instance.

### 0.3 Preserved security invariants

| Invariant | Guarantee |
|---|---|
| INV-01 | No model-derived authority. |
| INV-02 | Authenticated principal and applicable delegation. |
| INV-03 | Least privilege across applicable constraints. |
| INV-04 | Deny by default. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Exact request-bound, bounded approval. |
| INV-07 | Independent Broker verification before protected dispatch. |
| INV-08 | Bypass resistance within the defined threat model. |
| INV-09 | Credential separation and intended recipient/scope. |
| INV-10 | Explicit uncertain outcomes and safe retry semantics. |
| INV-11 | Correlated, minimized security evidence. |
| INV-12 | Supported/negotiated MCP protocol correctness. |
| INV-13 | Independent deterministic validation. |
| INV-14 | Explicit local host trust boundary. |

No containment claim is made against a compromised Docker host, privileged administrator or kernel. Schemas, code modules and Docker networks alone are not proof of adversarial isolation. Single-host operation is not HA. All comparative assessments are qualitative expectations.

---

# ADR-10.01 — Database Ownership, Schemas, Entity Boundaries & Data Access Strategy

**Status:** Accepted  
**Selected:** B — Ownership-Aligned Multi-Schema Persistence with Hybrid Data Access  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 02–04, 06–13

## Context and architectural problem

PostgreSQL holds security-critical authoritative state, not merely application CRUD data. Shared unrestricted credentials could permit Gateway to mutate reviews, Governance to fabricate Broker outcomes or Broker to consume its own authority outside the established owner contract. Persistence must preserve the accepted deployment and module boundaries, permit coordinated owner-local transactions, support durable processing and avoid unnecessary local infrastructure. Physical database sharing must not imply shared mutation authority.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Centralized shared schema | One platform database and common schema with explicit table grants and application conventions | Possible with strict ownership; easier accidental coupling and privilege mistakes; shared failure domain | Low initial complexity; efficient joins | Low overhead; good local fit, weaker structural separation |
| **B — Ownership-aligned multi-schema (accepted)** | One instance, platform database with owner-aligned schemas, separate Keycloak database, separate roles and hybrid EF/SQL access | Strong logical privilege boundary when grants enforced; shared engine failure domain | Moderate role/mapping complexity; efficient owner-local queries and transactions | Low–moderate overhead; excellent Compose fit |
| C — Database-per-application on shared instance | Separate Governance, Broker and Keycloak databases in one engine | Stronger logical isolation; no ordinary cross-database FK; independent restore may create inconsistent histories | Moderate–high coordination complexity; efficient local queries | Moderate overhead; very good local fit |
| D — Physically independent instances | Dedicated database containers, roles and volumes | Better engine/process isolation; shared host failure remains | High configuration and recovery complexity; higher resource cost | High overhead; disproportionate for V1 |

A is acceptable only with enforced ownership and no unrestricted shared runtime identity. C is the closest alternative if stronger database separation becomes necessary. None guarantees host-level availability.

## Accepted decision

1. Run one PostgreSQL 19 instance in Docker Compose with a persistent volume. Use one primary platform database, with explicit schemas aligned to Governance and Broker ownership, and a separate Keycloak-owned database within the same instance, subject to compatibility qualification. Do not introduce an independent database server per module or application.
2. Governance owns registry, policy activation and decision coordination, delegation, approval, immutable invocation intent, constrained execution authority and its durable processing responsibilities. Broker owns execution preparation, admission association, dispatch commitment, attempts, effect/result/delivery state, recovery and restricted credential cleanup metadata. Owner-local evidence belongs to the relevant producer; final audit storage remains Domain 12.
3. Gateway does not receive direct authoritative database access; use authenticated owner contracts for governed operations and lifecycle queries. Agent, Ollama and OPA do not receive platform database privileges. Keycloak owns IAM data; Vault owns secret material and applicable credential leases. No second IAM or secret store is created.
4. Enforce workload ownership through distinct database runtime roles and credentials, scoped object privileges, separate migration/DDL privileges, controlled connection permissions, role inheritance, default grants, public schema permissions and schema search paths. Prefer non-login object owners. Normal application identities must not be superusers, unrestricted schema owners or shared cross-deployment identities. Verify effective privileges rather than assuming schema names confer protection.
5. Preserve explicit module contracts inside the Governance modular monolith. Modules may coordinate legitimate owner-local transactions but cannot mutate another module's private entities as a shortcut around domain rules. Code boundaries are architectural controls, not adversarial process isolation.
6. Preserve authenticated HTTP/JSON owner contracts across deployments. Broker independently verifies authority and uses Governance's authenticated conditional consumption contract under 08.02; it cannot directly read or mutate private Governance tables as a substitute. Governance obtains Broker outcomes through authorized contracts, not direct mutation. Cross-owner associations use stable identifiers rather than shared persistence entities or unrestricted joins. Shared physical storage does not authorize cross-service transactions.
7. Adopt EF Core 10 with Npgsql for ordinary relational entity persistence and queries. Supplement with explicit parameterized SQL for specialized operations requiring precise database semantics (e.g., conditional transitions, work claiming, admission and dispatch commitment), or use EF mechanisms where they expose equivalent tested semantics. Exact SQL, isolation and locking remain 10.03. EF Core/Npgsql are justified by the existing .NET stack, maintainable relational mapping and no additional service footprint; qualify package versions and actual PostgreSQL 19 behavior.
8. Use distinct application-owned persistence contexts, conceptually `GovernanceDbContext` and `BrokerDbContext`. A single Governance context may map related modules into owned schemas and support legitimate coordinated transactions; no mandatory context per module. Do not introduce a global shared cross-deployment context. Use focused persistence interfaces for important domain responsibilities; no mandatory generic repository framework or redundant Unit of Work abstraction over EF Core.
9. Bound connection pools and database resource consumption, measure local overhead, and preserve path-specific safe degradation on unavailable authoritative state. No privileged fallback, fabricated completion or unsafe acknowledgment of durable responsibility. Exact pool sizing, timeout and resource budgets remain subject to calibration.
10. Keep database credentials individually scoped and outside source control, consistent with Domain 09. Database/Vault administrative bootstrap must remain non-circular. No downstream secret values in PostgreSQL. Exact credential provisioning, rotation, network/TLS enforcement and migration execution remain with their owning decisions.

### Logical deployment and ownership view

```mermaid
flowchart TD
    A[Agent or MCP client] --> G[MCP Gateway]
    G -->|Authenticated HTTP JSON| C[Governance Service]
    C <-->|Authenticated owner contracts| B[Secure Execution Broker]
    K[Keycloak] --> KD
    subgraph PG[PostgreSQL 19 container]
        subgraph DB[Platform database]
            GD[(Governance-owned schemas)]
            ED[(Broker-owned schemas)]
        end
        KD[(Keycloak database)]
    end
    C -->|Scoped Governance runtime role| GD
    B -->|Scoped Broker runtime role| ED
    C --> O[OPA]
    B --> O
    B --> V[Vault]
    B --> M[Protected MCP servers]
```

Logical access view, not a finalized network ACL, sequence or database grant script.

### Illustrative schema inventory and runtime access

| Schema / database | Governance | Broker | Gateway | Keycloak |
|---|---|---|---|---|
| `registry` | Scoped | None | None | None |
| `policy` | Scoped | None | None | None |
| `delegation` | Scoped | None | None | None |
| `approval` | Scoped | None | None | None |
| `governance` (intent/authority) | Scoped | None | None | None |
| `execution` | None | Scoped | None | None |
| `credential_lifecycle` | None | Scoped | None | None |
| `keycloak` database | None | None | None | Scoped |

Illustrative platform database name: `mcp_governance`. Scoped does not mean unrestricted CRUD on all owned tables: immutable records and transitions require appropriate grants and owner rules. Broker policy evaluations produce Broker-owned evidence or use an authorized evidence contract; they do not require private Governance writes. Investigation access remains Domain 12.

| Candidate role | Responsibility |
|---|---|
| `governance_owner`, `broker_owner` | Non-login ownership roles preferred |
| `governance_runtime`, `broker_runtime` | Independently scoped runtime access |
| `keycloak_runtime` | Keycloak-owned database access |
| `migration_runner` | Controlled owner-specific migration privileges, unavailable to normal runtime |
| `evidence_reader` | Optional restricted investigation access; not selected as a mandatory role |

### Data access responsibilities

```mermaid
flowchart TD
    H[Application handler] --> P[Module-owned persistence contract]
    P --> Q{Operation semantics}
    Q -->|Ordinary persistence| EF[EF Core 10]
    Q -->|Specialized operation| SQL[Parameterized SQL or equivalent EF operation]
    EF --> N[Npgsql]
    SQL --> N
    N --> DB[(Owned PostgreSQL state)]
```

Ordinary persistence includes registry revisions, delegation records, approvals, policy metadata and history queries. Specialized operations may include atomic authority consumption, work claiming, dispatch commitment and idempotency enforcement. Use typed parameters, explicit result semantics and owner-local transaction participation as applicable; do not hide security transitions behind generic CRUD.

```csharp
public interface IExecutionAuthorityStore
{
    Task<AuthorityRecord?> GetAsync(Guid authorityId, CancellationToken ct);
    Task<AuthorityConsumptionResult> TryConsumeAsync(
        AuthorityConsumptionRequest request, CancellationToken ct);
}
```

Illustrative Governance-owned persistence interface, not a public Broker SQL interface or finalized API.

## Rationale and consequences

B balances enforced workload-level ownership with local resource efficiency and maintainable relational persistence. A provides less structural clarity; C offers stronger logical separation but increases cross-database coordination; D adds independent engines without eliminating the shared host failure domain. B preserves the accepted modular Governance and independent Broker architecture without introducing messaging or workflow infrastructure.

**Benefits:** enforceable scoped access, efficient owner-local transactions, focused persistence tests, clear module schema organization, bounded connection footprint, and explicit data access semantics.

**Costs/risks:** shared engine failure and resource contention, incorrect role/default grants, accidental cross-owner dependencies, module coupling within Governance, mixed EF/SQL transaction integration, migration privilege misuse and Keycloak compatibility uncertainty.

**Mitigations:** least-privilege roles, explicit owner contracts, architecture and real-database permission tests, controlled migrations, bounded pools, qualified versions and fail-safe degradation. Recovery coordination remains 10.04.

| Related ADR | Required consequence |
|---|---|
| 02.03–02.05 | Owner contracts, authoritative state and path-specific safe failure. |
| 03.03–03.05 | Explicit module access, durable owner-local processing and bounded resources. |
| 06.03 | Governance-owned delegation. |
| 07.03–07.04 | Governance-owned activation and registry trust metadata. |
| 08.01–08.02 | Governance-owned review and authority; consumption via authenticated owner contract. |
| 08.03–08.05 | Broker-owned execution lifecycle and effect evidence. |
| 09.01–09.02 | Scoped database credentials and no persisted downstream secrets. |
| 10.03 | Transactions, concurrency, work claiming, durable handoff and ordering. |
| 10.04 | Migrations, retention, backup and replay-safe restore. |
| 11.01–11.03 | Volume packaging, network access, TLS and credential injection. |
| 12.03–12.05 | Authorized evidence access and audit integrity. |
| 13.01–13.05 | Architecture, permissions, real database behavior and operational tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-10.01-01 | Start PostgreSQL 19 through Compose | Qualified stable database runtime becomes ready. |
| V-10.01-02 | Governance accesses owned schemas | Permitted operations succeed. |
| V-10.01-03 | Governance attempts Broker-owned execution mutation | Database permission denied. |
| V-10.01-04 | Broker attempts to modify approval records | Database permission denied. |
| V-10.01-05 | Broker attempts direct authority consumption through SQL | Database permission denied. |
| V-10.01-06 | Gateway attempts direct authoritative persistence access | No authorized database access available. |
| V-10.01-07 | Runtime role attempts unauthorized DDL | Rejected. |
| V-10.01-08 | Application accesses Keycloak-owned database without permission | Rejected. |
| V-10.01-09 | PostgreSQL container restarts | Required committed application state remains available. |
| V-10.01-10 | PostgreSQL becomes unavailable | Affected privileged progression fails safely. |
| V-10.01-11 | Architecture dependency validation | No unauthorized cross-module persistence dependency. |
| V-10.01-12 | Database credential inspection | Individually scoped workload credentials; no shared superuser. |
| V-10.01-13 | Npgsql and EF Core qualification | Required PostgreSQL 19 operations behave correctly. |
| V-10.01-14 | Connection and resource measurement | Bounded database resource use demonstrated. |
| V-10.01-15 | Agent attempts alternate database access | Authoritative state cannot be accessed or modified. |

---

# ADR-10.02 — Tool Registry, Policies, Approvals & Execution History Data Models

**Status:** Accepted  
**Selected:** B — Revisioned Relational Core with Structured JSONB & Lifecycle Evidence  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 02–10, 12–13

## Context and architectural problem

A mutable CRUD model containing only tools, policies, approvals and executions cannot adequately preserve historical contract identity, exact intent, current review applicability, single-use authority, dispatch uncertainty or independent result and credential cleanup outcomes. The platform requires durable current state and sufficient historical evidence to reconstruct decisions without indiscriminate storage of sensitive payloads. The model must preserve previously accepted state machines rather than invent competing lifecycle semantics.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Conventional relational CRUD | Normalized mutable current records, supplementary history where needed | Strong relational integrity; historical contract and binding ambiguity without revision enhancements | Low initial complexity; efficient current-state queries | Low overhead; excellent footprint, conditional security fit |
| **B — Revisioned relational hybrid (accepted)** | Normalized current state, immutable revisions and intent, bounded JSONB, explicit lifecycle and append-oriented evidence | Strong traceability and structural integrity; clear concurrency and ownership boundaries | Moderate complexity; efficient indexed state/history queries | Low–moderate overhead; excellent local fit |
| C — JSONB-centric documents | Aggregate documents with limited relational metadata | Flexible but weaker focused constraints and potential shared-row contention; owner separation still mandatory | Moderate complexity; query-dependent performance | Moderate overhead; feasible, weaker primary model fit |
| D — Event Sourcing | Authoritative event streams and current-state projections | Rich history; stream concurrency, replay and projection freshness require careful enforcement | High complexity and projection/replay costs | High overhead; disproportionate for V1 |

A and C require substantial enhancements to satisfy accepted immutable binding and ownership requirements. D does not automatically establish tamper-proof audit or exactly-once external effects; a stale projection cannot authorize consumption. Comparisons are qualitative.

## Accepted decision

1. Use a normalized relational core for stable identifiers, ownership, authoritative lifecycle state, constraints, validity windows and relationships. Use immutable revisioned records for approved security-sensitive contracts and invocation intent. Maintain explicit current-state records with append-oriented historical evidence rather than full Event Sourcing.
2. Use bounded, validated structured JSONB for variable-shaped MCP schemas, validated arguments, applicable obligations and selected metadata. Keep fields required for ownership, uniqueness, lifecycle transitions and frequent authorization queries in typed relational columns. Do not make arbitrary JSON documents the primary authoritative state model.
3. Separate stable enrolled server/tool identities from approved immutable revisions, current trust state, upstream observations and trust transitions. A metadata observation cannot authorize a new contract. Preserve exact approved mapping, risk, effect/retry and credential-profile references; material changes follow 07.04.
4. Keep Rego source in version control and policy logic in immutable approved OPA bundles. PostgreSQL holds release/artifact metadata, authorized activation state/history, authoritative dynamic context and minimized evaluation evidence. Distinguish required active release from actual evaluated revision; a recorded allow is not reusable invocation authority. Preserve 07.03 freshness and controlled activation guarantees.
5. Persist minimal stable issuer-qualified principal references and Governance-owned bounded delegation grants/scopes with validity and historical transitions. Keycloak remains authoritative for IAM. Historical attributes and grants do not substitute for current identity/delegation checks. Do not retain raw bearer tokens or duplicate password/role administration.
6. Persist immutable validated invocation intent, applicable principal/delegation binding, exact approved tool/route revision, resolved target, validated arguments, canonicalization version and SHA-256 digest under 08.02. Retain the qualified canonical representation or sufficient validated data to reproduce it deterministically. JSONB textual serialization is not itself the canonicalization contract. Material intent modification requires new intent and applicable fresh governance/review.
7. Separate durable approval request state, immutable human review decision and relevant lifecycle transitions. Preserve review deadline, post-approval usability, reviewed digest, applicable policy obligations, eligible reviewer identity and authorization evidence. Historical approval does not establish current applicability, consumed authority or successful execution.
8. Represent constrained execution authority separately from review and Broker execution. Preserve exact intent association, policy/review references, intended Broker identity, validity, authoritative state and durable single-use consumption association. Required uniqueness and immutable associations must be structurally enforceable. Exact consumption SQL, replacement and handoff ordering remain 10.03 and accepted Domain 08 rules.
9. Broker maintains a logical execution separately from admission association, individual attempts, dispatch commitment, transitions, permitted result and reconciliation evidence. An execution may have zero, one or multiple qualified attempts. Retry/recovery is subject to 08.04; no automatic new execution or blind non-idempotent replay. Preserve work ownership and attempt identity needed for later concurrency mechanisms.
10. Preserve independent lifecycle, external-effect, result-processing and delivery semantics under 08.05. Do not infer failure of an external effect from result withholding or client disconnect. Uncertainty remains explicit until qualified causal evidence resolves it; reconciliation does not prove success merely because a target is healthy.
11. Maintain restricted credential cleanup metadata separately from effect/result/delivery state, with necessary profile/lease references, validity and cleanup evidence. Lease references are restricted operational metadata. Never persist downstream passwords, bearer tokens, Vault session tokens, workload bootstrap secrets or unseal material. Do not reinterpret confirmed effect because cleanup failed.
12. Represent MCP Tasks through authorized mappings/projections of owner-maintained durable lifecycle state; identifiers confer no authority. Retain only bounded operation-specific non-sensitive MRTR continuation data where required, separate from approval. No separate general workflow database, duplicated authoritative Tasks state machine or mandatory durable transport-session store. Agent conversation context is not authoritative platform state.
13. Apply primary keys, appropriate owner-local foreign keys, uniqueness, not-null/check constraints and restricted mutation permissions for structural integrity. Retain candidate concurrency/version information as necessary; exact locking and transition algorithms remain 10.03. Constraints do not establish current OPA/Keycloak authorization. Cross-deployment references are validated via owner contracts, not shared private entities.
14. Index actual access paths for bounded registry, decision, approval, authority, execution and cleanup queries. Prefer ordinary B-tree indexes for scalar paths; add GIN indexes only when justified by actual JSONB queries. Exact DDL and performance qualification remain implementation work. Preserve minimized evidence, bounded payloads and authorized disclosure; final audit integrity/retention remains Domain 12 and 10.04.

## Logical data models (illustrative)

The following entity families and candidate fields describe required semantics, not a final physical ERD, table count, migration or mandatory column naming convention. Several entities may be combined or represented through owner-local records if all accepted semantics remain explicit.

### Registry and trust

| Entity | Candidate fields / responsibility |
|---|---|
| RegisteredServer | Stable enrolled server identity, current trust and applicable revision reference. |
| ServerRevision | Approved server connection/capability contract and trusted route identity. |
| RegisteredTool | Tool ID, server ID, public name, trust status, active revision, creation/update timestamps. |
| ToolRevision | Revision ID/number, tool and server revision references, upstream name, description, input/output schema, argument constraints, baseline risk, effect classification, retry contract, credential profile reference, contract digest, approval time/actor. |
| ToolObservation | Bounded upstream observation, provenance and time; not approved authority. |
| TrustTransition | Attributable enrollment, quarantine, disablement and reactivation history. |
| CredentialProfileReference | Trusted non-secret profile identity; no credential values. |

```mermaid
erDiagram
    REGISTERED_SERVER ||--o{ SERVER_REVISION : has
    REGISTERED_SERVER ||--o{ REGISTERED_TOOL : exposes
    REGISTERED_TOOL ||--o{ TOOL_REVISION : versions
    SERVER_REVISION ||--o{ TOOL_REVISION : supports
    REGISTERED_TOOL ||--o{ TOOL_OBSERVATION : observed
    REGISTERED_TOOL ||--o{ TRUST_TRANSITION : undergoes
    CREDENTIAL_PROFILE_REFERENCE ||--o{ TOOL_REVISION : referenced_by
```

Example: revision 1 approves a staging-only workload restart. A subsequent observed contract permitting production parameters cannot overwrite revision 1 or automatically establish trust. Earlier approvals retain their exact historical binding; continued applicability is independently revalidated.

### Policy releases and evaluations

| Entity | Candidate fields / responsibility |
|---|---|
| PolicyRelease | Release ID, source revision, artifact digest/reference, evaluation contract version, creation time; immutable release identity. |
| PolicyActivation | Candidate validation, authorized activation/rollback, actor, timing and observed active release. |
| ActivePolicyReference | Required active release and applicable activation state. |
| PolicyDecisionRecord | Decision ID, invocation ID where applicable, evaluation purpose, actual policy release, relevant tool/delegation/dynamic-state references, outcome, effective risk, reason codes, mandatory obligations, evaluated time. |

Release validation status may be associated separately from immutable release content. Governance owns policy activation; each evaluation producer retains attributable minimized evidence through its own boundary or legitimate evidence contract.

```mermaid
flowchart TD
    R[Version-controlled Rego] --> B[Immutable OPA bundle]
    B --> O[OPA runtime]
    G[Governance Service] -->|Activation metadata| DB[(Owned PostgreSQL state)]
    DB -->|Trusted dynamic context| G
    G -->|Typed policy input| O
    O -->|Decision and obligations| G
    G -->|Minimized evidence| DB
```

Policy activation metadata is not proof of actual loaded revision; mismatch blocks affected admission under 07.03. No database-managed arbitrary Rego authoring API or reusable positive decision cache is introduced.

### Identity, delegation and immutable intent

| Entity | Candidate fields / responsibility |
|---|---|
| PrincipalReference | Issuer, stable subject, applicable principal type and provenance. |
| DelegationGrant | Grant identity, requester, agent/client binding, validity, authoritative state. |
| DelegationScope | Tool/resource/argument restrictions. |
| DelegationTransition | Issuance, revocation and attributable historical changes. |
| InvocationIntent | Invocation ID, requester/agent/client references, delegation reference, exact tool/server revisions, resolved resource, validated arguments, canonicalization version, SHA-256 digest, creation time. |

Usernames and email addresses are not stable authorization identifiers. Retain separate business, security, protocol and diagnostic identities as required by 02.04. Do not derive a canonical digest by blindly hashing PostgreSQL JSONB text; validate ambiguous inputs under the accepted canonical profile and qualify reproducibility across components.

### Approval and execution authority

| Entity | Candidate fields / responsibility |
|---|---|
| ApprovalRequest | Approval ID, invocation ID, intent digest, governing decision reference, review obligation, current state, request time, review deadline, usable-until, candidate version. |
| ApprovalDecision | Decision ID, approval ID, reviewer issuer/subject, approve/reject, decided time, authorization evidence reference, reviewed digest. |
| ApprovalTransition | Attributable legal progression and invalidation evidence where needed. |
| ExecutionAuthority | Authority ID, invocation ID/digest, applicable review/policy references, intended Broker identity, issuance/expiry, current state, consumption association. |
| AuthorityConsumption | Durable single-use association and evidence linking authority to intended Broker lifecycle, where represented separately. |

```mermaid
flowchart TD
    I[Immutable invocation intent] --> P[Policy evaluation]
    I --> A[Applicable approval request]
    A --> D[Historical human decision]
    D --> V[Current applicability validation]
    P --> E[Constrained authority]
    V -->|Valid when required| E
    V -->|Invalid| X[Block progression]
    E --> C[Governance-owned single-use consumption]
    C --> B[Associated Broker execution]
```

Logical relationships only; approval is conditional on applicable obligations. The diagram is not the final dispatch sequence. An expired or invalidated review retains its historical decision but cannot authorize new progression. Authority reference is not authentication; consumption is not dispatch; dispatch is not confirmed effect.

### Broker execution and cleanup

| Entity | Candidate fields / responsibility |
|---|---|
| Execution | Execution ID, invocation/authority references, intent digest, lifecycle phase, effect outcome, result state, delivery state, preparation/admission/completion times, candidate version. |
| ExecutionAdmission | Verified association with Governance consumption and intended execution identity. |
| ExecutionAttempt | Attempt ID, execution ID, attempt number, candidate work generation, preparation time, dispatch commitment, observed response time, qualified receipt reference, attempt outcome, bounded error category. |
| ExecutionTransition | Historical lifecycle progression. |
| ExecutionResult | Permitted result representation and processing/availability state. |
| ExecutionReconciliation | Evidence causally associated with the original effect/attempt. |
| CredentialCleanupRecord | Cleanup ID, execution/attempt references where applicable, profile reference, restricted lease reference where necessary, issuance/expiry, cleanup status, last cleanup attempt. |

```mermaid
erDiagram
    EXECUTION ||--o| EXECUTION_ADMISSION : admitted_by
    EXECUTION ||--o{ EXECUTION_ATTEMPT : attempts
    EXECUTION ||--o{ EXECUTION_TRANSITION : progresses
    EXECUTION ||--o{ EXECUTION_RECONCILIATION : reconciles
    EXECUTION ||--o| EXECUTION_RESULT : produces
    EXECUTION ||--o{ CREDENTIAL_CLEANUP_RECORD : tracks
    EXECUTION_ATTEMPT o|--o{ CREDENTIAL_CLEANUP_RECORD : associated_with
```

Cardinalities are illustrative, not finalized DDL; replacement, continuation and retry semantics remain those of Domain 08. A timeout after possible dispatch requires uncertainty, not automatic repetition. Qualified reconciliation may resolve the original attempt; another attempt is permitted only under the accepted operation-specific contract. Local work generation cannot fence a remote target without qualified support.

| Illustrative situation | External effect | Result | Delivery |
|---|---|---|---|
| Successful operation | Confirmed success | Available | Delivered if evidenced |
| Success with result withheld | Confirmed success | Withheld | Governed response, as evidenced |
| Timeout after possible dispatch | Uncertain | Unknown | Error/uncertain response if delivered |
| Success followed by client disconnect | Confirmed success | Available where permitted | Unconfirmed |

Cleanup is independently tracked in all cases. Exact state labels follow 08.05, not this example.

### MCP lifecycle state

| Concern | Representation |
|---|---|
| Tasks | Authorized reference/mapping to authoritative invocation or execution lifecycle. |
| Task identifier/status/result/cancellation | Reference and owner-derived state, independently authorized. |
| MRTR continuation | Bounded operation-specific interaction state, non-sensitive validated response as needed. |
| Agent memory | Permitted lifecycle references only; no authoritative backend state. |
| Stateless transport | No mandatory durable stateful session store. |

### Candidate representations and access paths

| Data | Candidate representation |
|---|---|
| IDs | UUID columns |
| Owner-local relationships | Foreign keys where appropriate |
| Lifecycle state, risk, categories | Typed relational fields |
| Revision numbers | Integer/bigint and immutable revision records |
| Validity/timestamps | `timestamptz` |
| Authority associations | Relational fields and applicable uniqueness |
| SHA-256 digest | `bytea` or validated textual encoding |
| MCP schemas, validated arguments, obligations, observations | Bounded validated JSONB or qualified canonical representation as applicable |
| Raw credentials | Prohibited |

| Entity group | Candidate index access path |
|---|---|
| Registry/revisions | Tool name, server, trust status; tool ID and revision number |
| Policy releases/decisions | Artifact/release identity; invocation and evaluation time |
| Delegation | Applicable principal, validity and state |
| Approvals | Pending state and deadline |
| Authority | ID, invocation association and expiration |
| Executions/attempts | Execution/invocation ID, lifecycle phase; execution and attempt number |
| Cleanup | Pending cleanup and expiration |

Use primary keys, owner-local foreign keys, uniqueness, required fields, structural check constraints and restricted historical mutations. Candidate version fields support later concurrency design. Do not claim that constraints alone enforce policy, review eligibility, transition ordering or immutable evidence against a privileged administrator.

## Rationale and consequences

B preserves transactional current-state correctness and historical contract identity without introducing event-stream replay/projection infrastructure. A would need substantial revisions to preserve security history; C is useful selectively but weakens focused relational constraints as the dominant model; D adds lifecycle and replay complexity without removing the requirement for authoritative atomic admission.

**Benefits:** exact historical binding, focused relational integrity, explicit review/authority/execution distinctions, efficient bounded state queries, selective metadata flexibility, recovery and investigation support, no mandatory new service.

**Costs/risks:** more entities and revision coordination, JSONB/canonicalization mismatch, sensitive payload retention, accidental cross-owner relationships, inconsistent current/history updates, stale activation references and uncertainty after external dispatch.

**Mitigations:** immutable contracts, owner-local constraints, validated bounded metadata, canonical conformance tests, explicit lifecycle evidence, authorized owner contracts, transaction and restore qualification in 10.03–10.04, and evidence integrity/disclosure controls in Domain 12. Append-oriented records do not constitute tamper-proof audit.

| Related ADR | Required consequence |
|---|---|
| 02.04–02.05 | Separate identity classes, authoritative transitions and explicit uncertainty. |
| 03.04 | Owner-maintained durable processing entities. |
| 04.03 | Approved registry revisions distinct from observations. |
| 04.07–04.08 | Authorized Tasks projection and bounded MRTR state separate from approval. |
| 05.04 | Agent stores permitted references, not authoritative records. |
| 06.01–06.04 | Stable principal references and verifiable delegation. |
| 07.03–07.05 | Distinct policy releases, activation, evaluations, trust revisions, risk and obligations. |
| 08.01–08.02 | Immutable intent, historical review and single-use authority. |
| 08.03–08.05 | Execution preparation/admission, attempts, reconciliation and distinct outcomes. |
| 09.02 | Restricted cleanup metadata, no downstream secret values. |
| 10.03 | Atomic transitions, concurrency and handoff guarantees. |
| 10.04 | Immutable references, data lifecycle and replay-safe restoration. |
| 12.03–12.05 | Security evidence contracts, integrity and authorized investigation. |
| 13.01–13.05 | Deterministic database, concurrency and recovery validation. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-10.02-01 | Register a new MCP server and tool | Correct authoritative identities and references established. |
| V-10.02-02 | Approve a new tool revision | Historical revision remains unchanged. |
| V-10.02-03 | Observe changed upstream metadata | Observation does not automatically establish trust. |
| V-10.02-04 | Disable or quarantine an enrolled tool | Current trusted state correctly represented. |
| V-10.02-05 | Activate a new policy release | Actual release and activation evidence preserved. |
| V-10.02-06 | Retrieve historical policy decision | Relevant evaluated revision can be identified. |
| V-10.02-07 | Persist validated invocation intent | Canonical binding remains reproducible. |
| V-10.02-08 | Modify bound invocation arguments | Existing approval and authority cannot authorize modified intent. |
| V-10.02-09 | Approval expires | Historical decision remains; current usability does not. |
| V-10.02-10 | Revoke delegation | Historical grant attribution retained; invalid authority cannot progress. |
| V-10.02-11 | Duplicate authority association | Structural uniqueness enforced as applicable. |
| V-10.02-12 | Multiple qualified execution attempts | Attempts correlate to the correct logical execution. |
| V-10.02-13 | Timeout following possible dispatch | Uncertainty remains explicitly representable. |
| V-10.02-14 | Result delivery fails after successful mutation | Confirmed external effect remains unchanged. |
| V-10.02-15 | Credential cleanup fails after success | Independent cleanup uncertainty preserved. |
| V-10.02-16 | Inspect persistent execution data | No raw downstream secrets or bearer tokens. |
| V-10.02-17 | Invalid entity relationships | Applicable database integrity constraints reject records. |
| V-10.02-18 | Unauthorized historical record mutation | Rejected through applicable permissions and owner contracts. |
| V-10.02-19 | Retrieve authorized MCP Task status | Correct authoritative lifecycle projection returned. |
| V-10.02-20 | Reconstruct a governed invocation | Intent, policy, review, authority, execution and attempt references correlate. |

---

## 3. Combined persistence architecture and operational evidence

```mermaid
flowchart TB
    A[AI agent] --> G[MCP Gateway]
    G <-->|Authenticated HTTP JSON| GOV
    subgraph GOV[Governance Service]
        R[Registry] --> GP[Governance persistence]
        P[Policy and risk] --> GP
        D[Delegation] --> GP
        AP[Approval] --> GP
        AU[Intent and authority] --> GP
    end
    GOV <-->|Authenticated lifecycle contracts| BR
    subgraph BR[Secure Execution Broker]
        V[Independent verification] --> E[Execution lifecycle]
        E --> BP[Broker persistence]
        RC[Recovery and reconciliation] --> BP
        CL[Credential lifecycle] --> BP
    end
    subgraph PG[PostgreSQL 19 container]
        subgraph DB[Platform database]
            GS[(Governance schemas)]
            BS[(Broker schemas)]
        end
        KS[(Keycloak database)]
    end
    GP -->|EF Core and selective SQL| GS
    BP -->|EF Core and selective SQL| BS
    K[Keycloak] --> KS
    GOV --> O[OPA]
    BR --> O
    BR --> VA[Vault]
    BR --> M[Protected MCP servers]
```

Illustrative high-risk operation lifecycle (not a final transaction or dispatch sequence):

1. Governance resolves the currently trusted capability and target mapping.
2. Governance establishes immutable validated intent and canonical digest.
3. OPA evaluates trusted context; Governance retains applicable decision and mandatory review evidence.
4. Governance creates durable request-bound review with validity windows.
5. Eligible human review decision is recorded separately from current applicability.
6. Governance establishes constrained authority following applicable current revalidation.
7. Broker durably prepares execution, independently verifies applicable conditions and obtains single-use consumption association through Governance's authenticated owner contract.
8. Broker acquires scoped credentials and follows accepted final verification, mandatory evidence and dispatch commitment conditions.
9. Broker records external effect, result and delivery separately, including uncertainty when necessary.
10. Broker reconciles applicable credential cleanup independently of the external effect.

The 35 validation requirements above supplement earlier accepted requirements. Suggested allocation: xUnit for domain and architecture tests; PostgreSQL 19 Testcontainers for real role/grant, constraint, EF/Npgsql mapping and persistence tests; deterministic MCP client/Python scenario runner for end-to-end faults, replay, bypass, evidence correlation and restart scenarios. Exact test organization and thresholds remain Domain 13 / 01.05. None of these tests is claimed executed or passed.

## 4. Explicit non-decisions and qualification register

| Open concern | Owning ADR |
|---|---|
| Transaction isolation, optimistic/pessimistic concurrency, row locks, conditional consumption, work claiming (`FOR UPDATE SKIP LOCKED` or alternatives) | 10.03 |
| Durable cross-component handoff, Transactional Outbox or alternative, idempotency uniqueness/conflict details, leases/fencing, cancellation/admission/dispatch and restrictive-change ordering | 10.03 |
| Migration execution/versioning, backup, replay-safe restoration, retention, archival and partitioning | 10.04 (with Domain 12 for audit retention) |
| Volume layout, network segmentation, TLS, runtime privileges, database credential provisioning/rotation | Domains 09–11 |
| Final structured audit schema, tamper-evident mechanisms, investigation access and database telemetry | Domain 12 |
| Executable tests, benchmarks and numeric targets | Domain 13 / 01.05 |
| Exact physical schema, package patches, image digest, driver/provider and Keycloak compatibility, canonicalization conformance | Implementation qualification within accepted boundaries |

A PostgreSQL transaction cannot atomically encompass Keycloak, OPA, Vault or protected MCP external effects. Unique constraints and durable records do not establish exactly-once external execution. Restoration must not resurrect consumed authority, stale ownership or invalidated grants. No claims of automatic rollback, universal recoverability or tamper-proof audit are made.

### Technical references

- [PostgreSQL 19 release announcement](https://www.postgresql.org/about/news/postgresql-19-released-3449/)
- [PostgreSQL version policy](https://www.postgresql.org/support/versioning/)
- [Docker Official PostgreSQL image](https://hub.docker.com/_/postgres)
- [Npgsql EF Core provider documentation](https://www.npgsql.org/efcore/)
- [Microsoft EF Core providers](https://learn.microsoft.com/en-us/ef/core/providers/)
- [Keycloak supported configurations](https://www.keycloak.org/server/supported-configurations)

The release announcement/version policy and EF provider availability were rechecked during consolidation. The remaining links are implementation qualification references, not evidence of successful image pulls or end-to-end compatibility. No new architectural choices are made by these references.

## 5. Batch completion and progress

| Slice | Status |
|---|---|
| 10.01 | Accepted — B |
| 10.02 | Accepted — B |
| 10.03 | Open |
| 10.04 | Open |

**Domain 10: 2/4 accepted. Overall: 47/63 accepted (74.6%); 16 remain open.** Domains 01–09 remain complete. ADR-000 remains Proposed. Both decision identities and all 35 batch validation requirements are retained. No earlier record is superseded, no unrelated slice is finalized, and no implementation or security qualification is implied.

**Next evaluation batch:** ADR-10.03 — Transactions, durable transitions and concurrency consistency; ADR-10.04 — Retention, migrations, recovery, backup and data lifecycle.


---

# Part II — Accepted batch ADR-10.03–10.04

> **Status:** Accepted — project owner explicitly selected B/B with no changes to the recommended architecture; requested verbatim consolidation of the previous batch.
> **Decision date:** 2026-11-28  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation:** Outstanding  
> **Supersedes:** None

## 0. Decision register and compatibility

| Slice | Accepted option | Decision |
|---|---|---|
| 10.03 | B — Risk-Tiered Transactional Consistency with Durable Idempotent Handoff | Owner-local short transactions, guarded transitions, Governance-ordered admission and final dispatch commitment, durable work claims and conservative recovery. |
| 10.04 | B — Controlled Database Lifecycle with Coordinated Backups and Replay-Safe Recovery | Owner-scoped migrations, coordinated logical backups, external recovery interlock, conservative restored-state invalidation and reference-aware retention. |

All 47 preceding accepted slices remain binding, including Part I's PostgreSQL 19 single-instance, owner-aligned schemas, separate Keycloak database, EF Core 10/Npgsql and selective SQL decisions. The authoritative predecessor list and INV-01–INV-14 in Part I apply unchanged. The core application boundaries remain Gateway, Governance and Broker; authenticated HTTP/JSON contracts, independent Broker verification, current identity and policy, canonical intent, single-use admission and separate effect/result/delivery/cleanup semantics remain mandatory. No reusable positive invocation decision caching. Ollama remains the only host-native runtime; no new persistent runtime dependency, cloud or Kubernetes is introduced. The local host and privileged administrator remain outside the containment claim. Numeric budgets remain provisional under 01.05.

Examples and suggested identifiers are illustrative, not physical DDL or wire specifications. Comparisons are qualitative. Acceptance does not imply successful implementation, compatibility, testing or benchmarks.

---

# ADR-10.03 — Transaction Boundaries, Durable State Transitions & Concurrency Consistency

**Status:** Accepted  
**Selected:** Option B — Risk-Tiered Transactional Consistency with Durable Idempotent Handoff  
**Affected domains:** 01–09, 10.01–10.04, 11–13

## Context and problem

Competing review commands, authority consumption, restrictive policy or delegation changes, cancellation, worker expiry and lost acknowledgments can invalidate an otherwise correct authorization path. Read-check-write without guarded mutation can allow multiple winners. Database ownership prevents cross-component private-state mutation; sharing an engine does not make HTTP, OPA, Keycloak, Vault or external MCP effects atomic with SQL. A committed admission is not a dispatch or successful effect. Recovery must distinguish known rollback from ambiguous commit and must never equate lost response or expired lease with absence of external effects.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Optimistic Concurrency with Conditional State Transitions | READ COMMITTED, version checks, compare-and-set, uniqueness, conditional claims, idempotent HTTP | Strong for single-row invariants; multi-row dependency races require complete predicates or shared ordering | Moderate; low ordinary contention, conflict retries | Low overhead; excellent footprint, less explicit coordination |
| **B — Risk-Tiered Transactional Consistency with Durable Idempotent Handoff (accepted)** | Selective optimistic and pessimistic coordination, security gate, durable claims, leases, exact association resolution | Explicit per-invariant ordering and crash recovery; cross-system limits remain | Moderate–high; short transactions, selective waits, measurable gate contention | Low–moderate; excellent local fit, no new service |
| C — Serializable-First Transaction Architecture | SERIALIZABLE security writes, bounded whole-transaction retry, uniqueness and explicit handoff | Strong owner-local isolation; external freshness and effects still require explicit contracts | Moderate–high; serialization aborts and tail latency | Moderate; very good local fit, unnecessarily broad default |
| D — Uniform Transactional Command Queue and Serialized Processing | Durable PostgreSQL command queue and ordered workers for most mutations | Ordered local commands; stale queued authority still requires checks | High; queue delays and head-of-line blocking | Moderate–high; universal use would revisit hybrid immediate/deferred processing |

All compliant alternatives must satisfy the same mandatory invariants. B is preferred for its explicit risk-sensitive control and fit with accepted 03.04 and 08.01–08.05, not because isolation alone solves authorization.

## Accepted decision

### 1. Owner-local transaction and consistency policy

1. Use short owner-local ACID transactions. Governance owns registry, policy activation, delegation, review, authority, admission and its evidence; Broker owns execution preparation, work claims, attempts, effect/result state and cleanup. No cross-owner private writes, shared unrestricted context or cross-service SQL transaction as a substitute for authenticated contracts.
2. Default to PostgreSQL `READ COMMITTED`, optimistic version checks for ordinary changes, conditional updates with affected-row verification for authoritative transitions, and explicit locks for coordinated multi-record invariants. Selectively use `SERIALIZABLE` when justified and qualified; do not mandate it for all operations.
3. Commit mandatory owner-local evidence with the corresponding security transition before acknowledging durable responsibility. Preserve WAL-backed durability for required state; no unlogged authoritative tables or asynchronous commit for required transitions. Domain 12 still owns the final audit pipeline and evidence integrity mechanism.
4. Use deterministic lock ordering (Governance gate before dependent security records), bounded command/lock/transaction times and connection pools. No external HTTP, MCP, OPA, Keycloak or Vault call inside a long-lived database transaction. External evidence is obtained outside, then relevant freshness/revision/binding is validated at the authoritative boundary. Check trusted current time after relevant lock waits; transaction-start timestamps cannot establish current expiry after a wait.
5. Use explicit typed transition interfaces rather than generic CRUD for security mutations. Unique, foreign-key, check and not-null constraints supplement application invariants; a constraint or successful SQL statement does not independently establish authority.

| Tier | Mechanism | Examples |
|---|---|---|
| Ordinary persistence | READ COMMITTED / optimistic concurrency | Metadata updates and reads |
| Authoritative state | Conditional mutation, constraints, atomic evidence | Review resolution and authority consumption |
| Coordinated security | Short explicit locks and guarded transitions | Restrictive invalidation, replacement and final commitment |
| External effects | Durable commitment, idempotent owner contracts and recovery | MCP dispatch, interrupted handoff and Vault issuance |

### 2. Authority consumption and replacement

Governance consumes execution authority through its authenticated owner contract. Validate exact invocation, canonical digest, intended Broker identity, current applicable delegation, tool trust, review, policy and obligations, expiry and cancellation. Atomically establish a single distinct admitted execution association per invocation and a single consumption association per authority, with mandatory evidence. Return the existing association only to an authorized caller with the same exact identity and intent; reject a conflicting execution. Historical confirmation does not grant new dispatch permission.

Replace expired unused authority only through explicit current revalidation for unchanged intent, with a new identity, after establishing no prior consumption or admission. Prevent competing usable authorities and multiple admissions; never reset consumed authority or silently renew review. A partial unique index on an explicit available state may support exclusivity, but expiry is checked separately, not using a changing current-time index predicate.

Illustrative fragment, not complete admission logic:

```sql
UPDATE governance.execution_authorities
SET state = 'Consumed', execution_id = @execution_id,
    consumed_at = clock_timestamp(), version = version + 1
WHERE authority_id = @authority_id AND invocation_id = @invocation_id
  AND intent_digest = @verified_digest
  AND intended_broker_id = @verified_broker_id
  AND state = 'Available' AND expires_at > clock_timestamp()
RETURNING authority_id, execution_id;
```

This fragment requires the surrounding authoritative ordering, validation, uniqueness and evidence transaction; zero rows requires typed conflict/invalidity or exact association resolution, not blind retry.

### 3. Governance security transition gate and final dispatch commitment

Use an initially platform-wide durable Governance transition gate and security-state generation, with narrower scopes only if justified by measured contention. The gate contains applicable admission state, generation and required policy release. All relevant restrictive changes (delegation revocation, quarantine, policy activation, review/authority invalidation and cancellation), admission and final security commitment participate in the same authoritative ordering. Advance generation on security-relevant changes; revalidate stale context rather than treating a generation as authority. Do not hold the gate across network calls. Ordinary reads need not acquire the exclusive gate.

Stage and validate candidate policy without invalidating a still-authorized release solely because staging failed. Close affected admission before changing the required loaded release, verify actual OPA artifact identity and commit the authorized release/generation before reopening. Ambiguous or mismatched policy remains blocked; rollback is explicit authorized activation, never implicit downgrade.

```mermaid
flowchart TD
    A[Candidate policy validated] --> B[Close affected gate transactionally]
    B --> C[Activate immutable bundle outside transaction]
    C --> D{Actual revision verified?}
    D -->|No| E[Keep affected progression blocked]
    D -->|Yes| F[Commit authorized revision and generation]
    F --> G[Reopen eligible paths]
```

Final dispatch uses the accepted two-stage commitment contract:

- Broker durably prepares one exact attempt with its work generation, eligible lifecycle and required local evidence; independently validates current authority, credentials and obligations.
- Governance registers the final commitment for that exact prepared attempt through an authenticated contract, ordered against restrictive changes and pre-commitment cancellation. Governance owns the security-gate association, Broker owns attempt state, transmission and observed effect.
- Broker durably resolves the matching commitment before external transmission. Only the original live eligible worker may proceed under applicable current validity, ownership, credential and continuation conditions. Admission is not indefinite permission.
- Cancellation or restriction ordered before commitment blocks prohibited progression. If commitment wins first, apply Domain 08 post-commitment semantics; do not claim automatic rollback or absence of effect. Resolve lost acknowledgment by exact attempt identity; confirmation of a prior commitment does not itself permit retransmission.

**Qualification obligation:** the owner contracts must prevent stale prepared attempts from winning a new commitment after superseding ownership or cancellation. A local generation read followed by a remote call is not atomic. During unresolved commitment, do not reassign the attempt for dispatch or acknowledge effective pre-commitment cancellation without authoritative resolution. This clarifies the accepted ordering and fencing requirements, not a new deployment or finalized wire algorithm. Test stale-worker, lost-acknowledgment and both cancellation/restriction orderings. External identity revocation has observation limits; neither a local fence nor this commitment is atomic with network transmission.

```mermaid
sequenceDiagram
    participant B as Broker
    participant BD as Broker state
    participant G as Governance
    participant GD as Governance state
    B->>BD: Commit exact prepared attempt and ownership
    B->>G: Request final commitment with verified binding
    G->>GD: Order against current restrictions and cancellation
    GD-->>G: Committed association or rejection
    G-->>B: Exact commitment outcome
    B->>BD: Persist resolved association and verify live ownership
    Note over B: Only eligible original attempt may transmit
```

### 4. Durable idempotent handoff

Persist stable Broker preparation before requesting authority consumption. Use authenticated idempotent owner contracts and exact identity resolution on lost acknowledgment or ambiguous commit. No new logical operation or authority is created to recover a previous admission. A durable lifecycle record can be the work obligation; use targeted transactional outbound records when a specific durable delivery obligation requires them. No mandatory generic Outbox, event bus, distributed transaction coordinator or workflow engine.

```mermaid
sequenceDiagram
    participant B as Broker
    participant BD as Broker DB
    participant G as Governance
    participant GD as Governance DB
    B->>BD: Persist EX-1001
    B->>G: Consume AUTH-501 for EX-1001
    G->>GD: Commit exact admission association
    GD-->>G: Committed
    G--xB: Response lost
    B->>G: Resolve exact admission
    G-->>B: Existing authorized association
    B->>BD: Persist resolved admission
```

### 5. Work claims, leases and generations

Use native .NET hosted workers in owning applications with PostgreSQL-backed durable claims. Select bounded eligible batches with `FOR UPDATE SKIP LOCKED`, atomically assign worker identity, increment monotonic generation and establish bounded database-time lease; commit before processing. Use indexed ready-work selection, bounded concurrency, per-upstream budgets, bounded renewal, backoff and separate execution/reconciliation eligibility. `SKIP LOCKED` is for queue-like selection, not authoritative consistency reads. Process-local primitives control capacity, not durable ownership.

```sql
WITH candidate AS (
    SELECT execution_id FROM execution.executions
    WHERE lifecycle_state = 'Ready' AND next_attempt_at <= clock_timestamp()
    ORDER BY next_attempt_at, execution_id
    FOR UPDATE SKIP LOCKED LIMIT @batch_size
)
UPDATE execution.executions AS e
SET lifecycle_state = 'Claimed', worker_id = @worker_id,
    work_generation = e.work_generation + 1,
    lease_expires_at = clock_timestamp() + @lease_duration
FROM candidate AS c WHERE e.execution_id = c.execution_id
RETURNING e.execution_id, e.work_generation, e.lease_expires_at;
```

Illustrative claim only; recovery eligibility and actual schema remain implementation work. Guard ownership-sensitive mutations by generation, worker, state and applicable expiry. Recover eligible pre-commitment work only after current checks and resolution of any pending commitment. Never reset committed work to ready merely because a lease expired. Fencing prevents stale local writes; external fencing requires a qualified target contract.

### 6. Idempotency, retry, cancellation and crash recovery

Distinguish submission deduplication, single-use admission, handoff identity, work ownership, target idempotency and result retrieval. Scope submission key by authenticated initiating context and operation namespace, bind to immutable intent; same key and intent returns existing authorized lifecycle, changed intent conflicts, unauthorized inspection is denied. Digest alone is not a universal idempotency key. Two intentional operations can have identical arguments.

Qualified read-only or target-repeat-safe operations may permit bounded continuation under current authority. Target idempotency must use stable logical operation identity and verified scope/retention; no universal MCP header. Non-idempotent or unqualified operations after possible dispatch require reconciliation or uncertainty, not blind retry. Separate transaction retry, safe admission resolution, credential issuance and effect retry budgets. Disable hidden SDK/transport retries that violate these rules.

Business cancellation is authenticated, authorized and ordered against admission and commitment; HTTP disconnect, host shutdown and processing deadline are distinct. Before admission or commitment, winning cancellation prevents corresponding progression. After commitment, record cancellation request and attempt cooperative interruption where qualified, then classify actual effect. Do not infer no effect from a cancellation token.

| Failure boundary | Recovery treatment |
|---|---|
| Before durable creation / preparation | Resolve stable identity if commit ambiguous |
| After invocation, pending review | Recover same eligible lifecycle; resolve authoritative review decision |
| After preparation, before consumption | Resume eligible admission |
| Consumption committed, response lost | Resolve exact association |
| Admitted, before commitment | Recover same eligible lifecycle under current conditions |
| Commitment acknowledgment lost | Resolve exact attempt; no blind dispatch |
| After commitment, no reliable no-dispatch evidence | Conservative possible-effect classification |
| After send, before durable outcome | Reconcile or retain uncertainty |
| After durable outcome | Return existing authorized result; no new mutation |
| Result processing interrupted | Recover result processing, not original effect |
| Cleanup interrupted | Recover eligible cleanup independently |

| Database condition | Treatment |
|---|---|
| `40001` serialization failure / `40P01` deadlock | Bounded safe whole-local-transaction retry |
| `23505` unique violation | Interpret specific invariant; resolve existing association or conflict |
| Optimistic conflict | Reload and revalidate |
| Lock timeout | Controlled contention failure or qualified retry |
| Connection lost during COMMIT | Resolve authoritative state before repeating |
| External timeout | Apply effect uncertainty rules, not SQL retry policy |

No automatic EF/Npgsql retry delegate may encompass a non-idempotent external effect. Fail safely when required authoritative state or pre-effect evidence is unavailable; unrelated ready paths may remain available. Preserve effect/result/delivery/cleanup distinctions.

## Rationale, consequences and mitigations

B preserves the accepted immediate/deferred architecture and data ownership, provides concrete concurrency controls without a new service and demonstrates partial-failure correctness. A requires extensive multi-record predicate discipline; C increases abort/retry burden without solving cross-service consistency; D introduces broad scheduling and lifecycle overhead.

Benefits: explicit single-winner transitions, stable handoff, bounded work ownership, recoverability and measurable local contention. Costs: gate contention, lock ordering, extra exact-association contracts, lease and ambiguous-commit complexity. Mitigate with short transactions, deterministic ordering, bounded budgets, guarded transitions, conservative recovery and deterministic race/crash tests. No exactly-once external effects, instantaneous revocation or automatic rollback is claimed.

| ADR | Consequence |
|---|---|
| 01.05 | Measure contention, latency, retries, throughput and recovery |
| 02.03–02.05 | Authenticated idempotent contracts, stable identities and authoritative ordering |
| 03.03–03.05 | Domain-specific persistence interfaces, hosted claims and distinct retry semantics |
| 04.07–04.08, 05.05 | Authorized lifecycle projection; no agent replay of uncertain operations |
| 06.03–06.04 | Current identity and delegation evidence participates in applicable checks |
| 07.03–07.05 | Activation, trust invalidation and mandatory obligations share security ordering |
| 08.01–08.05 | Concrete approval, admission, commitment, cancellation and recovery controls |
| 09.02 | Credential acquisition and cleanup respect ownership/continuation |
| 10.04 | Restore invalidates stale ownership and executable authority |
| 12 | Observe contention, backlog, retries, ambiguity and required evidence |
| 13 | Deterministic concurrency, crash, replay and fault validation |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-10.03-01 | Concurrent competing approval decisions | One authoritative legal review resolution |
| V-10.03-02 | Concurrent authority consumption | One distinct admitted execution association |
| V-10.03-03 | Repeated consumption for identical execution and intent | Existing authorized association returned |
| V-10.03-04 | Consumed authority submitted for a different execution | Conflicting admission rejected |
| V-10.03-05 | Concurrent authority replacement | No competing usable authorities or admissions |
| V-10.03-06 | Authority expires during lock wait | No admission under expired validity |
| V-10.03-07 | Delegation revoked before admission | Subsequent admission blocked |
| V-10.03-08 | Admission precedes delegation revocation | Historical admission preserved; further progression follows current requirements |
| V-10.03-09 | Policy activation races with admission | Defined authoritative ordering maintained |
| V-10.03-10 | Tool quarantine races with admission | Invalidated tool cannot establish subsequent prohibited admission |
| V-10.03-11 | Restrictive change precedes final dispatch commitment | Commitment rejected |
| V-10.03-12 | Commitment precedes restrictive change | Post-commitment semantics preserved without false rollback claims |
| V-10.03-13 | Stale security generation supplied | Revalidation required; no stale-context authorization |
| V-10.03-14 | Mandatory transition evidence write fails | Applicable security transition does not commit |
| V-10.03-15 | Governance consumption response lost | Exact historical admission resolved without new consumption |
| V-10.03-16 | Concurrent Broker work claims | No conflicting active local claim for the same work |
| V-10.03-17 | Worker lease expires before commitment | Same eligible lifecycle safely recoverable |
| V-10.03-18 | Stale worker generation attempts mutation | Rejected |
| V-10.03-19 | Worker crashes after dispatch commitment | No unjustified repeated transmission |
| V-10.03-20 | Dispatch commitment acknowledgment lost | Resolve exact attempt; no blind dispatch or new commitment |
| V-10.03-21 | Identical scoped idempotency submission | Existing authorized lifecycle resolved |
| V-10.03-22 | Same idempotency key with modified intent | Explicit conflict |
| V-10.03-23 | Cancellation wins before admission | Admission prevented |
| V-10.03-24 | Cancellation wins before dispatch commitment | Protected attempt prevented |
| V-10.03-25 | Cancellation occurs after commitment | Accurate effect/uncertainty classification |
| V-10.03-26 | Serializable transaction conflict | Bounded safe local transaction retry |
| V-10.03-27 | PostgreSQL deadlock | Controlled retry or explicit failure; no duplicated external effect |
| V-10.03-28 | Connection failure during transaction commit | Authoritative state resolved before repeating mutation |
| V-10.03-29 | Upstream timeout after possible effect | No blind non-idempotent retry |
| V-10.03-30 | Result delivery fails after confirmed mutation | Existing outcome preserved |
| V-10.03-31 | External dependency stalls | No database transaction held across stalled network call |
| V-10.03-32 | Unauthorized cross-owner transaction | Database privileges and application contracts prevent mutation |
| V-10.03-33 | Unavailable PostgreSQL authoritative state | Affected privileged progression blocked |
| V-10.03-34 | Concurrent workload under declared local conditions | Lock contention, retries, throughput and latency measured |

---

# ADR-10.04 — Retention, Migrations, Recovery, Backup & Data Lifecycle

**Status:** Accepted  
**Selected:** Option B — Controlled Database Lifecycle with Coordinated Backups and Replay-Safe Recovery  
**Affected domains:** 01–13

## Context and problem

A backup taken before consumption may restore an authority as available even though the corresponding external mutation already occurred. The same problem applies to lost idempotency records, stale worker claims, revoked delegation, old reviews and policy or credential configuration. Database recovery is not security recovery. Schema changes and premature retention can also remove evidence required to distinguish legitimate progression from replay. PostgreSQL, Keycloak, Vault, OPA and external targets cannot be assumed to share a recovery point.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Minimal Database Lifecycle with Manual Logical Backups | Manually invoked migrations, logical dumps, cleanup and restore runbooks | Safe only with full replay and reconciliation controls; manual omission risk | Low runtime cost; backup-dependent recovery | Moderate recurring human effort; excellent Docker fit |
| **B — Controlled Database Lifecycle with Coordinated Backups and Replay-Safe Recovery (accepted)** | Reviewed migrations, coordinated logical backups, protected manifests, external recovery interlock, reference-aware cleanup | Explicit security recovery and conservative lost-interval handling | Moderate engineering, low steady-state overhead; backup maintenance pauses | Low–moderate overhead; excellent local fit |
| C — Physical Backups with Continuous WAL Archiving and PITR | Base backups, continuous WAL archive, recovery timelines | Smaller potential database loss window; still requires security recovery | Moderate–high; archive I/O and storage | High archive-chain management; very good future enhancement |
| D — Comprehensive Automated Database Resilience Architecture | Physical backups, WAL, replication, controlled failover and orchestration | Better process availability; lag and promotion can lose security state; no host HA | High resource and coordination cost | Highest overhead; requires reconsideration of single-instance 10.01 |

All alternatives require replay-safe recovery. B is selected for reproducibility and bounded local resource cost; PITR and replication remain optional future enhancements, not V1 requirements.

## Accepted decision

### 1. Controlled owner-scoped migrations

Maintain version-controlled EF Core migrations and separate migration histories for Governance and Broker. Keycloak owns its own schema upgrade; application EF migrations never modify its tables. Use reviewed generated PostgreSQL migration SQL as the default integrated-environment artifact, executed by a controlled one-shot runner with owner-scoped privileges, not normal application runtime credentials. Migration bundles may be qualified as packaging alternatives under the same controls. No additional permanent deployment.

Serialize migration invocations. Enter controlled maintenance, close affected admission/dispatch, quiesce relevant writers and record unresolved work; take a verified pre-migration backup for security-sensitive/destructive changes. Apply only permitted owner changes; verify migration history, schema compatibility, constraints and effective roles before operational readiness. Incompatible or partially migrated state remains blocked; security readiness requires applicable additional checks. Do not run unrestricted startup migrations from every replica.

| Change | Treatment |
|---|---|
| Add optional field | Reviewed ordinary migration |
| New required field | Backfill and validate before enforcement |
| Approval/authority representation | Preserve historical binding and consumed associations |
| Canonical intent format | Preserve historical canonicalization version and digest semantics |
| Remove historical fields | Verify reference, evidence and replay obligations |
| Add uniqueness | Detect existing conflicts before enforcement |
| Change grants | Test effective privileges and owner boundaries |
| Destructive change | Explicit authorization, verified backup and recovery plan |

Prefer safe forward fixes. A down migration is not necessarily a security rollback. Restoring a pre-migration backup invokes the complete replay-safe recovery procedure.

```mermaid
flowchart TD
    A[Authorized maintenance] --> B[Block new protected progression and quiesce writers]
    B --> C[Capture required backup]
    C --> D[Run reviewed owner-scoped migrations]
    D --> E{Schema and permissions compatible?}
    E -->|No| F[Remain blocked and recover]
    E -->|Yes| G[Operational readiness checks]
    G --> H[Applicable security readiness checks]
```

### 2. Coordinated logical backup sets

Use PostgreSQL logical custom-format backups as V1 default. A platform database dump captures the Governance/Broker schemas in one consistent database snapshot; independent Keycloak dumps, Vault Raft snapshots and target state are not part of that atomic snapshot. Establish an authorized maintenance boundary: block new protected admission/dispatch, quiesce relevant workers, governance/identity/credential writers where practicable, and resolve or record in-flight work and uncertain effects. Capture and verify a coordinated set before resuming eligible processing. No distributed atomic snapshot claim.

| Artifact | Purpose |
|---|---|
| Platform custom-format dump | Authoritative Governance and Broker state |
| Keycloak database dump | Identity-provider state |
| Role/grant definitions | Reestablish intended privileges and ownership |
| Migration and software version metadata | Compatibility and provenance |
| Policy release manifest and approved artifacts | Required/actual policy reconciliation |
| Vault single-node Raft snapshot | Vault-managed state under ADR-09.01 |
| Recovery manifest and trusted checksums | Artifact identity, capture boundary, unresolved work and integrity |

`pg_dump` does not export all cluster-global objects. Prefer declarative non-secret role/grant provisioning and controlled credential reestablishment; sensitive role exports, including password verifiers if present, require restricted handling. Validate restored access before accepting traffic. Use protected authentication rather than command-line passwords. Example mechanism: `pg_dump --format=custom --no-password --dbname=mcp_governance --file=platform.dump` (not an executable runbook).

Use Python operational automation to invoke native tools, coordinate maintenance, verify manifests and run restore drills. Support periodic configurable, authorized on-demand, pre-migration, major security maintenance and destructive-test backups. No dedicated scheduling service is required. Backup frequency, exact commands, encryption mechanism, paths and numeric recovery objectives require qualification.

```mermaid
flowchart TD
    O[Authorized backup workflow] --> G[Close new protected progression]
    G --> Q[Quiesce relevant writers]
    Q --> E[Resolve or record in-flight work]
    E --> P[Platform and Keycloak logical dumps]
    E --> V[Vault Raft snapshot]
    E --> A[Policy and configuration artifacts]
    P --> M[Recovery manifest and integrity verification]
    V --> M
    A --> M
    M --> R[Resume eligible runtime]
```

### 3. Protected artifacts and recovery objectives

Store backups outside live database volumes, inaccessible to agent, Gateway and ordinary runtime roles. Use appropriate local access controls and encryption at rest, independently recoverable key material, trusted manifest/checksum verification and attributable minimized maintenance evidence. Never commit archives to Git or images. Manifests exclude raw credentials, unseal material and unnecessary payloads; archives themselves may contain sensitive database/identity/secret-store data and must be protected accordingly. Checksums alone do not prove authenticity against an actor who can alter both manifest and archive. Separate local storage does not guarantee survival of host loss; no host-level HA or disaster tolerance is claimed.

Measure actual recoverable data-loss window (RPO qualification), database recovery, application compatibility, security readiness and unresolved-operation reconciliation separately. Regular successful logical backups provide a backup-dependent potential loss window, not a guaranteed RPO; missed or inconsistent backups can enlarge it. Numeric RPO/RTO, retention and scheduling remain configurable pending 01.05 calibration. A short lost interval can still contain a privileged effect.

### 4. Replay-safe restoration and external interlock

Distinguish ordinary restart of intact current state from restoration of older/uncertain state. The latter requires mandatory security recovery mode. Restore into isolation; block protected admission and dispatch, stop/quiesce prior workers and prevent stale runtime instances from continuing. Validate artifacts, schema, roles and provenance. Establish a fresh unique recovery identifier, persist recovery progression and require applicable worker/authority context checks. Use a protected recovery interlock outside the restored PostgreSQL volume, controlled by authorized operational workflow; an in-database counter alone rolls back with the database and cannot detect restoration. Missing or inconsistent interlock/provenance fails closed. Keep it blocked across interruption until authorized readiness is established. Exact storage path, mounts and access controls remain Domain 11. This protects supported restore procedures, not arbitrary malicious host rollback.

```mermaid
flowchart TD
    A[Isolated restore] --> B[External recovery interlock blocks dispatch]
    B --> C[Validate artifacts, schema and roles]
    C --> D[Establish fresh recovery context]
    D --> E[Invalidate restored executable authority and review usability]
    E --> F[Quarantine historical unfinished work and lost-interval risks]
    F --> G[Reconcile identity, policy, credentials and targets]
    G --> H{Applicable security readiness established?}
    H -->|No| I[Keep affected paths blocked]
    H -->|Yes| J[Authorize controlled reopening]
    J --> K[Eligible new operations only]
```

Preserve historical evidence without granting restored state executable significance:

| Restored state | Required treatment |
|---|---|
| Available authority | Invalidate for executable use |
| Consumed authority | Preserve known association; never reset to available |
| Expired/invalidated authority | Preserve invalidity |
| Authority absent because created after backup | Do not reconstruct as fresh authority automatically |
| Historical approval decision | Preserve attribution; invalidate automatic post-restore usability |
| Prepared or admitted, apparently pre-dispatch | Quarantine; older state cannot prove no later dispatch |
| Committed or uncertain execution | Preserve possible-effect uncertainty; qualified reconciliation only |
| Confirmed historical outcome | Preserve subject to consistency validation |
| Missing post-backup execution/idempotency | Record lost-interval evidence gap; no automatic replay |
| Obsolete worker claim | Reject old recovery context and ownership |

New authority only through legitimate fresh or explicitly reconciled governance lifecycle under current requirements; never mint authority to bypass an ambiguous or consumed admission. Fresh review is required for legitimate new requests when current policy imposes it. Reject old submission namespaces for new execution, require fresh authenticated operation context, and prevent automatic replay. A fresh key/epoch does not prove that a business effect never occurred. Quarantine affected mutation capabilities/targets when lost-interval duplication risk cannot be excluded; use qualified target receipts/deduplication evidence and attributable operator resolution before lifting quarantine. If scope cannot be bounded, keep the broader affected scope blocked. Some historical effects may remain unresolved indefinitely. No automatic rollback, universal reconstruction or guaranteed loss-free recovery.

### 5. Dependency reconciliation

| Dependency | Required recovery treatment |
|---|---|
| Keycloak | Reconcile current intended identity/client configuration, delegation-related context, appropriate session/token invalidation and credential rotation. Restore alone does not invalidate existing JWTs; qualify actual signing-key, lifetime and current validation semantics. |
| OPA | Verify actual authorized loaded bundle identity against current intended configuration; restored pointer is historical until reconciled. No silent permissive downgrade. |
| Registry | Reestablish current approved trust, revisions and actual target mapping; no automatic trust from old observations. |
| Vault | Reconcile authentication/session state, static secret versions, dynamic leases, cleanup and actual target validity. Reestablish current credential configuration and bound orphan exposure. Operator-only unseal/recovery material remains separate. |
| Protected targets | Resolve possible effects using causal operation evidence, not merely healthy status; verify approved capability and credential contracts. |

Vault snapshot restoration does not revoke actual external credentials or undo effects. Keep cleanup status distinct from effect and delivery. No dependent path becomes security-ready on database availability alone.

### 6. Reference-aware retention and cleanup

Use semantic retention classes rather than one global TTL. Preserve active records, referenced immutable revisions, unresolved effects and mandatory replay/evidence obligations. Separate payload minimization from security metadata. Numeric durations remain configurable and subject to operation lifetimes, supported replay window, recovery horizon, disk budget and Domain 12 evidence requirements.

| Data class | Retention principle |
|---|---|
| Registry and approved configuration | Preserve while active or referenced |
| Historical tool revisions | Preserve while needed by intent, review or evidence |
| Policy releases and activation metadata | Preserve referenced evidence and required artifact identity |
| Delegation | Preserve active state and required historical attribution |
| Invocation intent | Preserve for lifecycle correctness and required evidence |
| Approval decisions | Preserve historical attribution under evidence policy |
| Authority consumption | Preserve throughout applicable replay-prevention lifetime |
| Execution attempts | Preserve for reconciliation and required evidence |
| Idempotency records | Preserve throughout supported duplicate-prevention scope |
| Result payloads | Minimize; shorter payload-specific retention allowed |
| Credential cleanup metadata | Preserve until obligations resolved and evidence retained; restrict lease references |
| MRTR interaction state | Short-lived, bounded and non-sensitive |
| Operational telemetry / audit | Coordinate with Domain 12 |
| Backup artifacts | Configurable protected recovery retention and deletion |

Where justified, compact replay-prevention tombstones may preserve invocation/authority identity, consumption association, digest, terminal classification, scoped idempotency and retention boundary without executable authority or reusable secret. Delete only after all applicable reference, replay, reconciliation, recovery and evidence obligations are satisfied. Expired result payloads must be reported as unavailable, not fabricated or regenerated by re-executing a mutation.

Use bounded owner-local cleanup via existing hosted workers or authorized maintenance commands, with terminal-state/reference checks, idempotent batches, protected policy, attributable evidence and recovery-aware gating. No mandatory partitioning, archival database or external cold-storage service in V1; add only with measured justification.

```mermaid
flowchart LR
    A[Active state] --> B[Terminal or superseded]
    B --> C{Still referenced or required?}
    C -->|Yes| D[Preserve]
    C -->|No| E{Retention obligations satisfied?}
    E -->|No| D
    E -->|Yes| F[Minimize or delete eligible payload/state]
    F --> G[Preserve required evidence or tombstone]
```

### 7. Operational lifecycle

| Activity | Required treatment |
|---|---|
| Ordinary restart / normal Compose shutdown | Preserve current PostgreSQL and Vault state; eligible lifecycle recovery under 10.03 |
| Redeployment | Verify compatible schema and applicable security readiness |
| Migration | Authorized owner-scoped maintenance |
| Restore | Mandatory security recovery mode and fresh recovery context |
| Fresh demonstration environment | Explicit provisioning and new environment identity/context |
| Destructive reset | Explicit authorization, bounded intended test resources and handling of outstanding target effects/credentials |

Deleting a volume does not undo target effects. No implicit destructive reset during normal shutdown. No additional permanent infrastructure is required for these workflows.

## Rationale, consequences and mitigations

B balances operational reproducibility, safe schema evolution, controlled backups and explicit replay-safe recovery with the bounded local architecture. A relies more heavily on manual discipline. C improves potential database recovery granularity but adds WAL management and does not eliminate external effect uncertainty. D increases resource, failover and split-brain complexity and requires revisiting 10.01.

Benefits: verifiable schema ownership, reproducible restore drills, explicit readiness and replay protection, bounded retention. Costs/risks: maintenance pauses, backup storage, potentially lost history, inconsistent dependency snapshots, interlock misconfiguration and manual reconciliation. Mitigate with protected artifacts, scoped privileges, tested manifests, conservative invalidation/quarantine, explicit operator reopening and deterministic recovery drills. Availability may be intentionally reduced when required evidence cannot be established.

| ADR | Consequence |
|---|---|
| 01.04–01.05 | Reproducible maintenance, backup and reset; measure database/security recovery separately |
| 02.05, 03.04–03.05 | Path-specific fail-safe recovery and worker maintenance barriers |
| 04.07–04.08, 05.04–05.05 | Historical protocol/agent references cannot recreate authority or auto-replay |
| 06.01–06.04 | Identity/token/delegation reconciliation |
| 07.03–07.05 | Actual authorized policy and registry trust qualification |
| 08.01–08.05 | Preserve review history, consumed authority and uncertainty |
| 09.01–09.02 | Vault snapshot, actual credential validity and cleanup coordination |
| 10.01–10.03 | Owner-specific migrations, constraints, stale claims and replay prevention |
| 11.01–11.04 | Volume/mount packaging, protected recovery interlock, backup and runtime controls |
| 12.03–12.05 | Final audit retention/integrity, authorized investigation and disclosure |
| 13.01–13.05 | Migration, backup, restore, replay and failure validation |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-10.04-01 | Fresh database initialization | Correct schemas, histories, ownership and permissions established |
| V-10.04-02 | Upgrade existing schema | Required historical state and security constraints preserved |
| V-10.04-03 | Runtime role attempts migration | Unauthorized DDL rejected |
| V-10.04-04 | Governance migration targets Broker objects | Unauthorized modification rejected |
| V-10.04-05 | Concurrent migration invocation | Controlled serialization or safe rejection |
| V-10.04-06 | Migration fails partially | Incompatible runtime remains blocked |
| V-10.04-07 | Application starts against incompatible schema | Security readiness denied |
| V-10.04-08 | Create coordinated backup | Required artifacts and recovery manifest produced |
| V-10.04-09 | Backup corruption or checksum mismatch | Backup rejected or quarantined |
| V-10.04-10 | Unauthorized backup artifact access | Access denied |
| V-10.04-11 | Inspect backup manifest | No unnecessary secrets or sensitive payloads |
| V-10.04-12 | Restore into isolated environment | Data and required structural integrity recovered |
| V-10.04-13 | Restored database starts with historical authority | Protected processing remains blocked |
| V-10.04-14 | Restore backup predating authority consumption | Previously consumed authority cannot become executable |
| V-10.04-15 | Restore historical approved review | Historical decision preserved without automatic current usability |
| V-10.04-16 | Restore obsolete worker claims | Old recovery context and ownership rejected |
| V-10.04-17 | Missing or inconsistent recovery interlock | Security readiness remains blocked |
| V-10.04-18 | Restore predating idempotency registration | No automatic replay of affected ambiguous operations |
| V-10.04-19 | Lost-interval non-idempotent execution | Affected work quarantined or explicitly reconciled |
| V-10.04-20 | Restored Keycloak configuration is outdated | Required current identity reconciliation enforced |
| V-10.04-21 | Restored policy reference differs from actual authorized policy | Affected progression blocked |
| V-10.04-22 | Restored Vault state contains superseded credential metadata | Credential validity reestablished before use |
| V-10.04-23 | Retention tries to delete referenced tool revision | Required revision preserved |
| V-10.04-24 | Retention tries to delete unresolved execution evidence | Required evidence preserved |
| V-10.04-25 | Retention tries to delete replay-prevention association prematurely | Deletion prevented |
| V-10.04-26 | Result payload expires | Payload minimized without changing confirmed effect |
| V-10.04-27 | Repeated cleanup invocation | Safe and idempotent behavior |
| V-10.04-28 | Ordinary container restart | Persistent authoritative state preserved |
| V-10.04-29 | Normal Compose shutdown | No unintended deletion of persistent state |
| V-10.04-30 | Destructive reset | Explicit authorization and bounded environment handling |
| V-10.04-31 | Recovery procedure interrupted | Restart remains fail-safe and recovery is resumable |
| V-10.04-32 | Complete restore drill | Database and security recovery times measured separately |

---

# Part III — Domain 10 completion record

## 1. Integrated persistence architecture

```mermaid
flowchart TB
    GW[MCP Gateway] --> GOV
    subgraph GOV[Governance Service]
        R[Registry, policy, delegation and review]
        A[Authority and admission]
        S[Security transition gate]
        GP[Owner-local persistence]
        R --> GP
        A --> S --> GP
    end
    GOV <-->|Authenticated exact association contracts| BR
    subgraph BR[Secure Execution Broker]
        W[Durable workers and generations]
        C[Prepared attempts and commitment resolution]
        E[Effect, result and cleanup]
        BP[Owner-local persistence]
        W --> C --> BP
        E --> BP
    end
    subgraph PG[Single PostgreSQL 19 container]
        GS[(Governance schemas)]
        BS[(Broker schemas)]
        KS[(Keycloak database)]
    end
    GP --> GS
    BP --> BS
    K[Keycloak] --> KS
    GOV --> O[OPA]
    BR --> O
    BR --> V[Vault]
    BR --> MCP[Protected MCP servers]
    OP[Authorized Python operational workflow] --> M[One-shot migrations]
    OP --> BK[Coordinated backup and restore]
    M --> PG
    PG --> BK
    V --> BK
    BK --> ST[(Protected backup artifacts)]
    ST --> I[External recovery interlock and reconciliation]
    I -.-> GOV
    I -.-> BR
```

Logical responsibilities, not final network topology, API, migration SQL or operational runbook. The recovery interlock is not an additional permanent service. Gateway has no authoritative database access. Shared infrastructure does not grant shared private-state mutation.

## 2. Validation and qualification

Part I retains all 35 original requirements. Part II adds 34 for 10.03 and 32 for 10.04, for **101 distinct Domain 10 validation requirements**. All earlier security and protocol acceptance requirements remain binding. Acceptance is architecture only; no tests are claimed executed or passed.

Use xUnit for deterministic transitions, binding and retry semantics; Testcontainers for real PostgreSQL privileges, migrations, claims, concurrency, ambiguous commits and restore behavior; Python scenario runner for integrated race, dependency fault, recovery and bypass demonstrations. Real agent behavior supplements, never replaces, independent deterministic security validation. Exact allocation remains Domain 13.

Priority integrated scenarios: competing consumption; lost admission acknowledgment; stale pre-commitment worker; restrictive policy race; cancellation before/after commitment; ambiguous external mutation; restoration predating consumption; inconsistent dependency restoration. Qualify stale preparation vs ownership transfer at final commitment explicitly. Measure contention, retries, backlog, recovery and resource cost under declared local workload. No numerical target is finalized here.

## 3. Remaining decisions and limitations

| Concern | Owner |
|---|---|
| Exact DDL, conditional SQL, lock scopes, owner contract fields and commitment handshake | Implementation under 10.01–10.03 and Domain 08 obligations |
| PostgreSQL 19 image digest, EF/Npgsql and Keycloak compatibility, actual canonicalization and target retry contracts | Implementation qualification |
| Worker batch sizes, leases, polling, retry budgets and resource constraints | Implementation / 01.05 / 11 |
| Migration and operational container packaging, volume layout, interlock storage, networks/TLS, credentials, hardening and backup encryption implementation | Domain 11 |
| Audit schema, tamper-evidence, access, telemetry and audit retention | Domain 12 |
| Backup interval, retention durations and numerical RPO/RTO | 01.05 calibration / operational configuration / Domain 12 where applicable |
| Executable tests, benchmarks and fault injection | Domain 13 |
| PITR, continuous WAL archiving, replication, generic event bus or generalized Outbox | Not mandatory in V1; future explicit justification |

Reference documentation for implementation qualification (not newly verified during consolidation): PostgreSQL [transaction isolation](https://www.postgresql.org/docs/current/transaction-iso.html), [explicit locking](https://www.postgresql.org/docs/current/explicit-locking.html), [SELECT and SKIP LOCKED](https://www.postgresql.org/docs/current/sql-select.html), [backup and restore](https://www.postgresql.org/docs/current/backup.html), [pg_dump](https://www.postgresql.org/docs/current/app-pgdump.html), [continuous archiving](https://www.postgresql.org/docs/current/continuous-archiving.html), EF Core [applying migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying). Version-specific behavior requires qualification against the selected stack. Part I's historical version statements and citations are retained verbatim, not independently reverified in this consolidation.

No universal exactly-once external effects, cross-system atomicity, instantaneous external revocation, arbitrary host rollback detection, host-level HA, universal outcome reconstruction or tamper-proof storage is claimed. The cross-owner final commitment mechanism requires explicit implementation qualification, including stale prepared attempts and ambiguous handoff. No predecessor is superseded. No unrelated domain is finalized.

## 4. Current decision register and project progress

| Slice | Status | Option |
|---|---|---|
| 10.01 | Accepted | B — Ownership-Aligned Multi-Schema Persistence with Hybrid Data Access |
| 10.02 | Accepted | B — Revisioned Relational Core with Structured JSONB & Lifecycle Evidence |
| 10.03 | Accepted | B — Risk-Tiered Transactional Consistency with Durable Idempotent Handoff |
| 10.04 | Accepted | B — Controlled Database Lifecycle with Coordinated Backups and Replay-Safe Recovery |

**Domain 10: 4/4 accepted. Domains 01–10 complete. Overall: 49/63 accepted (77.8%); 14 remain open.** ADR-000 retains its original Proposed status. The historical Part I status statements are preserved unchanged; this completion record establishes the current status.
