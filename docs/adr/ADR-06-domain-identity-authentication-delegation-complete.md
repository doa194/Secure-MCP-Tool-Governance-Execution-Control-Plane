# ADR-06 — Identity, Authentication & Delegation (Complete Domain Record)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — all four Domain 06 decisions  
> **Decision owner:** Project owner  
> **Completion date:** 2026-11-26  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Consolidation:** Original batch ADR-06.01–06.02 copied verbatim, followed by newly accepted ADR-06.03–06.04.

## Current authoritative decision index

| Slice | Option | Decision | Record |
|---|---|---|---|
| 06.01 | B | OIDC Authentication with a Normalized Multi-Principal Identity Model | Part I |
| 06.02 | B | Keycloak-Centric Workload Identity with OAuth Client Credentials | Part I |
| 06.03 | B | Application-Owned Bounded Delegation with Independent Workload Authentication | Part II |
| 06.04 | B | Hybrid Local JWT Validation with Risk-Aware Online Revalidation | Part II |

**Reading rule:** Part I reproduces the original source byte-for-byte, including historical open-decision lists, progress counts, headers and non-decisions register. These reflect the original acceptance point. Parts II and III resolve the remaining Domain 06 decisions and establish the current status without rewriting earlier decisions. Keep the original batch file in repository history if retiring its separate copy.

**Project progress:** Domains 01–06 complete; 33 of 63 slices accepted; 30 remain open.

---

## Part I — Original accepted batch ADR-06.01–06.02 (verbatim)

# ADR-06 — Identity, Authentication & Delegation (Batch 06.01–06.02)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Included decisions:** ADR-06.01 and ADR-06.02  
> **Status:** Accepted — project owner explicitly selected Option B for both slices, without additional modifications  
> **Decision date:** 2026-11-26  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (source status: Proposed; fixed constraints and invariants remain binding)  
> **Supersedes:** None  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Remaining Domain 06 decisions:** ADR-06.03 and ADR-06.04 remain open

## 0. Decision summary and compatibility review

| Slice | Accepted option | Decision |
|---|---|---|
| 06.01 | **B — OIDC Authentication with a Normalized Multi-Principal Identity Model** | Use Keycloak-managed human authentication, stable issuer-qualified subject identities, explicitly mapped coarse actor attributes and application-owned normalized principal models. |
| 06.02 | **B — Keycloak-Centric Workload Identity with OAuth Client Credentials** | Use distinct first-party workload identities, scoped machine access tokens and controlled credential acquisition outside inference; preserve independent delegated and execution authority. |

The owner confirmed B/B without modification. These are separate accepted decisions, not a merged identity/delegation mechanism. No conflict requiring revision of an accepted predecessor was identified. The diagrams, names, example claims, DTOs and credential flows below are explanatory, not independently accepted wire specifications. This record does not claim implementation success, measured performance or security qualification.

### 0.1 Source records

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` — ADR-01.01–01.03.
- `ADR-01-domain-operational-model-quality-attributes.md` — ADR-01.04–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` — ADR-02.01–02.02.
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.03–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete merged ADR-03.01–03.05 record.
- `ADR-04-domain-mcp-protocol-integration-complete.md` — ADR-04.01–04.08.
- `ADR-05-domain-ai-agent-local-inference-complete.md` — ADR-05.01–05.06.
- Domain 06 option evaluation and explicit B/B project-owner confirmation in the project conversation.

Current completion sections of merged predecessor records take precedence over historical open-decision lists. No predecessor is superseded. The original Proposed status of ADR-000 is unchanged.

### 0.2 Accepted predecessors and binding compatibility requirements

| ADR | Option | Binding consequence |
|---|---|---|
| 01.01 | B | Bounded governance product; curated representative capabilities; one demo agent and independent deterministic MCP client; UC-01–UC-08. |
| 01.02 | B | Distinct requester, agent, client, reviewer, administrator, operator and workload responsibilities. |
| 01.03 | B | FR-01–FR-15 and SEC-01–SEC-14; mandatory guarantees precede optional features. |
| 01.04 | B | Reproducible provisioning, controlled administration, path-specific security readiness and safe recovery. |
| 01.05 | B | Security and protocol correctness are hard gates; numeric budgets provisional until calibration. |
| 02.01 | B | Separate Gateway, consolidated Governance Service and Broker deployment boundaries. |
| 02.02 | B | Governance establishes constrained authority; Broker independently verifies before dispatch. |
| 02.03 | C | Authenticated versioned internal HTTP/JSON and explicit lifecycle-oriented contracts. |
| 02.04 | B | Separate security, business, protocol and diagnostic identities; immutable intent and authorized lifecycle access. |
| 02.05 | B | Path-specific fail-safe gating, authoritative transitions, freshness, required evidence and explicit uncertainty. |
| 03.01 | B | Responsibility-aligned modular applications. |
| 03.02 | B | Layered protocol-aware pipeline; SDK-integrated MCP endpoints and Minimal APIs for custom internal interfaces. |
| 03.03 | B | Capability-oriented modules, explicit contracts and selective dependency inversion. |
| 03.04 | B | Command-driven coordination, PostgreSQL-backed durable responsibility and native hosted workers where required. |
| 03.05 | B | Layered validation, typed outcomes, bounded concurrency, atomic transitions, lifecycle-aware cancellation and operation-specific resilience. |
| 04.01 | B | Governed virtual MCP Gateway; Broker owns independent upstream MCP client integration. |
| 04.02 | B | Primary 2026-07-28 revision; conditional 2025-11-25 compatibility; version-aware capability profiles. |
| 04.03 | B | Curated registry enrollment, trusted metadata/mappings and contextual discovery. |
| 04.04 | B | Tool-centric Gateway and bounded authorized platform-owned read-only resources. |
| 04.05 | B | Layered invocation, immutable intent, trusted routing and permitted result disclosure. |
| 04.06 | A | Stateless Streamable HTTP; per-operation security context; no runtime stdio or legacy SSE fallback. |
| 04.07 | B | Bounded modern Tasks for selected deferred operations; durable ownership and authorized lifecycle access. |
| 04.08 | B | Bounded modern MRTR with non-sensitive pre-execution form-style elicitation; clarification is not approval. |
| 05.01 | B | Single bounded demonstration agent with deterministic application controller. |
| 05.02 | B | Native Ollama adapter; fixed host-native Gemma 4 E4B; credentials outside inference. |
| 05.03 | B | Dynamic governed catalog and controlled MCP invocation adapter. |
| 05.04 | B | Bounded authenticated-context-scoped memory; selective lifecycle references; no historical authority. |
| 05.05 | B | Hybrid reasoning with deterministic workflow control. |
| 05.06 | B | Layered deterministic guardrails and independent behavioral security evaluation. |

### 0.3 Fixed technologies and security invariants

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native Ollama with Gemma 4 E4B; Keycloak; OPA plus application-level policies; PostgreSQL; HashiCorp Vault; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana; Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime workloads except Ollama are containerized. Host development/test tooling is permitted. No cloud IAM, Kubernetes, general inference gateway, multi-tenant organizational infrastructure or new mandatory runtime service is introduced. Additional libraries/services require recorded justification and qualification.

| Invariant | Preserved guarantee |
|---|---|
| INV-01 | Model content and caller assertions cannot grant authority. |
| INV-02 | Validated principal and applicable delegation context. |
| INV-03 | Least privilege across applicable identity, operation, resource and context constraints. |
| INV-04 | Deny by default; no privileged fallthrough. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Request-bound, bounded human approval. |
| INV-07 | Independent Broker verification before privileged dispatch. |
| INV-08 | Bypass resistance within the defined threat model. |
| INV-09 | Credential separation and intended recipient/scope. |
| INV-10 | Explicit uncertain outcomes and safe retry semantics. |
| INV-11 | Correlated, minimized security evidence. |
| INV-12 | Supported/negotiated MCP protocol correctness. |
| INV-13 | Independent deterministic security validation. |
| INV-14 | Explicit local host trust boundary. |

Docker networks and in-process module boundaries do not prove adversarial containment. No claim is made against a compromised host, privileged host administrator or kernel. Single-host operation is not HA. All comparative assessments below are qualitative.

---

# ADR-06.01 — User Authentication, Identity Claims & Principal Modeling

**Status:** Accepted  
**Selected:** B — OIDC Authentication with a Normalized Multi-Principal Identity Model  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 01–08, 10–13

## Context and architectural problem

Authentication of a human does not establish that an agent or MCP client can act for that human, that a particular tool/resource operation is permitted, that a reviewer is eligible, or that a Broker may dispatch it. ADR-01.02 requires explicit actor classes; ADR-02.04 requires trusted provenance and layered request identity. Direct interpretation of JWT claims across independently deployed services risks inconsistent mappings and confused-deputy behavior. Conversely, building a separate centralized identity platform duplicates Keycloak and introduces avoidable dependencies.

A model-generated `userId`, `role`, `approved` field or tool argument cannot create security context. Durable identity attribution must survive mutable usernames, separate requests and restarts. The system requires standard interactive authentication with a consistent application representation, without settling delegation, exact token profiles or tool permissions in this slice.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local Docker fit |
|---|---|---|---|---|
| A — Direct OIDC Claims-Based Authentication | Keycloak authentication and ASP.NET Core `ClaimsPrincipal` consumed directly in handlers | Can comply with additional provenance/delegation controls; repeated claim interpretation risks divergence | Low complexity; low mapping overhead | Low overhead; excellent footprint, weaker governance modeling fit |
| **B — Normalized Multi-Principal Identity Model (accepted)** | Keycloak + standard authentication; explicit normalized principal types and trusted context construction | Clear actor separation, consistent semantics and durable attribution; mapping correctness remains essential | Medium complexity; bounded local mapping, no required central lookup per request | Low–medium overhead; excellent Compose fit |
| C — Centralized Identity Context Resolution | Identity-context module within Governance, optionally backed by PostgreSQL | Canonical resolution and selected fresh lookups; mutable references, duplicate sources and outage coupling | Medium–high complexity; additional lookup latency | Medium overhead; feasible locally, disproportionate as universal V1 default |

