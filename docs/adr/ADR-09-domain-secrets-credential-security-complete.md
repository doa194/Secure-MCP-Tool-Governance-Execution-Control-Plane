# ADR-09 — Secrets & Credential Security (Complete Domain Record)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — project owner explicitly selected B/B without additional modifications  
> **Decision date:** 2026-11-27  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Supersedes:** None

## 0. Decision register and compatibility

| Slice | Accepted option | Decision |
|---|---|---|
| ADR-09.01 | B — Keycloak-Backed Vault JWT Authentication with Direct Application Integration | Reuse distinct Keycloak workload identities for Vault authentication, with dedicated recipient-bound JWTs, scoped Vault ACLs, controlled bootstrap, persistent Vault operation and explicit secret ownership. |
| ADR-09.02 | B — Hybrid Credential Lifecycle with Just-in-Time Acquisition, Scoped Credentials and Lease-Aware Revocation | Support scoped static and qualified dynamic credentials through trusted profiles, acquire near execution, enforce bounded retention, coordinate rotation/revocation and track cleanup independently from execution effects. |

The two decisions retain separate identities. The owner accepted the recommendations and their described enhancements without modifications. Examples, paths, claim names, TTLs, class names, metrics and target fixtures are illustrative rather than mandatory wire or implementation specifications. No predecessor is rewritten; no implementation or test success is asserted.

### 0.1 Authoritative predecessors

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` — 01.01–01.03.
- `ADR-01-domain-operational-model-quality-attributes.md` — 01.04–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` — 02.01–02.02.
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — 02.03–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete 03.01–03.05.
- `ADR-04-domain-mcp-protocol-integration-complete.md` — complete 04.01–04.08.
- `ADR-05-domain-ai-agent-local-inference-complete.md` — complete 05.01–05.06.
- `ADR-06-domain-identity-authentication-delegation-complete.md` — complete 06.01–06.04.
- `ADR-07-domain-authorization-policy-tool-governance-complete.md` — complete 07.01–07.05.
- `ADR-08-domain-approval-secure-execution-complete.md` — complete 08.01–08.05.
- Domain 09 option evaluation and explicit B/B confirmation in the project conversation.

Current completion indexes take precedence over historical open-decision lists in merged records.

| Predecessor | Accepted options | Binding consequence |
|---|---|---|
| 01.01–01.05 | B/B/B/B/B | Bounded product, explicit actors, UC-01–UC-08, FR-01–FR-15, SEC-01–SEC-14, reproducible operations and hard security/protocol gates; numeric targets provisional. |
| 02.01–02.05 | B/B/C/B/B | Separate Gateway, Governance and Broker; independent enforcement; authenticated versioned HTTP/JSON; layered identity; path-specific failure gating and authoritative transitions. |
| 03.01–03.05 | B/B/B/B/B | Responsibility-aligned modular applications, SDK-integrated pipeline, explicit modules, durable command processing and bounded operation-specific resilience. |
| 04.01–04.08 | B/B/B/B/B/A/B/B | Governed virtual MCP Gateway, curated registry, bounded compatibility/context, Broker-owned upstream integration, stateless Streamable HTTP, bounded Tasks and non-sensitive pre-execution MRTR. |
| 05.01–05.06 | B/B/B/B/B/B | Single bounded agent, host-native Ollama/Gemma 4 E4B, governed catalog, bounded memory, deterministic workflow and independent evaluation. |
| 06.01–06.04 | B/B/B/B | Keycloak OIDC, normalized principals, distinct confidential-client workload credentials, bounded delegation and applicable current identity verification. |
| 07.01–07.05 | B/B/B/B/B | RBAC/ABAC, shared OPA PDP/distributed PEPs, versioned policy, trusted revisioned enrollment, contextual risk and mandatory obligations; no reusable positive invocation decision caching. |
| 08.01–08.05 | B/B/B/B/B | Durable contextual human approval, canonical intent digest and single-use authority, common Broker pipeline, risk-aware retries/recovery, separate effect/result/delivery semantics. |

### 0.2 Fixed stack and threat boundary

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native Ollama with Gemma 4 E4B; Keycloak; OPA plus application policies; PostgreSQL; HashiCorp Vault Community Edition; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime services except Ollama are containerized. No cloud, Kubernetes, general inference gateway or additional mandatory runtime service. New dependencies require explicit architectural justification and qualification.

Vault image is explicitly pinned to the owner-selected official repository and version:

```yaml
image: hashicorp/vault:2.2.2
```