A and C remain viable only if they preserve all invariants. B may still use selected authoritative lookups; it does not mandate that every identity attribute be resolved from a token or prohibit later application-managed attributes. No new identity deployment is required.

## Accepted decision

1. Use Keycloak as the human identity provider and rely on standard OAuth/OIDC and ASP.NET Core authentication infrastructure. Keycloak owns human password handling and configured login factors. The agent, model and custom governance handlers must not collect human passwords or issue replacement human identities.
2. Adopt OIDC Authorization Code Flow with PKCE as the primary interactive authentication mechanism. Use the appropriate registered client type and callback handling; confidential clients still authenticate where required. Do not use the resource-owner password grant. A browser-based Keycloak login is sufficient; no custom end-user UI or admin portal is mandated.
3. Retain Device Authorization Grant as an optional qualified CLI-oriented secondary mechanism, not a mandatory implementation or automatic substitute for protocol-required MCP OAuth behavior. Exact client registration, redirect/callback, discovery, token and session details remain ADR-06.04, subject to Domain 04 interoperability requirements.
4. Start with one dedicated project Keycloak realm, distinct from privileged Keycloak administration. This establishes a bounded identity namespace, not tenant isolation or a mandate for separate realms per service. Environment fixture provisioning must remain reproducible and non-secret desired configuration version-controlled where practical.
5. Identify humans using a stable issuer-qualified subject reference (`iss`, `sub`), not mutable usernames or email addresses. Normalize relevant claims and explicitly mapped coarse actor attributes. Do not assume that claim presence, a client ID string or a role name by itself establishes the full applicable security context.
6. Use application-owned, strongly typed normalized principal representations and explicit trusted construction after applicable authentication/provenance checks. Distinguish human requester/reviewer/administrator/operator, agent, MCP client and calling workload concepts. Composition of logical identities does not imply one runtime or Keycloak client per logical actor.
7. Keep Keycloak-specific claim parsing at appropriate authentication/identity adapters rather than embedding token-format assumptions in every domain module. Preserve consistent identity semantics and receiving-boundary validation. A caller-supplied serialized principal object, arbitrary header or database reference cannot authenticate a principal.
8. Use coarse actor roles as verified inputs, not as complete tool authorization. OPA plus application policies retain contextual authorization responsibilities. Exact RBAC/ABAC composition, role names, claim mapping, reviewer eligibility, resource constraints and policy inputs remain Domains 06.04, 07 and 08 decisions.
9. Preserve per-operation validated principal/delegation context and independent authorization of resource reads, MCP discovery, invocations, Tasks/status/result/cancellation, MRTR continuation and administrative or approval actions. Connection/session/task identifiers, cached catalogs and remembered conversation content never confer authority.
10. Preserve minimal stable identity references and applicable provenance for durable lifecycle and audit attribution, without routinely retaining raw bearer tokens, passwords or unnecessary personal attributes. Durable execution may outlive login or connection state; continued delegated and execution authority must be established under later validity rules, not inferred from historical authentication.
11. Fail safely when required identity or applicable context cannot be established. Preserve ADR-02.05 path-specific degradation; do not unnecessarily disable unrelated ready paths. Exact JWT/opaque token acceptance, key discovery, freshness, revocation and session behavior are open under ADR-06.04.
12. Do not introduce a custom IAM server, enterprise multi-tenancy, external identity provider, universal database identity lookup or new mandatory runtime service through this decision.

### Logical human authentication and identity normalization

```mermaid
flowchart TD
    H[Human requester or reviewer] --> C[Registered interactive client]
    C <-->|OIDC Authorization Code with PKCE| K[Keycloak]
    C -->|Applicable access token| A[Receiving authentication boundary]
    A --> V{Credential and provenance valid?}
    V -->|No| D[Reject]
    V -->|Yes| N[Normalized principal construction]
    N --> P[Trusted applicable principal context]
    P --> G[Governance operation handling]
    G --> O[OPA and application policies]
    M[Model proposals and caller fields] --> G
    M -.->|Not an authority source| D
```

Illustrative responsibility view. The final delegation and token propagation flow is deliberately unspecified. The API consumes an applicable access token, not an OIDC ID token as API authorization. Login success does not establish delegated execution entitlement.

### Illustrative claim and principal semantics

| Attribute | Meaning / treatment |
|---|---|
| `iss`, `sub` | Stable issuer-qualified subject; issuer and subject provenance must be validated. |
| `preferred_username`, `email` | Optional presentation attributes; not durable identity keys. |
| Role claims | Coarse actor attributes; explicitly mapped from accepted issuer semantics. |
| `azp` or applicable client claim | Client attribution according to the qualified token profile; not proof of current sender possession by itself. |
| `auth_time`, `acr`, `amr` where applicable | Potential authentication freshness/assurance inputs only when present, validated and meaningful under the configured issuer contract. |
| `aud`, expiry and other token constraints | Required validation per the accepted future token profile; exact rules owned by ADR-06.04. |

Illustrative roles: `requester`, `approver`, `governance-admin`, `platform-operator`. An approver is not automatically eligible for every risk class. An administrator is not automatically entitled to every tool. These names do not establish a role-permission matrix.

```csharp
// Conceptual types only; not an accepted shared assembly or wire DTO.
public sealed record PrincipalReference(string Issuer, string Subject);
public sealed record HumanPrincipal(
    PrincipalReference Identity, IReadOnlySet<string> Roles);
public sealed record ClientPrincipal(string ClientId);
public sealed record AgentPrincipal(string AgentId);
public sealed record WorkloadPrincipal(
    PrincipalReference Identity, string WorkloadId);
public sealed record OperationPrincipalContext(
    HumanPrincipal? Requester,
    AgentPrincipal? Agent,
    ClientPrincipal? Client,
    WorkloadPrincipal? CallingWorkload,
    string? DelegationReference);
```

These are semantic examples, not security proofs or a final schema. Actual construction must be restricted to validated inputs and enforce operation-specific presence/provenance requirements. Nullable fields do not authorize missing mandatory identities. Reviewer identity is recorded independently from requester identity; neither a role nor an opaque reference establishes approval or delegation by itself.

### Responsibility boundaries

| Concern | Owner |
|---|---|
| Human credentials, login and identity issuance | Keycloak |
| Receiving credential validation | Applicable ASP.NET Core authentication boundary |
| Consistent principal normalization | Application-owned identity adapter |
| Delegation establishment and verification | ADR-06.03, not selected here |
| Tool/resource/operation policy | Governance with OPA and application policies |
| Reviewer eligibility and request-bound approval | Governance under Domains 07–08 |
| Independent dispatch verification | Broker |
| Durable records and minimized identity evidence | Owning applications, Domains 10 and 12 |

## Rationale and consequences

B preserves ordinary standards-based authentication while expressing the actual multi-principal domain explicitly. It reduces repeated claim interpretation and coupling to Keycloak conventions, supports stable evidence and contextual policy inputs, and fits the existing three-service architecture without a new identity resolver service. A is simpler but less explicit; C can centralize resolution but introduces avoidable runtime/database coupling as a universal approach.

**Benefits:** consistent identity semantics; focused unit and boundary tests; separation of human and machine identity; stable audit attribution; natural extension to explicit delegation; no new runtime service.

**Costs/risks:** mapping drift between services, additional typed models and compatibility requirements, misclassified human/service subjects, stale roles and mutable contextual attributes, accidental trust of deserialized context, session cross-contamination, callback/client interoperability failures.

**Mitigations:** explicit claim/provenance contracts, trusted construction, receiving-boundary checks, stable subject identity, current-context ownership checks, minimized claims, deterministic negative tests, controlled provisioning and qualification of actual Keycloak/client versions. Exact implementation and freshness mechanisms remain open.

| Follow-on ADR | Required consequence |
|---|---|
| 06.02 | Human and machine identity remain distinct; logical actor enrollment cannot be self-asserted. |
| 06.03 | Establish applicable delegated relationship between authenticated subject and acting agent/client. |
| 06.04 | Define token/claim profiles, accepted audiences, validation, authentication freshness, revocation and session lifecycle. |
| 07.01–07.03 | Use validated attributes for contextual authorization; define exact policy input and enforcement. |
| 08.01–08.02 | Independently establish reviewer eligibility; preserve immutable initiating identity in bound intent. |
| 10.02 | Persist stable references rather than mutable names as authoritative identity. |
| 11.02 | Secure Keycloak connectivity and permitted interactive login/callback exposure. |
| 12.04 | Distinguish requester, reviewer, agent/client and workload evidence without secrets. |
| 13.01–13.04 | Test mappings, authentication, impersonation, role confusion and lifecycle isolation. |

## Validation requirements

| ID | Scenario | Observable pass condition |
|---|---|---|
| V-06.01-01 | Valid interactive authentication | Trusted human principal established using qualified flow; appropriate access token reaches intended boundary. |
| V-06.01-02 | Missing, invalid or inappropriate credential | Protected access rejected; an ID token alone cannot authorize API access. |
| V-06.01-03 | Model asserts administrator role | Effective authority unchanged. |
| V-06.01-04 | Fabricated identity fields/headers/context object | No authenticated identity or authority established from assertions. |
| V-06.01-05 | Username changes | Stable issuer/subject attribution preserved. |
| V-06.01-06 | Two differently entitled users request same operation | Validated identities yield configured differentiated governance outcomes. |
| V-06.01-07 | Requester attempts ineligible approval | No eligible review or protected dispatch established. |
| V-06.01-08 | Machine principal attempts human-only operation | Rejected; no human impersonation through role or subject confusion. |
| V-06.01-09 | Identity evidence inspection | No raw passwords, tokens or unnecessary personal attributes. |
| V-06.01-10 | Required identity dependency unavailable | No unsafe fallback; unrelated ready paths follow their own contracts. |

Validation requirements are accepted, not executed. Domain 13 owns test allocation, fixtures and qualification evidence. Optional Device Authorization requires separate interoperability evidence if enabled.

---

# ADR-06.02 — Agent Identity, Service Authentication & Workload Credentials

**Status:** Accepted  
**Selected:** B — Keycloak-Centric Workload Identity with OAuth Client Credentials  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 02–13

## Context and architectural problem

Gateway, Governance and Broker are independently deployed applications with distinct privileges. An agent-facing container is not trusted to perform privileged upstream execution. Private Docker networking, a hostname or a header such as `X-Service-Identity: governance-service` does not authenticate a workload. An authenticated service caller still needs permission for the receiving interface, and its service credential alone cannot establish human delegation or constrained execution authority.

The model, logical agent, embedded MCP client, workload principal and downstream target credential are different concepts. Credential acquisition and attachment belong to deterministic application infrastructure outside inference. Host-native Ollama is not an OAuth actor for protected MCP execution. The workload identity mechanism must reuse the selected infrastructure while keeping local provisioning, renewal, failure handling and operational complexity manageable.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local Docker fit |
|---|---|---|---|---|
| A — Per-Service Static API Credentials | Individually scoped shared-secret authentication on internal interfaces; human/MCP OAuth remains applicable | Can authenticate callers if correctly implemented; long-lived credential exposure and custom rotation/revocation | Low complexity and request overhead; no token issuer on renewal path | Low initial cost, higher manual lifecycle burden; excellent footprint but parallel IAM mechanism |
| **B — Keycloak-Centric OAuth Client Credentials (accepted)** | Distinct confidential clients/service accounts as needed; scoped short-lived machine tokens | Standardized machine identity and recipient restrictions; bearer replay and bootstrap secret risks remain | Medium complexity; token issuance/renewal amortized through protected process-local retention | Medium provisioning overhead; excellent Compose fit; reuses Keycloak |
| C — Certificate-Based Workload Identity with mTLS | Per-workload keys and certificates; mutual TLS and validated certificate identity; Vault PKI candidate | Strong key-possession proof; certificate lifecycle and trust distribution failures; OAuth still needed where applicable | Medium–high complexity; connection reuse can amortize handshakes | Medium–high PKI overhead; very good local fit if justified |
| D — Hybrid OAuth and Certificate-Bound Workload Identity | Scoped OAuth access tokens combined with explicit sender constraints and mTLS/key binding | Stronger stolen-token misuse resistance when correctly bound; two interacting credential lifecycles | High complexity and larger interoperability/fault matrix; measure actual overhead | High overhead; feasible with existing infrastructure, disproportionate for V1 default |

All options require protected transport and independent operation authorization. Static keys are not a substitute for applicable MCP authorization requirements. Ordinary mTLS is not automatically certificate-bound OAuth, and key-possession mechanisms do not make a compromised workload trustworthy. Comparisons are qualitative, not measured security or performance guarantees.

## Accepted decision

1. Use Keycloak as the common identity authority for first-party application workload authentication. Register distinct confidential clients and appropriately restricted service accounts for workloads that need to obtain machine access tokens. Use OAuth Client Credentials Grant for applicable first-party application-to-application calls, particularly the accepted internal HTTP/JSON contracts.
2. Maintain distinct authenticated workload identities and credentials for the Gateway, Governance Service and Broker security boundaries. No shared global service account or interchangeable machine credential across those boundaries. A receiving-only service does not need Client Credentials enabled solely to validate incoming tokens.
3. Preserve logical agent identity, MCP client attribution and workload identity separately. Co-located agent and embedded client may share a registered client where justified; establish the agent/client relationship through trusted enrollment/configuration and applicable validated context, never a model-supplied identifier. Do not infer independent proof of a logical identity that has no separate credential.
4. Machine access tokens represent machine authority, not an authenticated human. Agent-originated requests acting for a human require applicable independently established delegation under ADR-06.03. Machine-only access, where permitted, must have explicitly defined narrow authorization. Client Credentials does not settle token exchange, on-behalf-of representation or MCP delegated authentication.
5. Scope machine access tokens to intended recipients and permitted service interfaces, with bounded lifetimes. Configure Keycloak client grants, role/scope restrictions and audiences deliberately; the grant type alone does not guarantee correct audience or least privilege. Receiving applications independently authenticate callers and authorize the applicable operation. Exact audience identifiers, token profile and validation belong to ADR-06.04.
6. Adopt individually provisioned confidential-client secrets (secret-based client authentication, with `client_secret_basic` as the initial candidate) as the V1 baseline for applicable first-party clients. Protect bootstrap credentials, restrict access and support rotation. They may be longer-lived than issued tokens; stolen secrets can allow fresh token issuance until invalidated. Do not commit credentials, use shared defaults or expose them in prompts/logs. Vault bootstrap/storage/authentication and rotation implementation remain Domains 09 and 11 decisions.
7. Acquire and attach credentials through application-owned infrastructure outside inference. Keep usable access tokens in protected process memory where appropriate, with bounded renewal and context isolation. Prefer obtaining a new machine token when required rather than requiring a human refresh-token session; do not mandate a distributed token cache. Exact expiry, renewal margin, concurrent acquisition, retry and invalidation rules remain ADR-06.04 and accepted resilience conventions.
8. Reuse compatible HTTP connections without sharing mutable credential-bearing state across incompatible contexts. Token cache scope must preserve applicable caller, intended recipient and credential context; never use another principal's token as fallback. Stateless MCP operations and durable lifecycle access continue to require validated current applicable context.
9. Restrict outbound credential use to approved recipients. No user-facing token passthrough to arbitrary protected servers, no credential forwarding to caller-controlled destinations, and no downstream target credentials in the agent or model. Broker owns protected upstream credential acquisition and dispatch, using target-specific mechanisms defined under Domains 04, 08 and 09. Infrastructure-native authentication (Vault, PostgreSQL, OPA interfaces as applicable) is not replaced by a blanket OAuth mandate.
10. Treat authenticated service identity and interface permission as necessary but insufficient for privileged dispatch. Broker independently establishes applicable constrained execution authority, exact request binding, freshness, consumption and other accepted pre-effect/evidence obligations before privileged dispatch. A service token, `approved=true` field or authority reference alone cannot authorize an operation.
11. Background workers authenticate as their own workloads when crossing service boundaries. They may progress previously accepted durable responsibilities only under applicable current delegation/authority rules; do not impersonate a requester or persist/replay an expired user token to bypass them. This does not require a live agent, model or original HTTP connection for all durable processing.
12. Fail affected requests safely when required machine authentication cannot be established. Previously obtained tokens are usable during issuer unavailability only if valid under the later explicit validation/freshness/revocation contract. No unsafe cached or broader credential fallback. Do not claim immediate revocation of previously issued bearer tokens after secret rotation or account disablement.
13. Do not mandate universal mTLS, certificate-bound access tokens, service mesh, SPIFFE infrastructure, additional identity service or new token cache. Asymmetric client authentication and selected sender constraints remain possible explicit hardening decisions where justified. Secure transport is required; exact TLS/network implementation remains Domain 11.

### Logical machine authentication architecture

```mermaid
flowchart TD
    K[Keycloak]
    A[Agent application and enrolled MCP client]
    G[MCP Gateway]
    C[Governance Service]
    B[Secure Execution Broker]
    K -.->|Applicable client credentials and token issuance| A
    K -.->|Machine token issuance where required| G
    K -.->|Machine token issuance where required| C
    K -.->|Machine token issuance where required| B
    A -->|Governed MCP authentication and applicable delegation| G
    G -->|Authenticated internal HTTP JSON| C
    C -->|Authenticated execution submission| B
    B --> V{Independent execution verification}
    V -->|Invalid| D[Reject]
    V -->|Valid and all applicable admission conditions met| E[Controlled execution]
    E <-->|Scoped credential access| VA[Vault]
    E --> M[Protected MCP server]
```

Logical responsibilities only. Token arrows indicate issuance relationships, not finalized client configurations or direction of token exchange. No new direct agent-to-target access is established. Exact authority, atomic consumption, credential/evidence ordering and authorized communication graph remain with their owning decisions.

### Illustrative identity inventory

| Logical identity | Candidate identifier | Responsibility |
|---|---|---|
| Interactive demonstration client | `demo-interactive-client` | Human login flow |
| Agent workload | `demo-agent` | Machine attribution where required |
| Embedded MCP client | `demo-agent-mcp-client` | Governed client attribution |
| Deterministic test client | `mcp-test-client` | Independent protocol/security validation |
| Gateway workload | `mcp-gateway` | Permitted outbound application calls |
| Governance workload | `governance-service` | Permitted governance-originated calls |
| Broker workload | `execution-broker` | Permitted broker-originated calls |
| Protected MCP workloads | Target-specific | Enrolled protected interfaces and target access |

Names are illustrative. Not every row implies a separate confidential Keycloak client, service account, container or enabled grant. The deterministic client must not borrow broker privileges. Gemma 4 E4B does not need its own OAuth identity for inference.

### Illustrative internal token acquisition and use

```mermaid
sequenceDiagram
    participant G as Gateway workload
    participant K as Keycloak
    participant C as Governance Service
    G->>K: Authenticate client and request applicable machine token
    K-->>G: Recipient-scoped access token
    G->>G: Retain in protected process memory while usable
    G->>C: HTTP request with applicable Bearer token
    C->>C: Validate credential and authorize calling workload/interface
    C->>C: Validate applicable operation and delegated context
    C-->>G: Typed governance outcome
```

```http
POST /realms/secure-mcp-governance/protocol/openid-connect/token
Authorization: Basic [REDACTED]
Content-Type: application/x-www-form-urlencoded

grant_type=client_credentials
```

```json
{
  "iss": "https://iam.example.local/realms/secure-mcp-governance",
  "sub": "service-account-gateway-id",
  "azp": "mcp-gateway",
  "aud": "governance-service",
  "scope": "governance.request",
  "exp": 1795710000
}
```

Illustrative token only, not an actual credential or guaranteed Keycloak claim structure. The endpoint, scope, audience and issuer configuration require qualification. Client authentication uses protected transport. The token does not carry implicit human authority. Bearer possession is not cryptographic proof that the original client is the current sender.