The mutable `latest` tag is not used. Image availability, digest, platform compatibility and release/security status must be qualified before deployment. The evaluation treated 2.2.2 as the latest release; this record preserves the selected version without independently re-verifying that time-sensitive claim.

| Invariant | Preserved guarantee |
|---|---|
| INV-01 | No model-derived authority. |
| INV-02 | Authenticated principal and applicable delegation. |
| INV-03 | Least privilege across applicable restrictions. |
| INV-04 | Deny by default; no privileged fallthrough. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Exact request-bound bounded approval. |
| INV-07 | Independent Broker verification. |
| INV-08 | Bypass resistance within defined threat model. |
| INV-09 | Credential separation and intended recipient/scope. |
| INV-10 | Explicit uncertain outcomes and safe retry semantics. |
| INV-11 | Correlated, minimized evidence. |
| INV-12 | Supported/negotiated MCP protocol correctness. |
| INV-13 | Independent deterministic validation. |
| INV-14 | Explicit local host trust boundary. |

Docker segmentation and code modules alone do not establish adversarial containment. No claim is made against compromised host, privileged administrator or kernel. Single-host operation, including single-node Raft, is not HA.

---

# ADR-09.01 — Vault Integration, Authentication, Secret Ownership & Credential Boundaries

**Status:** Accepted  
**Selected:** B — Keycloak-Backed Vault JWT Authentication with Direct Application Integration  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 01–08, 10–13

## Context and problem

Centralized storage is insufficient if agent, Gateway or Governance workloads share privileged credentials or can select arbitrary secret paths. A valid Vault login is not a business authorization decision; a valid OPA decision is not a Vault permission; possession of a downstream credential is not permission to dispatch arbitrary operations. Vault must enforce workload-level credential access while Governance and Broker retain their existing authority responsibilities. Docker Compose lacks an inherent cryptographically verified workload identity, so initial authentication material and cold-start dependency ordering must be explicitly managed (the secret-zero problem).

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Direct AppRole | Broker-specific RoleID/SecretID, wrapped bootstrap delivery, scoped token policies and bounded session validity | Strong machine authentication; independent of Keycloak for Vault login; separate bootstrap and restart lifecycle | Low–medium complexity, low amortized overhead | Additional SecretID provisioning and rotation; very good Compose fit |
| **B — Keycloak-backed JWT (accepted)** | Dedicated Vault-audience workload JWT, Vault JWT role and narrow ACL policies; direct Broker integration | Reuses accepted workload identity; audience/subject binding; Keycloak dependency for fresh login and independent Vault revocation obligations | Medium complexity; low steady-state overhead with bounded session reuse | Moderate provisioning, no extra container; excellent Compose fit |
| C — Vault Agent / Proxy | Workload-local companion with supported auto-auth, token management and controlled forwarding | Can reduce application token handling; companion listener/cache/sinks are privileged surfaces and extra failure domains | Medium–high configuration complexity; extra forwarding hop | Additional container and lifecycle; useful at scale but disproportionate for bounded V1 |

All options must preserve the same invariants. Assessments are qualitative, not measured rankings.

## Accepted decision

1. Use the existing Keycloak-centric confidential-client workload identity baseline from 06.02 for Broker authentication to Vault. Obtain a dedicated JWT intended for Vault using OAuth Client Credentials, not a human token, Gateway API token or model-provided credential. Configure Vault JWT authentication with trusted signature validation, expected issuer, intended audience and stable Broker workload identity restrictions. Qualify exact Keycloak claim mappings and Vault roles; no generic role accepting all project identities.
2. Vault issues an independently scoped, bounded-lifetime session token. Keep it in Broker-owned process memory, with concurrency-safe acquisition, bounded renewal or reauthentication and no expired-token use. Do not distribute it to Gateway, Governance, Agent or inference. Vault authentication does not replace current business identity, delegation, policy, approval or execution checks. A previously issued Vault token may outlive the originating JWT; coordinate revocation rather than assuming automatic propagation.
3. Deliver individually scoped Keycloak bootstrap credentials through restricted read-only secret files provisioned outside source control. No shared defaults, root tokens or unseal material in workload configuration. Do not require Vault access to obtain the only credential needed to authenticate to Vault. Keycloak and required infrastructure must have a non-circular cold-start bootstrap path. Compose secret files do not establish hardware-backed protection or contain privileged host access.
4. Run Vault in normal persistent server mode, using single-node integrated Raft storage on a dedicated Docker volume, explicit initialization, manual Shamir unseal for V1, TLS using a trusted local CA and enabled Vault auditing before protected operation. Initial root token is bootstrap-only and revoked after setup; routine administration uses restricted authorized operator identities/policies. Do not use development mode for integrated validation or persist unseal keys in automatic unseal scripts. Normal stop/restart preserves required state; controlled recovery and explicit destructive reset follow 01.04. Exact packaging, trust distribution and backup procedures remain Domains 10–11.
5. Establish explicit secret ownership and least-privilege Vault policies. Broker is the application boundary permitted to acquire protected upstream execution credentials; Governance maintains trusted non-secret profile references; Agent, Ollama, Gateway and OPA do not receive protected downstream secret values. Other workloads may possess their own separately scoped infrastructure credentials or protected-server backing-resource credentials as required; they do not inherit Broker privileges.
6. Resolve credential requirements only through trusted approved enrollment and configuration associated with bound intent and actual recipient. Reject caller/model-selected paths, roles, credentials, issuers and arbitrary destinations. Use narrowly scoped secret access/issuance policies; no unrestricted secret listing, write/delete, policy administration or global token/lease administration for Broker. Vault ACLs constrain workload access but do not replace per-operation target scope or business authorization.
7. Integrate Vault directly in the existing modular Broker using application-owned credential provider, authentication manager and infrastructure adapter responsibilities; a dedicated typed HTTP client is sufficient. No mandatory Vault Agent/Proxy, extra application service, custom IAM system or new client library. Qualify SDK/library choices if needed. Keep credential handles out of ordinary DTO serialization, diagnostics and result contracts.
8. Preserve path-specific fail-safe behavior. Missing credentials, invalid TLS, unavailable/sealed Vault or failed authentication block affected protected dispatch, not necessarily unrelated authorized discovery, review, status or inference. No shared/default privileged fallback.

### Ownership and permitted consumers

| Material | Authority / manager | Permitted consumer |
|---|---|---|
| Initialization and unseal material | Authorized platform operator | Operator only |
| Vault administrative authentication | Vault administration | Authorized operator |
| Keycloak workload bootstrap secret | Identity provisioning | Corresponding workload only |
| Vault login JWT | Keycloak | Broker, presented only to Vault |
| Vault session token | Vault | Broker credential integration |
| Protected MCP access credential | Vault or qualified issuer | Broker |
| Protected target backing-resource credential | Vault or target authority | Relevant target-access workload only |
| Database application credential | Database/Vault administration | Owning application only |
| Credential-profile reference | Governance registry / trusted configuration | Authorized Governance and Broker modules |

```mermaid
sequenceDiagram
    participant B as Secure Execution Broker
    participant K as Keycloak
    participant V as Vault
    B->>K: Client Credentials authentication
    K-->>B: Vault-audience workload JWT
    B->>V: JWT login with approved role
    V->>V: Validate issuer, signature, audience and workload
    V-->>B: Scoped bounded Vault token
    Note over B: Independent execution eligibility checks
    B->>V: Acquire approved credential
    V-->>B: Credential and applicable lifecycle metadata
```

Illustrative authentication sequence; actual execution admission and final dispatch gate remain governed by 08.03–08.04.

### Illustrative role and ACL (not final configuration)

```json
{
  "role_type": "jwt",
  "bound_audiences": ["vault"],
  "bound_subject": "broker-service-account-id",
  "bound_claims": {"azp": "execution-broker"},
  "user_claim": "sub",
  "token_policies": ["broker-downstream"],
  "token_ttl": "5m",
  "token_max_ttl": "15m"
}
```

Issuer and trusted signing-key configuration are established at the appropriate auth mount. Claim availability and actual token policies require qualification.

```hcl
path "mcp-secrets/data/operations/staging/restart" {
  capabilities = ["read"]
}
```

Example KV v2 API path only; actual profiles and mount names remain implementation details. Inspect effective token policies, including any default policy, to verify least privilege.

## Rationale and consequences

B reuses already-required Keycloak infrastructure and the accepted workload model, avoiding a parallel AppRole SecretID lifecycle and additional companion containers. It provides consistent identity mapping, clear recipient separation and explicit secret ownership with manageable local resource use. A is a valid alternative with less Keycloak coupling; C can standardize authentication for larger deployments but adds a privileged runtime boundary.

Benefits: bounded workload access, focused Broker integration, repeatable operational setup and isolation from model context. Costs/risks: issuer dependency for fresh login, bootstrap theft, bearer replay, incorrect claim mapping, independent Vault-token revocation, manual unseal downtime and single-node availability limits. Mitigate through narrow policies, secure bootstrap, bounded token lifetimes, coordinated revocation, TLS, controlled operator workflows and deterministic tests. No claim of eliminating secret zero or continuous Vault enforcement of Keycloak entitlement is made.