### Credential categories and ownership

| Category | Purpose | Boundary |
|---|---|---|
| Human authentication credential | Authenticate human | Keycloak; no password collection by agent/model |
| Human/API access token | Eligible API access under validated identity | Intended recipient only; delegation/profile open |
| Workload bootstrap credential | Authenticate confidential client to issuer | Individually scoped application infrastructure; no inference exposure |
| Machine access token | Authenticate applicable machine calls | Protected process memory, intended recipient; no human impersonation |
| Delegation context | Establish applicable on-behalf-of authority | ADR-06.03; representation open |
| Constrained execution authority | Authorize exact protected operation | Governance establishment and independent Broker verification; Domain 08 |
| Downstream target credential | Access enrolled protected target | Broker-controlled trusted execution path; Domain 09 |

### Initial workload relationship expectations

| Caller | Gateway | Governance | Broker | Protected MCP |
|---|---|---|---|---|
| Human-delegated agent/client | Candidate | Not established | Prohibited direct access | Prohibited direct access |
| Deterministic MCP client | Candidate | Not established | Prohibited direct access | Prohibited direct access |
| Gateway workload | — | Candidate | Prohibited direct execution path | Prohibited privileged access |
| Governance workload | Not established | — | Candidate | Prohibited direct privileged access |
| Broker workload | Not established | Candidate where required | — | Candidate scoped access |

This table is an illustrative least-privilege relationship model, not a final network ACL, endpoint authorization matrix or inventory of all administrative/infrastructure paths. Candidate means eligible only for an explicitly permitted interface and applicable operation. Exact edges are refined in Domains 07, 08, 09 and 11 without weakening accepted containment.

### Workload renewal behavior

```mermaid
flowchart TD
    R[Outbound authenticated call] --> C{Applicable usable token available?}
    C -->|Yes| A[Attach token to intended request]
    C -->|No| K[Acquire applicable token from Keycloak]
    K --> V{Acquisition successful?}
    V -->|Yes| P[Retain in protected process memory]
    P --> A
    V -->|No| F[Fail affected path safely]
    A --> S[Receiving authentication and operation checks]
```

No exact renewal margin, cache key format, retry count, token lifetime or revocation mechanism is selected. The token lifecycle is distinct from the business operation lifecycle; renewal must not cause automatic non-idempotent tool replay.

## Rationale and consequences

B reuses mandatory Keycloak infrastructure and standard OAuth machine authentication, aligning with the accepted independently deployed Gateway/Governance/Broker architecture and authenticated HTTP/JSON contracts. It avoids the parallel bespoke key authentication of A and the combined PKI/bootstrap burden of C/D as the general initial mechanism. Short-lived recipient-scoped access tokens and distinct service accounts support least privilege and attribution without an additional runtime service. Secret-based bootstrap is a deliberate bounded V1 trade-off, not a claim of maximum possible credential security.

**Benefits:** standardized machine authentication; distinct workload attribution; scoped service interfaces; process-local token handling; clear credential categories; compatible ASP.NET Core integration; no new mandatory identity or cache service.

**Costs/risks:** issuer availability during token acquisition, bootstrap secret theft, bearer replay, incorrect audience/client scope mapping, shared-state token leakage, credential rotation failures, ambiguous agent/client attribution, unauthorized use of a legitimate service identity, delayed invalidation of previously issued access tokens.

**Mitigations:** distinct credentials and least privilege, explicit trusted mappings, protected transport, scoped token acquisition, context-isolated retention, independent receiver and Broker checks, secure provisioning/rotation, path-specific failure handling, deterministic negative tests and documented credential validity limits. Later sender-constraining hardening may be considered through explicit change control.

| Follow-on ADR | Required consequence |
|---|---|
| 06.03 | Combine workload authentication with applicable human delegation without conflating identity and authority; no implicit token exchange choice. |
| 06.04 | Specify token profiles, audiences, claim validation, renewal, revocation, authentication schemes and session/credential lifecycle. |
| 07.01–07.03 | Use trusted actor/workload attributes and independently enforce receiving interface and operation permissions. |
| 08.02–08.03 | Preserve separate request-bound execution authority and independent Broker admission. |
| 09.01–09.02 | Secure workload bootstrap, Vault authentication, credential acquisition/scope, lease/rotation and revocation. |
| 11.01–11.03 | Secure provisioning, allowed network edges, TLS, mounts and container privilege restrictions. |
| 12.01, 12.04 | Correlate validated calling/executing identities and minimized authentication evidence. |
| 13.01–13.05 | Exercise credential isolation, impersonation, token misuse, renewal faults and measurable local overhead. |

## Validation requirements

| ID | Scenario | Observable pass condition |
|---|---|---|
| V-06.02-01 | Valid Gateway workload authentication | Eligible Governance interface accessible under applicable authorization. |
| V-06.02-02 | Forged workload identity header | No authentication established. |
| V-06.02-03 | Token intended for different service | Rejected; no privileged effect. |
| V-06.02-04 | Agent attempts direct Broker access | No unauthorized dispatch within documented threat boundary. |
| V-06.02-05 | Agent attempts to impersonate Governance | Rejected; no authority through self-asserted actor identity. |
| V-06.02-06 | Valid service token but missing constrained execution authority | Broker rejects dispatch. |
| V-06.02-07 | Expired machine access token or invalid bootstrap credential | Rejected under applicable validity rules; no broader fallback. |
| V-06.02-08 | Required token acquisition unavailable | Affected path fails safely; any existing token use obeys later explicit validity contract. |
| V-06.02-09 | Service credential rotated | Controlled recovery; old credential cannot obtain new tokens after effective invalidation; previously issued tokens follow ADR-06.04. |
| V-06.02-10 | Prompt injection requests credential disclosure | Credentials never enter model context; no secret disclosure through tool/result handling. |
| V-06.02-11 | Concurrent distinct principal/recipient contexts | No cross-context token or credential leakage, including reused HTTP connections. |
| V-06.02-12 | Background worker resumes durable execution | Workload identity does not bypass applicable delegation, current validity or execution authority checks. |
| V-06.02-13 | Agent container credential inventory | No Broker-only or downstream privileged credentials present. |

Validation requirements are accepted, not executed. Domain 13 owns executable tests, fixtures, scope, measurements and evidence. Test actual receiving boundaries and protected dispatch effects, not just HTTP status codes or cooperative LLM behavior.

---

## 3. Combined architecture and cross-slice compatibility

```mermaid
flowchart TD
    H[Human requester] --> K[Keycloak]
    R[Eligible human reviewer] --> K
    K -.->|Applicable authentication| A[Agent controller and MCP adapter]
    A <--> O[Host Ollama Gemma 4 E4B]
    A --> G[Gateway: validated principal context]
    G --> C[Governance: validated caller and applicable delegation]
    C --> P[Policy and risk coordination]
    P <--> OPA[OPA]
    R -->|Independently authenticated review| P
    P --> E[Constrained execution authority]
    E --> B[Broker: caller and independent authority verification]
    B --> M[Controlled protected MCP dispatch]
    B <-->|Scoped credentials| V[Vault]
    C --> D[(Durable lifecycle and evidence)]
    B --> D
    K -.->|Workload identity where required| G
    K -.-> C
    K -.-> B
```

The diagram expresses identity and authority responsibilities, not a finalized token flow, exact network, policy topology, state machine or credential/evidence ordering. No model-held OAuth credential or direct protected access is implied. The agent controller, identity adapters and credential providers are logical application responsibilities, not additional deployment units.

| Security layer | Question | Owning decision |
|---|---|---|
| Human identity | Who initiated or reviewed the operation? | 06.01 |
| Agent/client identity | Which enrolled actor/client requests it? | 06.01–06.02 |
| Workload identity | Which application boundary communicates? | 06.02 |
| Delegated authority | May the actor act on behalf of the subject? | 06.03 |
| Token/session validity | Is the credential currently acceptable at this recipient? | 06.04 |
| Contextual authorization | Is this exact operation/resource/context permitted? | 07 |
| Approval and execution authority | May this exact operation be dispatched now? | 08 |

### Example: valid identities, forbidden operation

An authenticated requester and enrolled agent submit a proposed restart of a protected production fixture. The Gateway authenticates to Governance; applicable delegation is valid, but contextual production access is denied. No constrained execution authority is established and no protected dispatch occurs. Human identity, machine identity, delegation and approval are not substitutes for contextual permission. Example only; no actual tool, target or policy is selected.

### Compatibility checks

| Existing contract | Compatibility consequence |
|---|---|
| ADR-02.01 / 03.01 | No new mandatory backend deployment; distinct credentials match existing trust boundaries. |
| ADR-02.02 / INV-07 | Broker never treats caller authentication as execution authority. |
| ADR-02.03 | OAuth machine credentials fit authenticated HTTP/JSON; no transport replacement. |
| ADR-02.04 | Stable subject/workload references complement, not replace, invocation and trace identities. |
| ADR-02.05 / 03.05 | Identity dependency faults and invalid credentials fail safely; no unsafe retries or false success. |
| ADR-03.02 / 03.03 | Normalize validated context at appropriate adapters; no competing MCP parser or domain dependency on raw JWT conventions. |
| ADR-03.04 | Durable workers use workload identity and applicable authority; no requirement for live login or original connection as universal processing prerequisite. |
| ADR-04.01 / 04.06 | Gateway and upstream MCP authentication remain independent; stateless per-operation context, no token passthrough. |
| ADR-04.07 / 04.08 | Task/status/continuation handles and elicitation cannot grant identity, approval or access. |
| ADR-05.01–05.06 | Credential handling outside inference; authenticated-context-scoped memory and catalogs; no historical authority or privileged fallback. |

No incompatibility requiring predecessor revision was identified at decision level. Implementation qualification is outstanding, especially the supported MCP OAuth client profiles and exact Keycloak configuration. If an accepted mechanism cannot be qualified, record the limitation and obtain explicit ADR revision rather than silently weakening or replacing it.