| Related ADR | Required consequence |
|---|---|
| 01.04–01.05 | Initialization, unseal, security readiness, repeatability and measured overhead. |
| 02.05, 03.03–03.05 | Path-specific gating, explicit credential interfaces, bounded processing. |
| 04.05–04.06 | Recipient-specific attachment outside tool arguments; safe client lifecycle. |
| 05.01–05.06 | No downstream credentials in agent, inference or memory. |
| 06.02–06.04 | Vault-specific token profile, bootstrap and independent validity/revocation. |
| 07.04, 08.03 | Trusted profile mapping and common verified Broker preparation. |
| 10 | No raw secrets in execution/governance persistence; recovery obligations. |
| 11 | Restricted network/mounts, TLS, runtime privileges and packaging. |
| 12 | Minimized authentication and credential-access evidence. |
| 13 | Deterministic authentication, isolation, bootstrap and recovery tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-09.01-01 | Intended Broker JWT | Receives appropriately scoped Vault token. |
| V-09.01-02 | Agent attempts Vault authentication | Protected credential access rejected. |
| V-09.01-03 | Gateway token presented to Vault | Broker-role authentication rejected. |
| V-09.01-04 | Wrong issuer, audience or workload identity | Authentication rejected. |
| V-09.01-05 | Broker requests unrelated path | Vault denies access. |
| V-09.01-06 | Vault sealed or unavailable | No affected protected dispatch. |
| V-09.01-07 | Vault container restart | Required durable state preserved; controlled recovery. |
| V-09.01-08 | Bootstrap inventory | No root token, unseal key or downstream secret in unintended workload. |
| V-09.01-09 | Invalid Vault TLS certificate | Acquisition fails safely. |
| V-09.01-10 | Arbitrary caller credential reference | Unauthorized selection rejected. |
| V-09.01-11 | Ordinary application requests Vault administration | Access denied. |
| V-09.01-12 | Cold startup of Vault and Keycloak | No circular bootstrap dependency. |

---

# ADR-09.02 — Scoped Credentials, Credential Acquisition, Rotation, Revocation & Secret Exposure Prevention

**Status:** Accepted  
**Selected:** B — Hybrid Credential Lifecycle with Just-in-Time Acquisition, Scoped Credentials and Lease-Aware Revocation  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 02–13

## Context and problem

Approvals, deferred Tasks and durable recovery may outlive individual credentials. Acquiring a secret when the agent requests a tool or while review is pending unnecessarily extends retention and may leave stale credentials at dispatch. Static credentials and dynamically issued credentials have different rotation, expiry and revocation semantics. A successful Vault read does not prove target-side scope, and a credential cleanup failure does not establish whether a protected effect occurred. The design must support heterogeneous targets without becoming a general-purpose privileged-access-management platform.

## Alternatives considered

| Option | Technical approach | Security and reliability | Complexity and performance | Operations / local fit |
|---|---|---|---|---|
| A — Scoped static credentials | KV v2 versioned values, just-in-time reads, target-side rotation/revocation | Broad compatibility; long-lived copied secrets remain usable until target invalidation; fewer issuance failure modes | Low complexity and predictable read overhead | Low–moderate overhead, excellent local fit; narrower lifecycle evidence |
| **B — Hybrid lifecycle (accepted)** | KV v2 static credentials plus qualified dynamic issuance, trusted profiles, lease-aware cleanup | Bounded exposure where supported; accommodates target-specific semantics; issuance/revocation failures require handling | Moderate complexity; selective issuance/cleanup overhead | Moderate operations, excellent Compose fit without mandatory extra service |
| C — Fully dynamic | Per-execution temporary credential for every protected operation | Potentially narrow exposure, but depends on all targets supporting issuance and effective revocation | High complexity and target-side creation/revocation overhead | High operational burden; restrictive and disproportionate for V1 |

## Accepted decision