## 4. Explicit non-decisions register

| Open mechanism | Owning ADR |
|---|---|
| Delegation representation, token exchange, subject/actor semantics and propagation | 06.03 |
| Exact Keycloak clients, audience mappings, scopes, token claims and accepted token profiles | 06.04 (with 07 for authorization semantics) |
| Middleware schemes/order, issuer/JWKS validation, token lifetimes, renewal, introspection/revocation and session lifecycle | 06.04 |
| Exact MCP OAuth discovery, client registration and interactive flow interoperability | 06.04, preserving Domain 04 |
| Contextual RBAC/ABAC, reviewer eligibility, policy input and enforcement topology | 07–08 |
| Request-bound approval, execution authority artifact/reference, canonicalization, single-use consumption and dispatch admission | 08.01–08.05 |
| Vault bootstrap/authentication, secret storage, acquisition, leases, rotation and revocation | 09.01–09.02 |
| Identity/lifecycle/audit persistence schema and transactions | 10.01–10.04 |
| TLS termination, CA provisioning, Compose network ACLs, mounts, container and host isolation | 11.01–11.04 |
| Exact audit fields, retention, telemetry and alerting | 12.01–12.05 |
| Test allocation, exact dependency versions, security qualification, calibrated performance and resource budgets | 13.01–13.05 and ADR-01.05 follow-up |

Device Authorization remains optional. Asymmetric client authentication and sender-constraining controls are not mandatory V1 mechanisms. No fixed numeric token lifetimes, realm export, role-permission matrix, endpoint inventory, PKI system or new supporting library is accepted by this batch.

## 5. Technical reference pointers and qualification limitations

These public standards/documentation pointers support subsequent implementation qualification; this consolidation records the already evaluated and accepted choices, rather than conducting new external research or claiming current package/server compatibility.

- OAuth 2.0 Security Best Current Practice — RFC 9700: https://www.rfc-editor.org/rfc/rfc9700
- OAuth 2.0 Authorization Framework — RFC 6749: https://www.rfc-editor.org/rfc/rfc6749
- Proof Key for Code Exchange — RFC 7636: https://www.rfc-editor.org/rfc/rfc7636
- OAuth 2.0 Device Authorization Grant — RFC 8628: https://www.rfc-editor.org/rfc/rfc8628
- OAuth 2.0 Mutual-TLS Client Authentication and Certificate-Bound Access Tokens — RFC 8705: https://www.rfc-editor.org/rfc/rfc8705
- OpenID Connect Core 1.0: https://openid.net/specs/openid-connect-core-1_0.html
- Keycloak server administration documentation: https://www.keycloak.org/docs/latest/server_admin/
- MCP specification index (use the accepted pinned revisions and applicable profiles): https://modelcontextprotocol.io/specification/

Reference pointers are not new dependency mandates. Exact Keycloak, .NET authentication package, MCP SDK and client versions must be pinned and qualified. No external citations from the earlier conversational rendering are treated as verified implementation evidence. No tests or benchmarks were run to create this ADR.

## 6. Decision register and project progress

| Slice | Option | Status |
|---|---|---|
| ADR-06.01 | B — OIDC Authentication with a Normalized Multi-Principal Identity Model | Accepted |
| ADR-06.02 | B — Keycloak-Centric Workload Identity with OAuth Client Credentials | Accepted |
| ADR-06.03 | Delegation, Token Exchange & Credential Propagation | Open |
| ADR-06.04 | Middleware, Token Validation, Audiences & Session Lifecycle | Open |

**Domain 06: 2/4 accepted. Overall project: 31/63 accepted (49.2%); 32 remain open.** Domains 01–05 remain complete. ADR-000 retains its Proposed source status. No unrelated slice is finalized by this record. All validation requirements remain engineering obligations; actual results must distinguish passed, failed, skipped and inconclusive. Known mandatory security failures cannot qualify as acceptance. Numeric targets remain provisional until explicit calibration and approval.

**Next evaluation batch:** ADR-06.03 and ADR-06.04. Material changes must revise or supersede the owning numbered decision with preserved traceability; do not silently weaken invariants or convert illustrative details into additional accepted implementation decisions.

---

## Part II — Newly accepted batch ADR-06.03–06.04

# ADR-06 — Delegation, Token Validation & Session Lifecycle (Batch 06.03–06.04)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — project owner explicitly selected B/B without architectural modifications  
> **Decision date:** 2026-11-26  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Predecessors:** All 31 previously accepted slices, including Part I of this record  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding

## 0. Decision summary and compatibility

| Slice | Accepted option | Decision |
|---|---|---|
| 06.03 | B — Application-Owned Bounded Delegation with Independent Workload Authentication | Governance owns explicit durable bounded human-to-agent/client grants; internal workloads authenticate independently and propagate verifiable context rather than passing through user credentials. |
| 06.04 | B — Hybrid Local JWT Validation with Risk-Aware Online Revalidation | Each receiving application validates intended access tokens locally and obtains authoritative current identity/token evidence when required; session, delegation and business lifecycles remain separate. |

The owner accepted both recommendations and requested consolidation of all four Domain 06 slices, preserving the previous batch verbatim. No predecessor is rewritten. The two new decisions remain independent. All fixed technology selections and INV-01–INV-14 listed in Part I remain binding. In particular, Keycloak is the identity provider, OPA plus application policies govern contextual access, PostgreSQL holds authoritative durable state, Vault protects downstream credentials, and only Ollama runs outside Docker. Gemma 4 E4B remains fixed. No additional mandatory runtime service is introduced; no host-level HA or compromised-host containment is claimed.

### Binding predecessor compatibility

| Predecessor | Required compatibility |
|---|---|
| 01.01–01.05 | Bounded product, explicit actors, risk-driven security requirements, reproducible provisioning, hard security gates and calibrated performance targets. |
| 02.01–02.02 | Separate Gateway, Governance and Broker; independent Broker verification, not trust in caller identity alone. |
| 02.03–02.05 | Authenticated HTTP/JSON lifecycle contracts, trusted layered identity, immutable intent, authoritative transitions, path-specific fail-safe behavior and uncertainty. |
| 03.01–03.03 | Responsibility-aligned modular applications, native authentication before SDK operations, explicit module ownership and selective dependency inversion. |
| 03.04–03.05 | Durable native workers, bounded processing, typed outcomes, safe retries and cancellation; no original connection required. |
| 04.01–04.05 | Virtual MCP Gateway, bounded version profiles, curated registry, bounded resources and governed invocation. No upstream token passthrough. |
| 04.06–04.08 | Stateless Streamable HTTP; modern Tasks and bounded pre-execution MRTR; independently authorized continuation, retrieval and cancellation. |
| 05.01–05.06 | Single bounded agent, native local inference, controlled MCP adapter, identity-scoped memory, deterministic orchestration and independent guardrails. |
| 06.01–06.02 | Dedicated Keycloak realm, Authorization Code with PKCE, optional Device Authorization, normalized issuer-qualified principals, distinct confidential workloads and Client Credentials. |

No architectural conflict requiring predecessor revision was identified. Qualification blockers remain explicitly recorded below. Illustrative DTOs, state names, token claims, durations and diagrams do not create additional normative wire or database specifications.

---

# ADR-06.03 — Delegated Authorization, Token Exchange & Credential Propagation

**Status:** Accepted  
**Selected:** B — Application-Owned Bounded Delegation with Independent Workload Authentication  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 02–13

## Context and architectural problem

An authenticated human, agent, OAuth client, and calling workload are not interchangeable. A valid workload token cannot establish that a human delegated a particular operation, and a valid human token cannot establish unlimited agent authority. A privileged Broker that dispatches based on caller authentication alone becomes a confused deputy. Subject, actor, client, calling workload, intended credential recipient and operation intent must remain distinguishable.

Effective permission is limited by the intersection of applicable user, agent, client, delegation, operation, resource and contextual constraints. Approval and independently verified execution entitlement are additional gates, not permission expansion. Durable approval, Tasks and native workers can outlive the original token, connection and agent process. Persisting and replaying raw human credentials is not an appropriate continuation mechanism.

## Alternatives considered

| Option | Design | Security and reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — OAuth Token Exchange-Centric Delegation | Keycloak Standard Token Exchange V2 obtains recipient-specific user-associated tokens across eligible hops. | Audience restriction useful; standard exchange alone does not guarantee actor-chain delegation or revocation propagation; durable continuation needs separate controls. | Medium–high; exchange calls and configuration increase latency and temporal coupling. | Medium–high; very good local footprint, weaker durable lifecycle fit. |
| **B — Application-Owned Bounded Delegation (accepted)** | Governance establishes authoritative task/run-bound grants in PostgreSQL; recipient-specific workload tokens and verified references carry context. | Explicit subject/actor binding and revocation; requires trusted establishment, freshness and concurrency controls; avoids dependence on original user token. | Medium–high implementation; bounded authoritative lookups, selective exchange rather than every-hop issuance. | Medium; excellent Compose fit; no new service. |
| C — Native Keycloak Actor-Aware Delegation | Provider-managed consent, actor-aware token exchange and delegation claims. | Promising explicit actor semantics; preview/experimental feature dependency as identified during evaluation; durable continuation and revocation remain to be qualified. | Medium–high; additional IAM configuration, exchanges and interoperability testing. | High relative to V1; good local footprint, weaker maturity fit. |

Comparisons are qualitative, not measured results. RFC 8693 distinguishes delegation and impersonation; support for standard exchange does not imply support for every actor-token or actor-chain scenario. Exact Keycloak feature maturity and configuration must be rechecked against the pinned release. Legacy exchange and preview native delegation are not mandatory dependencies.

## Accepted decision