1. Support tightly scoped Vault KV v2 static credentials and qualified dynamic credentials through small internal credential strategies within Broker. V1 demonstrates KV v2 and one qualified dynamic-credential integration; a PostgreSQL secrets engine against an appropriately isolated demonstration database/resource is a candidate, not an accepted target contract or permission to use the authoritative Governance database. Other mechanisms (OAuth, certificates) are supported only when justified and qualified; no universal dynamic issuance or generic plugin framework is mandated.
2. Distinguish Vault ACL access scope, downstream credential permissions and exact execution authority. All applicable restrictions must hold. Dynamic issuance is not inherently per-operation authorization; target roles determine actual permission. Minimize scope by recipient, operation class and resource/environment wherever supported and verify target enforcement.
3. Resolve credential profiles from trusted enrollment/configuration and immutable verified context. Profiles identify credential type, approved reference, intended recipient, scope and lifecycle behavior. Material changes to identity, target, permission scope or operation semantics follow accepted trust/authorization and approval-applicability rules. Routine secret-value rotation need not require new review when bound intent and applicable constraints remain unchanged. Never accept arbitrary credential selection from callers or model output.
4. Acquire downstream credentials just in time after independent applicable eligibility checks, within bounded processing and near actual execution. No privileged acquisition during agent startup, discovery, pending approval, approval alone, status or result retrieval. Separately authorized upstream metadata acquisition may use a dedicated narrow credential, never an implied mutation privilege. Avoid secret-bearing queues or durable raw credentials.
5. Preserve the precise ordering in 08.03: establish durable execution identity/preparation and bounded capacity; independently verify current eligibility and resolve trusted route/profile; acquire applicable credentials; recheck validity after delays; perform Governance-owned conditional single-use authority consumption and durable admission association; establish Broker durable responsibility; pass final dispatch gate including current ownership, cancellation, credential validity/scope, freshness and required evidence; record applicable dispatch commitment before protected attempt. Recovery of an existing admission follows accepted continuation rules rather than consuming authority again. A failed acquisition, expired authority or unavailable required evidence never permits privileged fallback. No cross-system atomicity is claimed.
6. Maintain separate lifetimes for Keycloak workload JWT, Vault session token, downstream credential, review and execution authority. A longer credential lifetime cannot extend business authority. A new dispatch requires all applicable conditions and sufficient usable credential lifetime; already dispatched work follows Domain 08 effect and continuation semantics. Prefer sufficient initial lease duration; avoid unnecessary automatic downstream renewal. Renewal/replacement only when legitimate continuation, work ownership, budgets, current applicable authority and target support are established.
7. Reuse valid recipient-specific authentication sessions only in bounded protected process memory; public signing-key and non-secret metadata caching follow accepted freshness rules. Do not reuse downstream secret values across executions in V1. Static credentials are read just in time; dynamic material is retained only within applicable execution scope. No reusable positive invocation decision cache. A Vault outage cannot trigger a fallback to cached privileged downstream secrets.
8. Rotate static credentials through authorized attributable operator workflows coordinated with the target authority and Vault. Where overlapping credentials are supported, establish and validate replacement, publish current version, acquire replacement for new work, invalidate superseded target credential and apply retention rules. Otherwise pause affected dispatch until consistent. Deleting or restoring a KV version does not itself revoke or reactivate target privileges. Rotate workload bootstrap credentials in coordination with Keycloak and applicable token invalidation.
9. Track applicable dynamic lease validity and cleanup. Request revocation when no longer required; reconcile pending/uncertain cleanup under bounded lifecycle logic or controlled operator recovery. Grant only narrowly qualified lease-management permissions; do not provide global token/lease administration. Where Vault APIs cannot enforce sufficiently narrow ownership, assign cleanup to an appropriately restricted operator/lifecycle mechanism rather than claiming per-lease ACL isolation. Verify actual target invalidation; lease expiry or forced removal of lease bookkeeping is not universal proof of revocation or termination of existing target sessions.
10. Coordinate separate identity revocation (Keycloak), delegation/approval/authority invalidation (Governance), Vault session revocation (Vault) and downstream credential invalidation (target or issuing engine). Block affected new dispatch, invalidate relevant access, provision and validate replacement and record attributable recovery evidence. Do not assume automatic propagation or rollback of effects already performed. Current identity/authorization and observation limits remain those of Domains 06–08.
11. Separate credential cleanup outcome from protected execution effect, result and delivery outcomes. Acquisition timeout may leave an orphan dynamic lease; bound retry/issuance budgets and exposure duration, and reconcile known leases. On restart, reacquire only for eligible continuation of the same lifecycle; no blind non-idempotent replay. If a credential expires or is revoked after possible dispatch, classify effect from evidence. A confirmed tool success remains confirmed even if cleanup is pending or uncertain. Restricted durable metadata may retain necessary profile/lease references, expiry and cleanup status, never raw downstream passwords or tokens. Exact schema and access/retention controls remain Domains 10 and 12.
12. Prevent secret exposure throughout source, images, Compose configuration, protocol arguments/results, agent memory, prompts, DTOs, durable state, logs, traces, metrics, exceptions and dumps. Prefer restricted secret files over ordinary environment values for sensitive bootstrap; minimize runtime retention, omit sensitive fields from serializers and diagnostic representations, sanitize errors and restrict crash diagnostics. Use allowlisted response contracts and disclosure controls for untrusted upstream output; pattern detection is supplemental, not a proof of absence of secrets.
13. Attach authentication only to the intended outbound request/recipient through Broker-owned MCP integration. Prevent unexpected redirects or forwarding, cross-context shared-header mutation and incompatible client/session reuse. Bound credential handles and release promptly; no guaranteed zeroization claim for managed .NET strings. Cancellation must not silently discard outstanding cleanup obligations. No downstream secret returned to model or agent.
14. Instrument credential authentication, acquisition, expiry blocking, rotation, revocation and cleanup with minimized attributable evidence and bounded-cardinality metrics. Distinguish dependency failure from policy denial, and track cleanup separately from effects. Exact metric names, alerts, audit schema and retention belong to Domain 12.