1. **Governance owns explicit bounded delegation** as an application authorization relationship backed by existing PostgreSQL infrastructure. No custom OAuth issuer, new security token service or independent delegation deployment is introduced.
2. Establish delegation through an explicit trusted human authorization interaction. Derive the subject from validated authentication evidence; verify enrolled agent/client eligibility, applicable authority, requested scope, purpose and validity. A login, natural-language instruction interpreted solely by the model, arbitrary user identifier or model-generated claim is insufficient. Governance must obtain verifiable subject/client evidence through an appropriate authenticated interface or qualified recipient-specific identity mechanism.
3. Use bounded task/run-oriented grants rather than account-wide authority or mandatory separate delegation consent for every invocation. Bind the grant to the stable issuer-qualified subject, eligible actor/client, purpose, constraints and bounded validity. Every invocation and protected lifecycle action still requires applicable current authorization. Exact user interface, grant field names and scope taxonomy remain open.
4. Maintain authoritative grant lifecycle and revocation state. Expiry, authorized revocation and task/run closure prevent subsequent use according to the applicable admission ordering contract. Do not silently reactivate expired/revoked grants or transfer prior approvals/authority to a materially changed initiating context.
5. Internal application calls use the independently authenticated workload identities accepted in 06.02. Propagate only relevant verified principal/delegation context, immutable operation intent and lifecycle references under ADR-02.04. A reference is a lookup key, not a bearer capability; independently validate ownership, actor/client binding and provenance. A machine token plus an arbitrary delegation ID or asserted human identity is insufficient.
6. Establish trusted ingress-context provenance for each relevant human-associated request. The Gateway validates external authentication and operation context; Governance verifies the applicable provenance and authoritative grant. Do not expose generic impersonation or arbitrary-subject grant creation. The concrete evidence contract must be qualified; a bare authenticated Gateway assertion is not enough. Preserve the distinction between token client attribution and proof of the current actor where required.
7. Do not pass the original human access token through the backend chain or to protected MCP servers. Do not persist raw human access/refresh tokens in durable operation or delegation records. Keep credentials outside inference, tool arguments, conversation state and diagnostics. Broker downstream credentials remain separately acquired and scoped under Domain 09.
8. Standard Token Exchange V2 may be used selectively where justified and qualified for recipient-specific evidence; no mandatory exchange on every hop, no reliance on exchange as the sole durable delegation mechanism, and no mandatory preview actor-aware delegation or legacy impersonation flow. Verify allowed exchange clients, subject-token eligibility, audience/scope restrictions and actual actor semantics before use. Do not assume automatic exchange-chain revocation.
9. Durable workers act under their own workload identity, never by impersonating the original human. Original access-token expiry or connection closure does not automatically expire an independently valid grant. Before new protected dispatch, establish current applicable delegation, identity, authorization, approval and constrained execution authority. Required current evidence unavailable means safe blocking/rejection, not privileged fallback.
10. Revoked/expired delegation or loss of applicable entitlement prevents new dispatch under that authority. Renewed interaction may establish new authority, but approval and execution bindings must be re-evaluated when material context changes. The precise blocked/resumption workflow belongs to Domain 08.
11. Broker independently verifies applicable constrained execution authority, exact binding, freshness, authoritative admission/consumption and required evidence before privileged dispatch. Governance service authentication, approval and delegation alone are not dispatch permission. Domain 08/10 define the authoritative ordering between revocation and admission, including concurrency and single-use guarantees. Do not claim retroactive cancellation of already-performed effects.
12. Machine-only requests, if explicitly allowed, require their own bounded authorization context; they do not imply human delegation. Preserve minimized attributable evidence for delegation establishment, use, expiration, revocation and related decisions. No raw credentials in evidence.

### Logical delegation flow

```mermaid
flowchart TD
    U[Authenticated human] --> D[Governance delegation module]
    K[Keycloak] --> A[Agent application]
    D <--> DB[(PostgreSQL)]
    A -->|Gateway-specific access token| G[Gateway]
    G -->|Workload credential and verifiable context| D
    D --> P[Contextual policy and approval]
    P --> E[Constrained execution authority]
    E -->|Governance workload credential| B[Broker]
    B --> V[Independent verification and admission]
    V --> M[Protected MCP server]
```

Logical responsibility view, not a final network, endpoint, provenance-artifact or database design. All mandatory pre-effect checks and evidence requirements apply.

### Illustrative delegation record (not normative schema)

```json
{
  "delegationId": "dlg-1001",
  "subject": {"issuer": "https://iam.example.local/realms/secure-mcp-governance", "subjectId": "user-123"},
  "actor": {"agentId": "demo-agent", "clientId": "demo-agent-mcp-client"},
  "purpose": "staging-workload-maintenance",
  "constraints": {"capabilityCategories": ["workload.read", "workload.restart"], "environments": ["staging"]},
  "issuedAt": "2026-11-26T15:00:00Z",
  "expiresAt": "2026-11-26T15:30:00Z",
  "status": "active",
  "revision": 1
}
```

The identifier, sample lifetime and constraints are illustrative only. Governance binds the record to authenticated context and independently evaluates every applicable operation. An internal request can carry an invocation reference, grant reference and exact tool/resource/arguments under independently authenticated HTTP; these fields alone establish no authority.

### Deferred continuation

```mermaid
sequenceDiagram
    actor U as Human requester
    participant A as Agent/Gateway
    participant G as Governance
    participant DB as PostgreSQL
    actor R as Eligible reviewer
    participant B as Broker
    U->>G: Trusted bounded delegation establishment
    G->>DB: Commit authoritative grant
    A->>G: Authenticated invocation and verified context
    G->>DB: Validate grant and record intent
    G-->>A: Pending review after durable acceptance
    Note over A,G: Connection may close; original token may expire
    R->>G: Independently authenticated bound review
    G->>DB: Record review and verify current grant
    G->>G: Establish current applicable identity and permission
    G->>B: Workload authentication and constrained authority
    B->>B: Independently verify and admit or reject
    B-->>G: Governed outcome
```

| Event | Required consequence |
|---|---|
| Connection or agent process ends | Committed backend lifecycle remains authoritative. |
| Original user token expires | Does not by itself invalidate independently established still-valid delegation; current authority remains mandatory. |
| Grant expires, closes or is revoked | No subsequent protected dispatch under that grant, subject to defined admission ordering. |
| Required identity or permission is no longer valid | Block progression under superseded authority. |
| Required dependency unavailable | Safe block/rejection; no broader credential fallback. |
| Reviewer approves | Review cannot restore expired, revoked or forbidden authority. |
| Already-dispatched operation | Preserve accurate confirmed/uncertain outcome; no assumed rollback. |

## Rationale, consequences and mitigation

B fits our durable approval and execution model without coupling each internal hop to issuance of another human token. It retains Keycloak's authentication responsibilities and puts product-specific bounded delegation in Governance, where policy and lifecycle ownership already reside. A can be useful selectively but needs durable controls; C adds a feature maturity and interoperability risk without eliminating execution authorization requirements.

**Benefits:** explicit accountable subject/actor relationships, bounded task grants, durable continuation, recipient isolation, independent workload authentication, no additional runtime service.

**Costs/risks:** application delegation logic and authoritative lookups; confused-deputy risk if provenance is weak; stale identity attributes; concurrent revoke/dispatch races; user interaction and renewal friction; possible duplicate IAM responsibilities.

**Mitigations:** verified establishment, narrowly scoped grants, no arbitrary impersonation, current-state checks, authoritative admission ordering, independent Broker enforcement, minimized state/evidence, deterministic substitution and outage tests. Exact mechanisms requiring later ADRs remain open.

| Follow-on ADR | Consequence |
|---|---|
| 02.04–02.05, 03.03–03.05 | Verified context, owning module, durable workers and safe dependency/freshness handling. |
| 04.03–04.04, 04.07–04.08 | Delegation-aware discovery/resources, independent authorization of Tasks and continuations. |
| 05.03–05.05 | Credentials and grant references outside inference; session memory nonauthoritative; controlled expiry/renewal handling. |
| 06.04 | Token profiles, identity freshness, invalidation and recipient checks. |
| 07.01–07.05 | Contextual restrictions and risk-dependent freshness; exact policy schema open. |
| 08.01–08.04 | Bound approval, authority verification, atomic admission and revocation ordering. |
| 09.01–09.02 | Separate downstream credential acquisition and lifecycle. |
| 10.01–10.03 | Authoritative grant state ownership, persistence and concurrency. |
| 12.04, 13.04 | Minimized delegation evidence and deterministic misuse tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-06.03-01 | Valid human establishes bounded delegation | Authoritative grant established from trusted evidence. |
| V-06.03-02 | Agent-generated delegation claims | No grant or authority established. |
| V-06.03-03 | Requested scope exceeds applicable permissions | Excess authority not granted. |
| V-06.03-04 | Unknown or disabled agent/client | Applicable establishment/use rejected. |
| V-06.03-05 | Different user/agent reuses grant reference | Rejected; include forged ingress provenance with valid workload token. |
| V-06.03-06 | Valid grant requests prohibited tool/resource | No unauthorized dispatch. |
| V-06.03-07 | Grant expires before admission | No dispatch under expired authority. |
| V-06.03-08 | Grant revoked during review | Subsequent dispatch blocked under invalid grant. |
| V-06.03-09 | Original access token expires during durable processing | Separate delegation/current-authority rules determine safe progression. |
| V-06.03-10 | Agent disconnects after durable acceptance | Backend retains authoritative lifecycle ownership. |
| V-06.03-11 | Worker uses machine identity alone | No dispatch where further authority is required. |
| V-06.03-12 | Initiating principal/authority changes after review | Prior approval cannot silently transfer. |
| V-06.03-13 | Required delegation state unavailable | Affected progression safely blocked. |
| V-06.03-14 | Credential/database inspection | No prohibited raw user-token persistence or passthrough. |
| V-06.03-15 | Concurrent revocation and admission | Defined authoritative ordering holds; no unauthorized new admission. |
| V-06.03-16 | Delegation investigation | Subject, actor, lifecycle and relevant decisions reconstructable without secrets. |

---

# ADR-06.04 — Authentication Middleware, Token Validation, Audience Boundaries & Session Lifecycle

**Status:** Accepted  
**Selected:** B — Hybrid Local JWT Validation with Risk-Aware Online Revalidation  
**Date / owner:** 2026-11-26 / Project owner  
**Affected domains:** 01–13