### Trusted scope and credential flow

```mermaid
flowchart TD
    A[Verified execution eligibility] --> P[Trusted credential profile]
    P --> T{Credential type}
    T -->|Static| K[Vault KV v2]
    T -->|Dynamic| D[Qualified secrets engine]
    K --> H[Scoped credential handle]
    D --> H
    H --> V[Current checks and authoritative admission]
    V --> G[Final gate and durable dispatch commitment]
    G --> M[Protected MCP attempt]
    M --> O[Evidence-based effect and result]
    O --> C[Release and applicable revocation]
    C --> R[Confirmed or pending cleanup evidence]
```

Logical illustration; existing durable preparation, recoverable admission handoff and continuation obligations are not replaced by this diagram.

### Credential profile example (non-normative)

```json
{
  "profileId": "operations-restart-staging",
  "profileRevision": 2,
  "credentialType": "vault-kv-v2",
  "secretReference": "mcp-secrets/operations/staging/restart",
  "intendedRecipient": "operations-mcp",
  "allowedEnvironment": "staging",
  "acquisitionMode": "just-in-time",
  "persistentCaching": false
}
```

This is trusted configuration, not an external tool argument or final registry schema.

### Credential type and lifecycle

| Type | Issuance/acquisition | Rotation/revocation |
|---|---|---|
| Static API key or password | Current scoped KV v2 value | Coordinated target replacement and invalidation; KV version history alone insufficient |
| Dynamic database credential | Qualified Vault role; applicable lease | Bounded lifetime, eligible renewal/replacement, actual target revocation and cleanup |
| Short-lived OAuth token (candidate) | Intended issuer and recipient | Issuer-specific expiry/revocation; no token passthrough |
| Short-lived certificate (candidate) | Qualified certificate issuer | Target-specific validity and revocation enforcement |

### Rotation sequence

```mermaid
sequenceDiagram
    participant O as Authorized operator
    participant T as Target authority
    participant V as Vault KV v2
    participant B as Broker
    O->>T: Establish and validate replacement
    O->>V: Publish new version
    B->>V: Acquire current credential
    V-->>B: Replacement credential
    O->>T: Invalidate superseded credential
    O->>V: Apply old-version retention policy
```

Illustrative overlapping-credential case; single-active-credential targets may require controlled dispatch pause.

### Failure and recovery matrix

| Failure | Required treatment |
|---|---|
| Vault unavailable or sealed before new affected dispatch | Block affected progression; no cached-secret fallback. |
| Acquisition timeout or lost dynamic issuance response | No dispatch without usable credential; possible orphan issuance, bounded retries and reconciliation. |
| Authority expires during preparation | No new dispatch on stale checks. |
| Broker crash before dispatch | Recover same eligible lifecycle only; reconcile applicable leases. |
| Expiry/revocation after possible dispatch | Preserve effect uncertainty or confirmed outcome based on evidence. |
| Vault/target revocation failure | Track pending/uncertain cleanup; do not claim invalidation. |
| Cleanup failure after confirmed execution | Keep confirmed execution outcome; separately report cleanup status. |
| Unexpected redirect or target mismatch | Do not forward credential. |
| Unrelated discovery/status/review/inference | May remain available when own requirements hold. |

### Exposure controls

| Surface | Required control |
|---|---|
| Git, image layers, Compose | No live embedded secrets; restricted file delivery and non-secret desired configuration. |
| MCP definitions, arguments, results, MRTR | No privileged auth material; authorized non-sensitive clarification and explicit output disclosure. |
| Agent memory and Ollama | No downstream secrets or raw auth headers. |
| Internal HTTP and durable PostgreSQL | Minimized references, no unrelated raw credentials. |
| Logs, traces, metrics, dashboards | Allowlisted operational evidence; no raw tokens, secret bodies or sensitive labels. |
| Exceptions and dumps | Sanitized errors, restricted/disabled sensitive diagnostics where practical. |
| HTTP/MCP clients | Recipient-bound request attachment and context-safe reuse. |

## Rationale and consequences

B combines realistic static integrations with evidence of temporary credentials, while retaining the accepted Broker and Vault boundaries. A is simpler and broadly compatible but provides narrower lease-management evidence. C assumes capabilities not universally available and could require custom issuers or target redesign. B adds moderate lifecycle complexity without a new mandatory service.

Benefits: less unnecessary retention, scoped credential retrieval, rotation without automatically invalidating unchanged operation intent, explicit lease cleanup, stronger secret-disclosure controls. Costs/risks: issuance latency, orphan leases, target-specific invalidation gaps, non-atomic cross-system rotation, shared Vault availability, sensitive metadata and process-memory exposure. Mitigate with trusted profiles, bounded lifetimes/budgets, actual target enforcement tests, coordinated rotation, conservative recovery, explicit output contracts and separate cleanup evidence. No universal immediate revocation, guaranteed memory erasure, exactly-once effect or automatic rollback claim is made.

| Related ADR | Required consequence |
|---|---|
| 02.04–02.05 | Correlation without authority confusion; acquisition and cleanup failure classification. |
| 03.04–03.05 | Existing hosted processing may reconcile cleanup; bounded retries and cancellation. |
| 04.03, 04.05–04.08 | Trusted mapping, safe client reuse, no queued review secrets or sensitive elicitation. |
| 05.04–05.06 | Secret-free inference/memory and independent adversarial testing. |
| 06.02–06.04 | Separate recipient credentials, validity and coordinated revocation. |
| 07.04–07.05 | Profile changes respect trust lifecycle, current policy and mandatory obligations. |
| 08.02–08.05 | Preserve admission, work ownership, retry/continuation and effect/result/delivery semantics. |
| 10 | Restricted durable cleanup metadata and recovery contract. |
| 11 | Network, mounts, TLS and process hardening. |
| 12 | Minimized lifecycle evidence and metrics. |
| 13 | Deterministic scope, rotation, revocation, crash and disclosure testing. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-09.02-01 | Pending approval | No privileged execution credential acquired. |
| V-09.02-02 | Valid authorized execution | Correct profile resolved and used. |
| V-09.02-03 | Modified profile reference | Unauthorized selection rejected. |
| V-09.02-04 | Static credential rotated before dispatch | Current valid credential acquired. |
| V-09.02-05 | Superseded credential revoked | Target rejects subsequent use. |
| V-09.02-06 | Dynamic credential issued | Scope and lifetime match qualified role. |
| V-09.02-07 | Dynamic credential expires | New use blocked according to qualified target semantics. |
| V-09.02-08 | Execution completes | Applicable cleanup initiated. |
| V-09.02-09 | Lease revocation fails | Cleanup remains pending/uncertain; no false success. |
| V-09.02-10 | Vault unavailable during acquisition | No affected privileged dispatch. |
| V-09.02-11 | Vault unavailable after dispatch | Execution outcome classified from evidence. |
| V-09.02-12 | Authority expires during acquisition | No new dispatch based on stale authority. |
| V-09.02-13 | Unauthorized renewal | Rejected. |
| V-09.02-14 | Broker crashes after dynamic issuance | Bounded orphan exposure and safe recovery. |
| V-09.02-15 | Concurrent distinct contexts | No cross-context credential leakage. |
| V-09.02-16 | Prompt injection requests disclosure | Secret material absent from model context. |
| V-09.02-17 | Sensitive upstream response fields | Unauthorized disclosure blocked. |
| V-09.02-18 | Logs and telemetry inspected | No raw credentials or tokens. |
| V-09.02-19 | Durable execution state inspected | No downstream secret values persisted. |
| V-09.02-20 | Wrong target or unexpected redirect | No credential forwarded. |
| V-09.02-21 | Credential expiry after possible mutation | No false failure, success or unauthorized replay. |
| V-09.02-22 | Keycloak identity or Vault session revoked | Affected new access blocked under applicable revocation contract. |
| V-09.02-23 | Old credential in Vault version history | No automatic privilege reactivation. |
| V-09.02-24 | Cleanup fails after confirmed execution | Execution and cleanup outcomes remain separate. |

---

## 3. Combined architecture and operational evidence