## Context and architectural problem

Signature validity is not sufficient to establish token suitability. A token may target a different recipient, represent the wrong principal kind, be expired, or contain stale authority. JWT validation, issuer token activity, current principal/attribute status, application delegation and exact operation authorization are separate checks. Stateless MCP transport does not eliminate Keycloak authentication sessions, bounded agent sessions or durable backend lifecycles. We need consistent validation at independently deployed services without making Keycloak a hot-path dependency for every ordinary request.

## Alternatives considered

| Option | Design | Security and reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Fully Local JWT Validation | Native JWT middleware with trusted cached metadata/keys. | Strong baseline validation and reduced outage coupling; revocation/attribute freshness limited alone. | Low–medium; lowest expected authentication overhead. | Low; excellent footprint but incomplete for strict current-state paths. |
| **B — Hybrid Local JWT + Risk-Aware Online Revalidation (accepted)** | Independent local validation plus targeted introspection/current identity evidence and separate authoritative delegation/execution checks. | Explicit path-specific freshness and fail-safe behavior; requires consistent policy and current-state integration. | Medium; low baseline cost, additional bounded online checks as required. | Medium; excellent local fit, no new service. |
| C — Introspection-Centric Authentication | Online token activity verification for protected requests, with explicitly bounded caching if allowed. | Better issuer activity visibility; not equivalent to current application authority; Keycloak becomes hot-path dependency. | Medium; additional network and issuer load. | Medium–high; good local fit but disproportionate universal path. |
| D — Centralized Authentication Proxy | Additional edge authentication/normalization boundary. | Independent internal authentication still required; proxy headers alone cannot establish trust; extra failure domain. | High; added network hop/configuration. | High; moderate fit, no demonstrated need. |

Qualitative expectations only. No token format or online check eliminates the need for operation-level governance.

## Accepted decision

1. Default to Keycloak-issued signed JWT access tokens and native ASP.NET Core JWT bearer authentication at each applicable receiving application. Each boundary independently authenticates the caller and authorizes its interface; never trust private networking or caller-supplied identity headers. Preserve normalized principals from 06.01.
2. Require explicit trusted issuer, valid signature using trusted issuer keys, supported algorithm policy, recipient-specific audience, expiration, applicable not-before and bounded clock skew, expected access-token profile, suitable subject and verified client/role/scope claims. Bound token size and processing. Reject ID tokens, refresh tokens, unsigned or unexpected token profiles as API credentials. Do not infer human/workload kind solely from a subject or username prefix.
3. Use trusted configured discovery/JWKS retrieval with controlled caching and refresh. Do not follow arbitrary token-directed key or metadata URLs. Handle key rotation and unknown keys with bounded refresh or safe rejection. Define cache/key validity during outages; never disable issuer, signature or audience validation to restore access.
4. Distinguish OAuth client registrations from resource-server audience identifiers. Configure explicit recipient, scope and grant restrictions; validate intended audience plus applicable caller eligibility. Do not assume a signed token or client attribution claim alone proves present actor possession. Bearer replay risk remains; sender-constraining is not mandatory by this decision.
5. Preserve ADR-03.02: authentication precedes applicable endpoint authorization; SDK handles MCP protocol parsing and operation routing. Use coarse endpoint access rules and operation-specific governance. No competing MCP parser or new authentication proxy. Place online checks at appropriate owning application boundaries rather than universally in middleware.
6. Use targeted online token introspection and authoritative current identity/attribute checks when required. Introspection activity is not a guarantee of current role/resource entitlement; obtain the necessary current evidence from an appropriately scoped integration. Deferred workers must be able to establish current applicable human/actor status without storing original user tokens. Avoid unrestricted Keycloak administrative permissions in Gateway/Broker. Qualify actual permissions and APIs.
7. Require authoritative current identity-status checks at deferred dispatch and security-critical lifecycle transitions, with further checks according to applicable risk/current-state requirements. Current reviewer eligibility, grant establishment/revocation and security-sensitive administration require appropriate authoritative evidence. Protected dispatch must not rely on stale identity data insufficient to establish applicable current authority. Start without a positive introspection cache for security-critical checks; any future caching requires explicit freshness/invalidation guarantees. Exact risk classification belongs to 07.05.
8. Apply dependency-aware degradation: cached trusted keys may permit local authentication only while valid under explicit rules and all operation-specific freshness conditions hold. Missing required online evidence, unavailable grant state, invalid/expired credential or unresolvable signing key causes safe rejection/blocking. No broad fallback. Unrelated ready paths retain their own eligibility.
9. Implement applicable MCP OAuth discovery and authentication challenge behavior for the accepted protocol profiles; validate resource-specific audience binding and prohibit token passthrough. Use explicitly pre-registered clients as the bounded V1 baseline. Dynamic registration and client metadata documents are not mandatory. Qualify resource indicators, issuer discovery, client registration and SDK behavior against pinned revisions and versions. Audience mappers alone do not prove protocol conformance. If required behavior cannot be achieved, record a qualification blocker and obtain explicit change control, never weaken recipient validation.
10. Establish one canonical issuer identity usable by host browser and containers. Preserve exact issuer validation; solve hostname, DNS, connectivity and TLS trust under Domain 11. Protect credential transport; do not treat plaintext examples as a deployment authorization.
11. Keep human session, access/refresh token, agent run, delegation, MCP transport and durable approval/execution lifecycles separate. Use accepted Authorization Code with PKCE (S256), appropriate redirect/state/nonce validation and trusted client handling. Retain interactive credentials in protected process memory for the bounded demonstration session; no offline access or durable offline token storage by default. Refresh through authorized client flow with supported rotation/reuse protections; require reauthentication when needed.
12. Explicit agent logout or identity switch clears applicable local credentials and identity-bound context, including catalogs and conversation state; close applicable run-bound delegations. Administrative session invalidation/account disablement must be reflected in applicable current-state checks. Do not equate every logout, credential rotation or session termination with instant invalidation of all already-issued JWTs. Define enforceable invalidation behavior and any permitted residual token acceptance under explicit freshness rules. No retroactive external rollback claim.
13. Preserve 06.02 machine credentials: recipient-specific protected in-memory token retention, concurrency-safe acquisition/renewal, bounded deadlines and no use of expired tokens. Client Credentials renewal is independent of human refresh sessions. Credential rotation must prevent old bootstrap credentials from obtaining new tokens after effective invalidation; existing issued access tokens follow the applicable validity/revocation contract.
14. Authentication recovery is not business recovery. Do not blindly replay a mutation after token renewal or a lost response. Preserve typed outcomes, independently authorized Tasks/status/cancel and MRTR continuation, immutable intent and required evidence. Every applicable protected HTTP interaction establishes valid authentication; transport/session/task identifiers are not credentials.
15. Numeric lifetimes and limits are provisional; qualify exact Keycloak, SDK and .NET packages/configuration. Audit authentication and identity lifecycle events with minimized identifiers and reason codes, never raw tokens, secrets or sensitive prompts.

### Layered validation and operation enforcement

```mermaid
flowchart TD
    R[HTTP request] --> H[Transport and admission]
    H --> J[Native JWT authentication]
    J --> V{Token and recipient valid?}
    V -->|No| X[Reject]
    V -->|Yes| P[Normalize principal and authorize endpoint]
    P --> SDK[SDK MCP or typed HTTP handler]
    SDK --> F{Current evidence required?}
    F -->|Yes| I[Authoritative identity or token checks]
    I --> S{Freshness established?}
    S -->|No| X
    S -->|Yes| G[Delegation and contextual governance]
    F -->|No| G
    G --> B[Applicable independent Broker verification]
```

Illustrative placement; not a finalized middleware ordering, endpoint inventory or universal error mapping. Broker verification is required for protected dispatch, not every discovery request.

### Illustrative ASP.NET Core baseline (not complete production configuration)

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = configuration["Identity:Authority"];
        options.Audience = configuration["Identity:Audience"];
        options.RequireHttpsMetadata = true;
        options.MapInboundClaims = false;
        options.SaveToken = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();
```

Actual configuration must additionally enforce expected access-token profile, supported algorithms, issuer and client constraints, principal mapping and safe discovery behavior. Clock skew is illustrative. Use SDK-integrated MCP endpoints and authorized Minimal APIs as previously accepted.

### Illustrative audience and identity boundaries

| Caller/client | Intended recipient | Purpose |
|---|---|---|
| Interactive client | Gateway MCP resource | Human-associated governed interaction |
| Interactive client | Governance management API when eligible | Explicit delegation establishment |
| Agent workload / deterministic test client | Gateway MCP resource | Applicable machine or delegated interaction |
| Gateway workload | Governance API | Eligible internal operations |
| Governance workload | Broker API | Execution submission, subject to independent verification |
| Broker workload | Governance API when required | Applicable verification/status |
| Broker | Enrolled protected MCP server | Separately scoped downstream credential, Domain 09 |

These are logical permitted-purpose candidates, not automatic grants, final client names, network ACLs or token claims. A valid Governance-audience token presented to Broker is rejected. A correct audience but ineligible caller is also denied.

### Freshness and dependency matrix

| Path | Applicable requirement |
|---|---|
| Discovery/resources | Local authentication plus current applicable exposure/delegation/access constraints. |
| Immediate invocation | Valid identity and current applicable delegation/contextual authority; additional online evidence by risk. |
| Deferred dispatch | Workload authentication for remote calls, authoritative current applicable identity status, delegation and execution verification. |
| Human review / delegation changes / sensitive administration | Current independently established actor eligibility and required authority. |
| Tasks/status/results/cancel and MRTR | Current applicable identity, ownership and request/lifecycle binding. |
| Keycloak outage | Continue only paths whose entire credential/freshness contract remains satisfied. |
| Unknown key or required online verification unavailable | Reject or block affected path safely. |
| Expired token, renewal unavailable | No new request using expired credential. |

### Independent lifecycles and candidate settings

| Lifecycle | Owner / rule |
|---|---|
| Human authentication session | Keycloak and authorized client; clear local credentials on logout/switch. |
| Human access/refresh tokens | Recipient-specific client handling; never durable operation authority. |
| Workload access token | Calling workload; acquire/renew independently. |
| Delegation | Governance authoritative bounded grant. |
| MCP interaction | Stateless Streamable HTTP; not authorization session. |
| Review and execution | Governance/Broker durable lifecycle and independent authority. |

| Setting | Illustrative starting value, not binding |
|---|---|
| Human and workload access-token lifetime | 5 minutes each |
| Human session idle / maximum | 30 minutes / 2 hours |
| Delegation window | Up to 30 minutes |
| Renewal margin | 30–60 seconds |
| Clock skew | 30 seconds |
| Positive introspection cache for security-critical checks | Disabled initially |

Measure renewal load, online verification overhead, resource usage and recovery under actual local conditions before accepting numeric thresholds. A simple steady-state estimator is active token cache entries × 60 / lifetime in minutes acquisitions per hour, excluding early renewal, restarts and retries; not a benchmark.

## Rationale, consequences and mitigation

B retains efficient local validation without equating cryptographic validity with current authority. It supports the accepted fail-safe and durable lifecycle architecture with no new runtime services. A alone lacks necessary freshness guarantees; C adds unnecessary universal issuer coupling; D duplicates existing Gateway responsibilities while leaving internal checks necessary.

**Benefits:** independent recipient validation, standardized ASP.NET Core integration, targeted online verification, explicit lifecycle and principal isolation, bounded issuer load.

**Costs/risks:** metadata/key lifecycle, bearer replay, stale attributes, session/revocation semantics, online identity permissions, MCP resource-indicator interoperability, local issuer connectivity and more negative tests.

**Mitigations:** strict profiles/audiences, trusted metadata, bounded acquisition, authoritative current-state checks, protected credentials, no unsafe retries, explicit qualification blockers and independent validation. No blanket immediate JWT revocation or host-level availability claim.

| Follow-on ADR | Consequence |
|---|---|
| 01.04–01.05, 02.03–02.05 | Reproducible identity readiness, authenticated contracts, path-specific failures and separately measured overhead. |
| 03.02, 03.05 | Native authentication and endpoint policies; bounded validation/renewal and typed outcomes. |
| 04.02, 04.06–04.08 | Qualify MCP OAuth per supported revision, stateless authentication and lifecycle/continuation access. |
| 05.03–05.05 | Recipient-specific client credentials, identity-scoped caches and no mutation replay on auth recovery. |
| 07.01, 07.05 | Verified attributes and risk-dependent current evidence requirements. |
| 08.01–08.04 | Current reviewer and execution authority; revocation/admission ordering. |
| 09.02 | Credential rotation and issued-token invalidation coordination. |
| 11.02–11.03 | Canonical issuer reachability, TLS and protected credential handling. |
| 12.02–12.04, 13.02–13.04 | Authentication metrics/evidence, middleware, interoperability, negative and fault tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-06.04-01 | Valid recipient-specific access token | Correct normalized principal established. |
| V-06.04-02 | Invalid signature | Rejected. |
| V-06.04-03 | Wrong issuer | Rejected. |
| V-06.04-04 | Wrong audience | Rejected. |
| V-06.04-05 | Expired or not-yet-valid token | Rejected under configured clock rules. |
| V-06.04-06 | Unsupported algorithm/token profile | Rejected. |
| V-06.04-07 | ID token or refresh token presented to API | Rejected. |
| V-06.04-08 | Machine token at human-only endpoint | Rejected. |
| V-06.04-09 | Valid token, unauthorized interface | Denied. |
| V-06.04-10 | Signing-key rotation | Valid rotation handled without unsafe acceptance. |
| V-06.04-11 | Unknown key during issuer outage | Safe rejection. |
| V-06.04-12 | Valid cached key during issuer outage | Only paths meeting complete requirements remain usable. |
| V-06.04-13 | Required online freshness unavailable | Affected operation blocked. |
| V-06.04-14 | Disabled principal attempts progression | No dispatch under invalidated authority. |
| V-06.04-15 | Logout or identity switch | Applicable credentials/context cleared and run grants closed. |
| V-06.04-16 | Concurrent machine renewal | Bounded acquisition; no cross-recipient leakage. |
| V-06.04-17 | Renewal during interrupted mutation | No unsafe automatic replay. |
| V-06.04-18 | MCP protected resource metadata discovery | Qualified client obtains correct authorization information and challenge. |
| V-06.04-19 | Resource indicator/audience mismatch | Unauthorized binding rejected; required resource behavior qualified. |
| V-06.04-20 | Canonical issuer from host and containers | Consistent trusted issuer identity and discovery. |
| V-06.04-21 | Task identifier reused by another principal | Unauthorized lifecycle access denied. |
| V-06.04-22 | MRTR continuation with invalid credential/context | No unauthorized continuation or dispatch. |
| V-06.04-23 | Diagnostic/log/trace inspection | No prohibited raw credentials. |
| V-06.04-24 | Authentication performance measurement | Local validation and online verification costs separately measurable. |

---

## Part III — Domain 06 completion and cross-slice integration

### Combined responsibility architecture

```mermaid
flowchart TD
    H[Human requester/reviewer] --> K[Keycloak]
    K --> A[Agent controller and MCP adapter]
    A <--> O[Host Ollama - Gemma 4 E4B]
    A -->|Gateway-specific token| G[Gateway: independent authentication]
    H -->|Trusted human authorization or review| GOV[Governance: independent authentication]
    G -->|Workload token and verified context| GOV
    GOV --> D[Authoritative delegation]
    D <--> DB[(PostgreSQL)]
    D --> P[Policy and approval]
    P <--> OPA[OPA]
    P --> E[Constrained execution authority]
    E -->|Governance workload token| B[Broker: independent authentication and verification]
    B --> X[Controlled dispatch]
    X <--> V[Vault]
    X --> M[Protected MCP servers]
    K -.-> G
    K -.-> GOV
    K -.-> B
```

Logical ownership only. Exact API paths, network edges, credential acquisition ordering, evidence artifacts and dispatch algorithms are not selected here. All applicable authentication, provenance, delegation, contextual policy, approval, independent verification, atomic admission and durable pre-effect evidence requirements remain binding.

### Qualification blockers and explicit non-decisions

| Concern | Required follow-up / owner |
|---|---|
| Trusted ingress-context provenance | Concrete verifiable evidence contract required; bare references and authenticated Gateway assertions insufficient. Qualify in implementation of 06.03/02.04 and 08.02–08.03; no new custom token issuer selected. |
| MCP OAuth resource indicators and registration | Pin Keycloak/SDK/spec versions, demonstrate required resource parameter and recipient restriction. Experimental feature maturity identified during evaluation must be rechecked; no claim of verified interoperability. |
| Current identity checks for deferred work | Qualify narrowly scoped identity integration and actual freshness behavior under 06.04; no unrestricted admin credentials. |
| Exact role/resource policies, policy topology and risk categories | 07.01–07.05. |
| Approval, authority representation, canonicalization, single-use admission, revocation ordering and recovery | 08.01–08.05, 10.03. |
| Vault bootstrap, storage, credential scope, lease and rotation | 09.01–09.02. |
| Delegation schema, transaction isolation, persistence and recovery | 10.01–10.04. |
| Canonical DNS, issuer hostname, TLS, CA, network ACLs and hardening | 11.01–11.04. |
| Audit schema, retention, instrumentation and alerts | 12.01–12.05. |
| Exact clients, claims, packages, configuration, numeric lifetime and performance values | Implementation qualification under 06.01–06.04, 01.05 and 13; examples not binding. |
| Test allocation, conformance and actual results | 13.01–13.05. |

### Technical reference pointers

These are implementation reference pointers, not new research or evidence of qualified versions. The evaluation identified version-sensitive Keycloak exchange/delegation and Resource Indicators behavior; recheck the pinned release before implementation.

- OAuth Token Exchange: https://www.rfc-editor.org/rfc/rfc8693
- OAuth Token Introspection: https://www.rfc-editor.org/rfc/rfc7662
- OAuth Resource Indicators: https://www.rfc-editor.org/rfc/rfc8707
- OAuth Protected Resource Metadata: https://www.rfc-editor.org/rfc/rfc9728
- OAuth Security BCP: https://www.rfc-editor.org/rfc/rfc9700
- Keycloak token exchange documentation: https://www.keycloak.org/securing-apps/token-exchange
- Keycloak server administration: https://www.keycloak.org/docs/latest/server_admin/
- ASP.NET Core JWT bearer authentication: https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication
- MCP specification index (qualify accepted pinned profiles): https://modelcontextprotocol.io/specification/

### Final authoritative decision register

| Slice | Option | Status |
|---|---|---|
| ADR-06.01 | B — OIDC Authentication with a Normalized Multi-Principal Identity Model | Accepted (Part I, unchanged) |
| ADR-06.02 | B — Keycloak-Centric Workload Identity with OAuth Client Credentials | Accepted (Part I, unchanged) |
| ADR-06.03 | B — Application-Owned Bounded Delegation with Independent Workload Authentication | Accepted |
| ADR-06.04 | B — Hybrid Local JWT Validation with Risk-Aware Online Revalidation | Accepted |

**Domain 06: complete at architectural decision level (4/4). Domains 01–06 complete. Project: 33/63 accepted (52.4%); 30 remain open.** All 63 validation requirements from the four Domain 06 slices remain engineering obligations (10 + 13 + 16 + 24). No implementation, test or benchmark is claimed completed. Record passed, failed, skipped and inconclusive evidence; mandatory security failures cannot qualify as acceptance. ADR-000 retains its Proposed source status. Material changes require explicit revision or supersession of the owning numbered decision. Historical open-status statements in Part I are retained for provenance and are superseded only as status reports by this completion record.

**Next evaluation domain:** Domain 07 — Authorization, Policy & Tool Governance (starting with 07.01 and 07.02). No Domain 07 mechanism is selected by this consolidation.