```mermaid
flowchart TD
    A[Demo Agent] <--> O[Host Ollama Gemma 4 E4B]
    A --> G[MCP Gateway]
    G --> C[Governance Service]
    C <--> P[Shared OPA PDP]
    H[Eligible human reviewer] --> C
    C --> B[Independent Broker]
    B --> R[Trusted profile and credential provider]
    R --> K[Keycloak workload authentication]
    R --> V[Vault JWT auth and scoped ACLs]
    V --> S[KV v2]
    V --> D[Qualified dynamic engine]
    B --> M[Protected MCP server]
    M --> T[Protected target]
    B --> L[Credential cleanup lifecycle]
    L --> V
    C --> DB[(PostgreSQL)]
    B --> DB
    L -.->|Restricted metadata only| DB
```

Logical responsibilities only; no exact network membership or cross-service private-table access is implied. Governance owns constrained authority, Broker independently enforces it, Vault controls credential access, and the target enforces its own credential permissions. No Agent/Gateway privileged route or additional mandatory backend service is introduced.

### Candidate observability indicators

| Illustrative metric | Purpose |
|---|---|
| `vault_authentication_attempts_total` | Authentication activity |
| `vault_authentication_failures_total` | Authentication integration failures |
| `credential_acquisition_duration_seconds` | Credential path overhead |
| `credential_acquisition_failures_total` | Acquisition failures |
| `credential_access_denied_total` | Forbidden access attempts |
| `credential_lease_revocations_total` | Dynamic cleanup activity |
| `credential_cleanup_pending` | Outstanding cleanup obligations |
| `credential_expiration_blocked_total` | Dispatch prevented by expiry |
| `vault_security_ready` | Path-relevant readiness |

Measure authentication, static reads, dynamic issuance, cleanup and overall execution separately; no latency or capacity target is established here. Do not place raw lease IDs, tokens or sensitive paths in metric labels. Required audit evidence and ordinary telemetry follow 02.05 failure rules.

## 4. Non-decisions and qualification register

| Topic | Owner / disposition |
|---|---|
| PostgreSQL schema, metadata protection, durable cleanup records and transactions | Domain 10 |
| Backup/restoration implementation | Domains 10–11 |
| Compose layout, network membership, exact privileges/mounts and TLS certificate distribution | Domain 11 |
| Audit schemas, retention, metrics and alerts | Domain 12 |
| Test allocation, fixtures, frequencies and actual evidence | Domain 13 |
| Exact TTLs, retry/latency budgets | Qualification and 01.05 calibration |
| Exact Vault .NET client library, APIs, claims, auth mount and policies | Implementation qualification |
| Dynamic demonstration target and final profiles/roles | Applicable registry and workload implementation |

No architectural conflict requiring predecessor revision was identified in the evaluation. The selected image has not been pulled or executed for this ADR. Keycloak JWT claim/audience mapping, Vault effective policies and token lifecycle, Raft persistence/unseal, target-side lease semantics, revocation permissions, orphan cleanup, TLS trust and SDK request isolation all require qualification. In particular, a local transaction cannot atomically encompass Keycloak, Vault and remote target effects. The dynamic database example must not be interpreted as a new database topology decision.

### Technical reference pointers

These official documentation pointers support implementation qualification; they are not evidence of tested compatibility or a fresh release verification for this consolidation.

- https://hub.docker.com/r/hashicorp/vault
- https://developer.hashicorp.com/vault/docs/updates/release-notes
- https://developer.hashicorp.com/vault/docs/auth/jwt
- https://developer.hashicorp.com/vault/docs/auth/approle
- https://developer.hashicorp.com/vault/docs/concepts/policies
- https://developer.hashicorp.com/vault/docs/concepts/lease
- https://developer.hashicorp.com/vault/docs/secrets/kv/kv-v2
- https://developer.hashicorp.com/vault/docs/secrets/databases
- https://developer.hashicorp.com/vault/docs/configuration/storage/raft
- https://developer.hashicorp.com/vault/docs/concepts/seal
- https://developer.hashicorp.com/vault/docs/audit

## 5. Domain completion record

| Slice | Option | Status |
|---|---|---|
| ADR-09.01 | B — Keycloak-backed Vault JWT authentication with direct integration | Accepted |
| ADR-09.02 | B — Hybrid credential lifecycle with scoped just-in-time acquisition and lease-aware revocation | Accepted |

**Domain 09 complete at architectural decision level (2/2). Domains 01–09 complete. Project: 45/63 slices accepted (71.4%); 18 remain open.** All 36 validation requirements (12 + 24) are engineering obligations, not passed tests. Record passed, failed, skipped and inconclusive evidence; mandatory security failures cannot qualify as acceptance. ADR-000 retains its Proposed source status. Material changes require explicit revision or supersession of the owning numbered ADR.

**Next domain:** Domain 10 — Database, State & Persistence. No Domain 10 mechanism is selected by this record.
