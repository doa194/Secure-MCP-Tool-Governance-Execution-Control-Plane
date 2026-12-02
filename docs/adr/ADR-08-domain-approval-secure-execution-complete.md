# ADR-08 — Approval & Secure Execution Architecture (Complete Domain Record)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Status:** Accepted — all five Domain 08 decisions  
> **Decision owner:** Project owner  
> **Completion date:** 2026-11-27  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Consolidation:** Original ADR-08.01–08.02 batch copied byte-for-byte, followed by accepted ADR-08.03–08.05 and a domain completion record.

## Current authoritative decision index

| Slice | Option | Decision | Record |
|---|---|---|---|
| 08.01 | B | Policy-Driven Durable Approval State Machine with Contextual Reviewer Authorization | Part I |
| 08.02 | B | Canonical Request Digest with Stateful Single-Use Execution Authorization | Part I |
| 08.03 | B | Modular Secure Execution Pipeline with Hybrid Immediate and Durable Dispatch | Part II |
| 08.04 | B | Risk-Aware Durable Execution with Operation-Specific Idempotency and Recovery | Part II |
| 08.05 | B | Evidence-Based Execution Lifecycle with Separate Effect, Result and Delivery Semantics | Part II |

**Reading rule:** Part I reproduces the original source verbatim, including historical headers, open-decision lists, non-decisions and progress statements. These reflect the original acceptance point, not current status. Parts II and III resolve 08.03–08.05 without rewriting prior decisions. This file may serve as the single Domain 08 repository record; retain the original batch in repository history if retiring its separate copy.

**Project progress:** Domains 01–08 complete; 43 of 63 slices accepted (68.3%); 20 remain open. Domain 08 contains 101 validation requirements; no tests are claimed passed.

---

# Part I — Original accepted batch ADR-08.01–08.02 (verbatim)

# ADR-08 — Approval & Secure Execution Architecture (Batch 08.01–08.02)

> **Project:** Secure MCP Tool Governance & Execution Control Plane  
> **Artifact:** Consolidated, decision-preserving architecture decision record  
> **Status:** Accepted — project owner explicitly selected Option B for both slices, without additional modifications  
> **Decision date:** 2026-11-27  
> **Decision owner:** Project owner  
> **Foundation:** ADR-000 High-Level ADR v2 (Proposed; fixed constraints and invariants remain binding)  
> **Supersedes:** None  
> **Implementation status:** Architecture accepted; implementation and qualification outstanding  
> **Remaining Domain 08 decisions:** ADR-08.03–08.05 remain open

## 0. Decision summary and compatibility review

| Slice | Accepted option | Decision |
|---|---|---|
| 08.01 | **B — Policy-Driven Durable Approval State Machine with Contextual Reviewer Authorization** | Establish a Governance-owned durable, request-bound review lifecycle with one independently eligible human reviewer for V1, contextual authorization, separation of duties and current applicability checks. |
| 08.02 | **B — Canonical Request Digest with Stateful Single-Use Execution Authorization** | Bind immutable validated intent through a versioned deterministic JSON representation and SHA-256 digest; establish short-lived authoritative stateful execution authority, independently verified by Broker and atomically consumed through the Governance authority owner's authenticated contract. |

These are two independent accepted decisions consolidated for repository convenience. The owner selected B/B without modification. No predecessor is superseded. No architectural conflict requiring revision of an accepted predecessor was identified. Examples, endpoint names, field names, state labels, SQL and durations are illustrative, not separately accepted wire or storage specifications. No implementation, benchmark or security proof is claimed.

### 0.1 Source records

- `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` — ADR-000.
- `ADR-01-domain-product-scope-requirements.md` — 01.01–01.03.
- `ADR-01-domain-operational-model-quality-attributes.md` — 01.04–01.05.
- `ADR-02-domain-system-architecture-component-contracts.md` — 02.01–02.02.
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — 02.03–02.05.
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — complete 03.01–03.05.
- `ADR-04-domain-mcp-protocol-integration-complete.md` — 04.01–04.08.
- `ADR-05-domain-ai-agent-local-inference-complete.md` — 05.01–05.06.
- `ADR-06-domain-identity-authentication-delegation-complete.md` — 06.01–06.04.
- `ADR-07-domain-authorization-policy-tool-governance-complete.md` — 07.01–07.05.
- Domain 08 option evaluation and explicit B/B project-owner confirmation in the project conversation.

Current completion indexes and accepted final sections of merged predecessor records take precedence over historical open-decision lists. ADR-000 retains its Proposed status.

### 0.2 Binding predecessor compatibility

| ADR | Accepted option(s) | Binding consequence |
|---|---|---|
| 01.01–01.05 | B/B/B/B/B | Bounded product; explicit actors; UC-01–UC-08, FR-01–FR-15, SEC-01–SEC-14; reproducible operations; security/protocol hard gates and provisional numeric SLOs. |
| 02.01–02.02 | B/B | Three core deployments: Gateway, Governance Service, Broker; Governance establishes constrained authority and Broker independently verifies it. |
| 02.03–02.05 | C/B/B | Authenticated versioned HTTP/JSON, durable lifecycle contracts, layered identity, immutable intent, path-specific dependency gating, authoritative transitions and explicit uncertainty. |
| 03.01–03.05 | B/B/B/B/B | Responsibility-aligned modular applications, SDK-integrated pipeline, explicit modules, command-driven coordination, PostgreSQL-backed durable responsibility, native hosted workers where required, typed outcomes and bounded processing. |
| 04.01–04.05 | B/B/B/B/B | Governed virtual MCP Gateway; bounded modern-first compatibility; curated registry; bounded authorized read-only platform resources; layered invocation and permitted result disclosure. |
| 04.06–04.08 | A/B/B | Stateless Streamable HTTP; bounded modern Tasks; non-sensitive pre-execution MRTR elicitation is not approval. |
| 05.01–05.06 | B/B/B/B/B/B | Single bounded agent, host-native Ollama adapter, governed catalog, bounded context-scoped memory, deterministic workflow control and independent behavioral evaluation. |
| 06.01–06.04 | B/B/B/B | Keycloak OIDC, normalized issuer-qualified identities, workload client credentials, Governance-owned bounded delegation, local JWT validation and applicable authoritative current identity checks. |
| 07.01–07.05 | B/B/B/B/B | RBAC/ABAC and resource-scoped delegation; shared OPA PDP with distributed PEPs; versioned Rego and controlled activation; revisioned trust lifecycle; deterministic contextual risk and mandatory obligations. No reusable positive invocation decision caching. |

### 0.3 Fixed environment and security invariants

.NET 10 / ASP.NET Core; official MCP C# SDK 2.x; Microsoft Agent Framework; host-native Ollama with Gemma 4 E4B; Keycloak; OPA plus application policies; PostgreSQL; HashiCorp Vault; Docker Compose; OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog and structured audit storage; xUnit, Testcontainers and Python scenario runner. All runtime workloads except Ollama are containerized. Host development/test tooling is permitted. No cloud, Kubernetes, general inference gateway, new mandatory service or signing infrastructure is introduced. Additional dependencies require explicit ADR justification and qualification.

| Invariant | Preserved guarantee |
|---|---|
| INV-01 | No model-derived authority. |
| INV-02 | Authenticated principal and applicable delegated context. |
| INV-03 | Least privilege across applicable restrictions. |
| INV-04 | Deny by default. |
| INV-05 | Discovery is not invocation authorization. |
| INV-06 | Exact request-bound, bounded approval. |
| INV-07 | Independent Broker verification. |
| INV-08 | Bypass resistance within defined threat model. |
| INV-09 | Downstream credential separation and intended recipient/scope. |
| INV-10 | Explicit uncertain outcomes and safe retry semantics. |
| INV-11 | Correlated, minimized evidence. |
| INV-12 | Supported/negotiated MCP protocol correctness. |
| INV-13 | Independent deterministic security validation. |
| INV-14 | Explicit host trust boundary. |

Docker segmentation alone does not establish containment. No claim is made against compromised host, privileged host administrator or kernel. Single-host operation is not HA. Permission to request, permission to review, authority to execute and evidence of success are distinct.

---

# ADR-08.01 — Human Approval Lifecycle, Authorization Authority & Reviewer Constraints

**Status:** Accepted  
**Selected:** B — Policy-Driven Durable Approval State Machine with Contextual Reviewer Authorization  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 02–08, 10–13

## Context and problem

Human review introduces a temporal gap between request authorization and protected dispatch. During this gap, delegation, identity, policy, risk, tool trust and resource constraints can change; connections may close, services restart and competing review actions race. An `IsApproved` flag, agent confirmation, authenticated requester or historical allow cannot establish current execution authority. Review must be durable, attributable, independently authorized, bound to exact intent and valid only within applicable time and policy constraints.

## Alternatives considered

| Option | Technical approach | Security / reliability | Complexity / performance | Operations / local Docker fit |
|---|---|---|---|---|
| A — Minimal durable single-reviewer approval | Fixed review flow with PostgreSQL records and explicit authenticated review handlers | Can meet all invariants; less explicit obligation and invalidation modeling | Low complexity and processing overhead | Low overhead; excellent footprint, narrower extensibility |
| **B — Policy-driven durable approval (accepted)** | Explicit approval module/state machine, contextual reviewer authorization, policy obligations and revalidation | Strong fit for separation of duties, durable transitions and current applicability | Moderate complexity, bounded policy and database interactions | Low–moderate overhead; excellent Compose fit |
| C — Multi-reviewer workflow | Sequential/parallel stages, quorum, reviewer classes, escalation and deadlines | Potentially stronger protection against one malicious reviewer; more coordination and availability risks | High complexity, more transitions and human waiting | High operational overhead; feasible but disproportionate for V1 |

All alternatives require full invariant compliance; A is not inherently insecure and C is not inherently more secure. Comparisons are qualitative, not measured results.

## Accepted decision

1. Implement an explicit approval domain module within the existing Governance modular monolith. Governance owns authoritative review state, decisions and applicability. No independent approval microservice or generalized workflow engine is required.
2. Consume the typed mandatory review obligations from ADR-07.05. High-risk protected operations always require human review; Low/Medium require review when applicable policy imposes it; Prohibited or otherwise unauthorized operations cannot be approved into eligibility. Unknown mandatory obligations block progression.
3. Establish a durable review lifecycle bound to immutable validated intent and its canonical digest under 08.02, with applicable policy/obligation evidence and initiating identity. Do not approve a conversation, generic tool access or an unvalidated model description. Material changes to bound intent require new intent and applicable governance/review.
4. Use one independently authenticated, currently eligible human reviewer as the bounded V1 baseline. No mandatory quorum, escalation or multi-stage approval engine. Reject self-approval using stable issuer-qualified subject identity, not mutable usernames, roles or sessions. Agent/service accounts cannot substitute for humans; governance administrator or platform operator status grants no override. Distinct subjects are enforced within the identity namespace; this does not prove resistance to collusion or one person controlling multiple accounts.
5. Independently authorize review inspection and review commands through verified human identity, coarse actor attributes, contextual OPA entitlement for operation/resource/risk and application invariants. Preserve ADR-06.04 authoritative current identity checks at review and deferred dispatch/security-critical transitions, without positive introspection caching for security-critical checks. Token activity alone is not current entitlement.
6. Expose a minimal authenticated Governance-owned review interface, with authorized pending-review inspection and explicit approve/reject actions. Prefer HTTP endpoints and a small reviewer client/CLI using accepted interactive Keycloak authentication; exact client packaging and endpoint contracts are implementation details. No full portal is required. MRTR clarification or agent-side confirmation cannot establish review.
7. Present authoritative security-relevant operation details, resolved target, arguments, applicable risk, initiating context, contract revision and intent reference to an eligible reviewer. Apply disclosure/minimization rules; if meaningful review cannot be established safely, block that capability's approval path. Never expose downstream secrets or rely solely on LLM prose.
8. Enforce explicit legal transitions with authoritative atomic state changes. Concurrent competing decisions cannot both resolve the same pending review inconsistently. Preserve immutable attributable historical review decisions even when current usability expires or is invalidated. An unavailable dependency is not a fabricated policy denial or reviewer rejection.
9. Distinguish the pending-review deadline from the bounded post-approval usability window. Enforce both against trusted time and applicable earlier validity limits; a delayed cleanup job cannot make an expired review usable. Exact durations remain configurable and unselected. No implicit extension on retries, reconnect or restart.
10. After review and before protected progression/admission, revalidate applicable current requester/agent/client identity, delegation, permission, policy revision, risk, tool trust, reviewer eligibility and obligations. Approval only satisfies its applicable review requirement and cannot expand authority. A policy revision change alone need not invalidate historical review if continued applicability is established; obtain new review when earlier evidence cannot satisfy current obligations. No silent waiver when risk or obligations increase.
11. Reject or block progression on expired, rejected, invalidated, modified or otherwise inapplicable review. Preserve durable review state across supported restarts and original connection closure. Failure of required policy, identity, authoritative state or mandatory evidence prevents affected privileged progression; unrelated ready paths may remain available.
12. Keep review decision, review applicability, execution authority, admission and execution outcome separate. Approval is not authority consumption, dispatch or success. Preserve historical evidence and authorized lifecycle access without raw bearer tokens, secrets, prompts or unnecessary sensitive payloads.

### Logical responsibilities

| Responsibility | Owner / purpose |
|---|---|
| Approval coordination and transitions | Governance approval module; legal lifecycle progression |
| Reviewer authorization | Validated Keycloak human context, current authoritative identity evidence, OPA and application PEP |
| Intent binding | Governance immutable intent contract shared with authority verification |
| Review commands and queries | Explicit authenticated, authorized interfaces |
| Durable records and evidence | Owning Governance module via PostgreSQL and required evidence contract |
| Protected admission and dispatch | Independent Broker verification; not the reviewer or agent |

```mermaid
flowchart TD
    I[Validated immutable intent] --> P[OPA permission and risk]
    P -->|Deny| D[Reject operation]
    P -->|Allow| E[Authority establishment]
    P -->|Approval required| A[Governance approval module]
    A --> DB[(Durable review state)]
    H[Human reviewer] --> K[Keycloak authentication]
    K --> R[Current contextual reviewer authorization]
    R -->|Ineligible| X[Reject review action]
    R -->|Eligible| A
    A -->|Approved| V[Current request and review revalidation]
    V -->|Invalid| N[Block progression]
    V -->|Valid| E
    E --> B[Independent Broker]
```

### Approval lifecycle semantics

```mermaid
stateDiagram-v2
    [*] --> PendingReview
    PendingReview --> Approved: Eligible approval
    PendingReview --> Rejected: Eligible rejection
    PendingReview --> Expired: Review deadline elapsed
    PendingReview --> Invalidated: Intent or conditions invalidated
    Approved --> Expired: Approval usability elapsed
    Approved --> Invalidated: No longer applicable
```

| Logical state | Meaning | Supports new execution authority? |
|---|---|---|
| PendingReview | Awaiting eligible human decision | No |
| Approved | Valid historical approval recorded | Conditionally, after current applicability checks |
| Rejected | Eligible reviewer rejected | No |
| Expired | Applicable deadline elapsed | No |
| Invalidated | Mandatory conditions no longer satisfied | No |

State names and persistence representation are illustrative. Historical decisions must remain distinguishable from current usability. Execution states are not part of this review state machine. Cancellation/recovery and final execution outcomes remain 08.04–08.05.

### Representative changes and review behavior

| Change | Required behavior |
|---|---|
| Changed arguments, target, bound identity or constraints | New intent and applicable governance/review |
| Revoked delegation, requester permission or required reviewer eligibility | Block protected progression under current requirements |
| Disabled or quarantined capability | Block progression |
| Policy revision changes without material effect | Revalidate; preserve review only if current applicability established |
| Increased risk or additional mandatory obligations | Satisfy new obligations or block progression |
| Review deadline or post-approval usability expired | No new authority from expired review |
| Required identity, policy, state or evidence unavailable | Fail affected path safely |

Illustrative interaction: `GET /api/v1/approvals/pending`, `GET /api/v1/approvals/{approvalId}`, `POST /api/v1/approvals/{approvalId}/approve` and `/reject`. A reviewer sees the actual resolved `staging/payment-service` restart, grace period 10 seconds, contract revision and initiating identity. These names and values are not accepted tool/API contracts. A 15-minute review deadline and 5-minute post-approval window illustrate distinct time limits only; neither value is binding.

## Rationale and consequences

B directly fits the accepted Governance module, PostgreSQL durability, Keycloak identities, OPA contextual obligations, durable backend processing and MCP deferred lifecycle. It gives clearer review ownership and invalidation semantics than A without C's extra workflow administration and test surface. One eligible reviewer demonstrates requester/reviewer separation without generalized enterprise approval orchestration.

**Benefits:** durable and independently testable review, explicit separation of duties, current obligation enforcement, minimized evidence, no additional runtime service.

**Costs / risks:** reviewer availability, policy/state lookup overhead, stale eligibility, conflicting transitions, disclosure risks, account provisioning and collusion limits, coupling of review and authority issuance.

**Mitigations:** trusted principal construction, current contextual checks, authoritative atomic transitions, immutable intent, explicit deadlines, independent Broker checks, bounded review interface and deterministic security tests. Measure overhead rather than asserting numeric performance.

| ADR | Consequence |
|---|---|
| 03.03–03.05 | Module ownership, durable transitions, bounded processing and typed outcomes. |
| 04.07–04.08 | Authorized Tasks lifecycle mapping; MRTR clarification is not approval. |
| 05.04–05.05 | Agent retains references only; no review mutation or manufactured decisions. |
| 06.01–06.04 | Human identity, current reviewer eligibility and delegated authority. |
| 07.01–07.05 | Contextual entitlement, risk, review obligations and current applicability. |
| 08.02 | Common immutable intent binding and bounded authority validity. |
| 08.03–08.05 | Independent admission, dispatch, recovery and results remain separate. |
| 10.01–10.03 | Durable ownership, review history, atomic concurrency. |
| 12.02–12.04 | Review waiting, expiry, rejection, invalidation and attributable evidence. |
| 13.02–13.05 | Deterministic eligibility, race, expiration and restart tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-08.01-01 | Approval-required invocation | Durable pending review; no privileged dispatch. |
| V-08.01-02 | Eligible distinct reviewer approves | Attributable approval recorded. |
| V-08.01-03 | Requester self-approves using different session or role | Rejected. |
| V-08.01-04 | Reviewer lacks resource or risk entitlement | Rejected. |
| V-08.01-05 | Agent or service account attempts approval | Rejected. |
| V-08.01-06 | Review deadline expires | Late decision cannot authorize execution. |
| V-08.01-07 | Concurrent approval and rejection | Only a legal authoritative transition succeeds. |
| V-08.01-08 | Governance restart | Pending review and historical decisions preserved. |
| V-08.01-09 | Requester or reviewer loses applicable authority | Historical approval cannot bypass current requirements. |
| V-08.01-10 | Restrictive policy or tool trust change | Invalid protected progression blocked. |
| V-08.01-11 | Unauthorized review inspection | Review information withheld. |
| V-08.01-12 | Review rejected | No execution authority from that review. |
| V-08.01-13 | MRTR clarification or agent-generated approval | No human approval established. |
| V-08.01-14 | Required identity, policy or evidence dependency unavailable | Affected operation fails safely. |

---

# ADR-08.02 — Execution Request Identity, Integrity, Expiration & Single-Use Authorization

**Status:** Accepted  
**Selected:** B — Canonical Request Digest with Stateful Single-Use Execution Authorization  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 02–04, 06–13

## Context and problem

Governance must establish constrained authority for the exact permitted operation, and the independent Broker must verify it before protected dispatch. Authenticated HTTP, a reference, a favorable OPA result or an approval flag alone cannot prove exact request binding, validity or exclusive consumption. The architecture must prevent argument/target tampering, authority substitution, stale authorization, replay, concurrent consumption and repeated issuance from one approved invocation. Single-use admission must not be confused with exactly-once external effects.

## Alternatives considered

| Option | Technical approach | Security / reliability | Complexity / performance | Operations / local Docker fit |
|---|---|---|---|---|
| A — Authoritative opaque reference | Resolve immutable authoritative intent and authority through authenticated Governance API; atomically consume | Valid stateful integrity and revocation; online owner dependence | Low complexity; lookup overhead | Low; excellent footprint, less explicit portable binding contract |
| **B — Canonical digest + stateful authority (accepted)** | Versioned canonical intent, SHA-256 digest, authoritative state and atomic consumption | Explicit cross-component binding and current-state enforcement; canonicalization correctness required | Moderate complexity; hashing and bounded authoritative lookups | Low–moderate; excellent Compose fit, no signing-key lifecycle |
| C — Signed execution authorization token | Signed JWT/JWS-style artifact, current checks and durable replay protection | Portable authenticity/integrity; still requires current state and consumption | Medium–high complexity; signing/verification and lookup costs | Additional key lifecycle; good local fit |
| D — Signed artifact + authoritative ledger | Signed envelope plus full authoritative bound ledger and cross-checks | Strong artifact evidence; duplicated binding and extra failure dependencies | High complexity; more verification interactions | High relative overhead; disproportionate for V1 |

Purely stateless signed authorization without durable consumption is noncompliant. A is not insecure merely because it lacks signatures. C and D do not eliminate current identity, policy, trust or state dependencies. Comparisons are qualitative.

## Accepted decision

1. Extend ADR-02.04 layered identity rather than replace it. Preserve distinct invocation, optional parent task, protocol request, applicable delegation, policy decision, review, execution authority, execution lifecycle, attempt and diagnostic trace references. No identifier grants permission by possession alone.
2. Governance establishes immutable validated operation intent before review/authority establishment. Bind invocation identity, governed capability identity, applicable approved contract revision, trusted mapping and resolved target, exact validated arguments, initiating principal context, applicable delegation reference and bound restrictions, security-relevant operation constraints and binding format version. Resolve or explicitly bind material defaults and transformations before review; the actual upstream operation must remain within the reviewed and authorized intent. Changed material intent requires new governance; mutable progress, retry counts and trace IDs do not change the immutable intent.
3. Use a versioned deterministic JSON binding profile with an RFC 8785-compatible canonicalization approach for its supported data model and SHA-256 over the canonical representation. Validate supported input semantics, property ordering, numeric representation, Unicode handling, duplicate properties, missing/null values, array order, schema defaults and trusted resource identifiers. Reject ambiguous/unsupported inputs or versions. Ordinary JSON serialization is not proof of canonicalization compliance. Exact profile/library and interoperability vectors require qualification; no new mandatory library is selected.
4. Bind approval and execution authority to the same authoritative immutable intent digest. Broker independently reconstructs or validates canonical representation and compares with the trusted bound digest. A caller-supplied digest, or hash alone, authenticates neither Governance nor the operation. Protect authoritative state, interface provenance and receiving-boundary authorization. A digest is not encryption or a substitute for minimizing sensitive data.
5. Governance owns durable constrained execution authority records in PostgreSQL, bound to exact invocation and digest, applicable approval/delegation, current policy evidence and obligations, issuer provenance, intended Broker recipient, bounded validity and single-use state. Current policy evidence and mutable review applicability may be separately bound to authority rather than included in the base intent digest. No mandatory signed execution token, custom JWT issuer or separate signing-key infrastructure. Workload access tokens remain Keycloak-issued authentication credentials, not execution authority.
6. Apply bounded single-use execution authority to both approval-required and no-review permitted operations. An ALLOW or applicable approval only enables authority establishment, never direct privileged dispatch. Preserve mandatory current identity, delegation, trust, permission, policy, risk and obligation checks under Domains 06–07, including direct applicable Broker policy evaluation with trusted inputs. No reusable positive invocation decision cache or positive introspection cache for security-critical checks.
7. Use short-lived authority with effective admission expiry no later than the earliest applicable authority, approval, delegation and other governing validity deadline. Earlier restrictive current-state changes can invalidate it before expiry. Use trusted time and enforce expiry in the admission path, not merely via background cleanup. Workload token renewal or reconnect cannot extend or recreate expired/consumed execution authority. Exact lifetimes and clock handling require implementation qualification.
8. Broker independently verifies exact intent binding, authenticated interface/caller provenance, intended recipient, current applicable authority, approval and mandatory obligations before protected dispatch. Governance authority owner exposes an authenticated conditional-consumption contract, restricted to authorized Broker callers. Broker does not mutate another component's private records as a substitute for legitimate contracts. Physical storage/transaction design and durable handoff remain Domain 10 and 08.03–08.04 decisions.
9. Enforce authoritative atomic single-use consumption with one successful claimant. Conditional admission must check available state, bound intent, applicable expiry, authoritative invalidation/revision ordering and required durable admission/evidence obligations. No check-then-dispatch race. Duplicate submission may return an existing execution reference to an authorized caller where appropriate but cannot create new admission. A consumed authorization never resets to available simply because processing failed.
10. Prevent approval replay through repeated issuance as well as replay of individual authority records. Maintain durable invocation/approval/admitted execution relationships so one reviewed intent cannot silently create multiple independent execution lifecycles. Replacement of expired unused authority and recovery of the same admitted lifecycle require safe rules under 08.04; no implicit reissuance or new protected admission through retries.
11. Coordinate restrictive policy activation, trust changes, delegation/approval invalidation and security-critical admission through defined authoritative ordering. A restrictive change committed before the defined admission boundary cannot be bypassed by stale evidence. Revision fencing, controlled activation gates and conditional transitions are candidate mechanisms; exact implementation belongs to 08.03–08.04 and 10.03. Do not claim atomicity across Keycloak, OPA, PostgreSQL, Vault or external MCP effects. Document external propagation/observation limits and already-admitted behavior.
12. Preserve distinct authority, admission, dispatch and outcome semantics. Consumption proves only a claimed single-use authorization, not actual external dispatch or effect. Missing required dependencies or durable evidence blocks affected progression; no unsafe direct fallback. Unknown external outcome cannot trigger blind non-idempotent retry or fabricated success. Maintain the scope of applicable authority and credential/evidence checks before dispatch; exact ordering remains 08.03.
13. Preserve minimized durable correlation of intent, policy/contract revisions, review, authority, admission and execution evidence. Never log raw tokens, secrets or unnecessary payloads. Supported restarts must not make consumed authority reusable; restoration of older state must not resurrect authorization (10.04). Authorized lifecycle access remains distinct from execution permission.

### Identity and binding model

| Reference | Meaning |
|---|---|
| Invocation ID | Stable independently governed operation |
| Policy decision reference | Applicable evaluation evidence |
| Approval ID | Applicable review lifecycle and historical decision |
| Delegation ID | Applicable bounded delegated authority |
| Authority ID | Constrained execution authority record |
| Execution ID | Associated execution lifecycle |
| Attempt ID | Individual dispatch attempt |
| MCP request / task and trace IDs | Protocol, lifecycle and diagnostic correlation, not authority |

```mermaid
flowchart TD
    I[Immutable validated intent] --> C[Versioned canonical JSON]
    C --> H[SHA-256 digest]
    H --> R[Applicable bound review]
    H --> A[Authoritative execution authority]
    R --> A
    A --> B[Independent Broker verification]
    B --> V[Current policy identity trust and obligations]
    V --> S[Authoritative atomic consumption]
    S --> E[Associated execution lifecycle]
```

Illustrative intent (not final DTO):

```json
{
  "intentVersion": 1,
  "invocationId": "inv-7841",
  "operation": {
    "toolId": "operations.restart_workload",
    "toolContractRevision": "rev-3",
    "targetId": "staging/payment-service",
    "arguments": { "gracePeriodSeconds": 10 }
  },
  "initiatingAuthority": {
    "requesterSubject": "issuer-qualified-subject",
    "agentId": "demo-agent",
    "clientId": "demo-mcp-client",
    "delegationId": "delegation-101"
  },
  "constraints": { "environment": "staging" }
}
```

This example is abbreviated; the accepted semantic binding also includes applicable trusted mapping and delegated restrictions. It does not define final serialization or claim a hash value. Equivalent supported JSON representations must produce identical canonical bytes; changed material fields must not match the authoritative digest.

`intentDigest = SHA256(Canonicalize(validatedImmutableIntent))`

Illustrative authority record (not a JWT or bearer credential):

```json
{
  "authorityId": "auth-401",
  "invocationId": "inv-7841",
  "intentDigest": "sha256:<canonical-digest>",
  "issuer": "governance-service",
  "intendedRecipient": "execution-broker",
  "approvalId": "approval-201",
  "policyRevision": "policy-rev-12",
  "delegationId": "delegation-101",
  "issuedAt": "2026-11-27T09:00:00Z",
  "expiresAt": "2026-11-27T09:01:00Z",
  "usageLimit": 1,
  "state": "Available"
}
```

Issuer/recipient fields require trusted provenance; the 60-second lifetime is illustrative only. Approval reference is applicable only when required. Effective admission deadline is the minimum of applicable authority, approval, delegation and other governing validity limits; current invalidation may block earlier.

### Authority lifecycle and atomic admission

```mermaid
stateDiagram-v2
    [*] --> Available: Establish constrained authority
    Available --> Consumed: Atomic admission
    Available --> Expired: Validity elapsed
    Available --> Invalidated: Applicable authority revoked
    Consumed --> [*]
    Expired --> [*]
    Invalidated --> [*]
```

| Logical state | Meaning |
|---|---|
| Available | Potentially usable subject to all current requirements |
| Consumed | Single-use admission claimed; no new admission from this record |
| Expired | Applicable validity elapsed |
| Invalidated | Security-relevant conditions preclude new admission |

State labels are illustrative. No consumed-to-available transition is permitted. An authority can be consumed while external outcome remains unknown.

```mermaid
sequenceDiagram
    participant B as Broker
    participant O as OPA
    participant G as Governance
    participant D as Authoritative state
    B->>G: Resolve bound intent and authority
    G-->>B: Authoritative binding and state
    B->>O: Applicable current policy verification
    O-->>B: Current decision and obligations
    B->>G: Authorized conditional consumption
    G->>D: Validate current conditions and atomically admit
    D-->>G: Single winner or rejection
    G-->>B: Admission outcome and associated reference
    Note over B,G: Required identity, evidence and other checks also apply
```

Illustrative conditional update only; not executable final admission logic:

```sql
UPDATE execution_authorities
SET state = 'Consumed',
    consumed_at = CURRENT_TIMESTAMP,
    execution_id = :execution_id
WHERE authority_id = :authority_id
  AND state = 'Available'
  AND intent_digest = :verified_digest
  AND expires_at > CURRENT_TIMESTAMP
RETURNING authority_id;
```

The example omits recipient/caller checks, current authoritative invalidation and revision conditions, durable execution handoff and mandatory evidence. It is not sufficient by itself. Transaction time semantics and concurrency must be qualified under 10.03; a stale timestamp or precheck cannot establish valid admission. Do not hold a distributed transaction across an external MCP effect as an assumed solution.

### Restrictive change race

```mermaid
sequenceDiagram
    participant B as Broker
    participant O as OPA
    participant G as Governance
    participant D as Authoritative state
    B->>O: Evaluate current request
    O-->>B: Applicable permission
    G->>D: Commit restrictive invalidation
    B->>G: Attempt conditional admission
    G->>D: Check authoritative state and ordering
    D-->>G: Authority invalidated
    G-->>B: Admission rejected
```

This illustrates the ordering guarantee, not a finalized cross-service transaction. Test both admission/invalidation orderings. Current external identity changes have observation/propagation limits; no instantaneous cross-system revocation claim is made.

## Rationale and consequences

B provides explicit cross-component integrity and durable replay prevention with existing infrastructure. A is viable but offers less explicit canonical binding. C/D add portable signed artifact evidence at the cost of key provisioning, rotation, signing permissions, token validation and additional dependencies, without removing online current-state checks. B best fits the bounded local product and accepted independent Broker enforcement.

**Benefits:** explicit request/approval/authority binding, no second token issuer, durable single-winner admission, clear separation of authentication and authorization, focused security testing and no additional runtime service.

**Costs / risks:** canonicalization divergence, ambiguous data, authoritative state or owner outage, stale revision evidence, repeated issuance, consumption/handoff interruption, recovery from older state, external-effect uncertainty.

**Mitigations:** qualified versioned canonical profile, authoritative binding rather than caller digest, authenticated owner contracts, independent current Broker checks, atomic transitions and ordering, durable responsibility/evidence, safe recovery rules and deterministic fault/adversarial tests. Single-use authority is not exactly-once external execution.

| ADR | Consequence |
|---|---|
| 02.02, 02.04–02.05 | Independent verification, layered identity, authoritative state and fail-safe ordering. |
| 03.03–03.05 | Explicit authority module, typed validation, atomic transitions and bounded processing. |
| 04.03–04.05 | Trusted registry, mapping, revision, target and exact arguments bind intent. |
| 04.07–04.08 | Task/MRTR references cannot transfer or recreate authority. |
| 06.02–06.04 | Separate workload authentication, delegated permission and constrained execution authority. |
| 07.03–07.05 | Current policy/trust/risk/obligations; restrictive activation/admission coordination. |
| 08.01 | Shared bound intent and applicable review validity. |
| 08.03 | Broker verification, controlled admission, credentials and protected dispatch. |
| 08.04 | Idempotency, concurrency, retries, replacement and recovery. |
| 08.05 | Approval-authority-execution-evidence relationship and terminal outcomes. |
| 09.01–09.02 | Broker credential scope cannot exceed admitted intent. |
| 10.01–10.03 | Ownership, unique admission, durable handoff, transactions and invalidation ordering. |
| 10.04 | Restoration must not resurrect consumed authority. |
| 11.02–11.03 | Protect internal interfaces and prevent alternative privileged paths. |
| 12.04 | Correlated minimized evidence. |
| 13.02–13.05 | Canonicalization, tampering, replay, races and fault tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-08.02-01 | Equivalent supported JSON representations | Same canonical representation and digest. |
| V-08.02-02 | Changed tool arguments | Intent verification fails. |
| V-08.02-03 | Changed target or trusted route | Intent verification fails. |
| V-08.02-04 | Changed requester, agent or delegation | Authority cannot transfer. |
| V-08.02-05 | Modified caller-supplied digest | Cannot override authoritative binding. |
| V-08.02-06 | Ambiguous or unsupported canonical input | Rejected safely. |
| V-08.02-07 | Expired authority | No new admission. |
| V-08.02-08 | Unintended recipient | Rejected. |
| V-08.02-09 | Unauthorized workload attempts consumption | Rejected. |
| V-08.02-10 | Replay of consumed authority | No additional execution admission. |
| V-08.02-11 | Concurrent consumption attempts | At most one authoritative admission. |
| V-08.02-12 | Repeated issuance from same approved invocation | No unintended independent execution lifecycles. |
| V-08.02-13 | Delegation revoked before admission | Block new admission. |
| V-08.02-14 | Restrictive policy or registry change | Stale evidence cannot authorize new admission after authoritative invalidation; verify both orderings. |
| V-08.02-15 | PostgreSQL or required verification dependency unavailable | No unsafe fallback. |
| V-08.02-16 | Broker restarts after consumption | Authority does not become reusable. |
| V-08.02-17 | Crash after possible external effect | No fabricated success or automatic unsafe replay. |
| V-08.02-18 | Missing mandatory durable evidence | No privileged progression. |
| V-08.02-19 | Operation not requiring approval | Independently verified, bounded single-use authority still required. |
| V-08.02-20 | Unsupported intent-binding contract version | Fail safely. |

---

# 3. Combined architecture and integration

```mermaid
flowchart TD
    U[Human requester] --> A[Demo agent]
    L[Host Ollama - Gemma 4 E4B] <--> A
    A -->|MCP| G[MCP Gateway]
    G -->|Authenticated HTTP JSON| I
    subgraph GOV[Governance Service]
        I[Immutable intent] --> P[Policy and risk]
        R[Revisioned registry] --> P
        P -->|Review required| H[Approval module]
        P -->|Allow| E[Authority module]
        H -->|Applicable review| E
    end
    HR[Eligible human reviewer] --> H
    HR --> K[Keycloak]
    P <--> O[OPA]
    H <--> O
    I --> DB[(PostgreSQL)]
    H --> DB
    E --> DB
    subgraph BR[Secure Execution Broker]
        V[Independent verification] --> C[Controlled admission]
        C --> X[Protected MCP client]
    end
    E -->|Constrained authority reference| V
    V --> O
    V --> K
    V --> E
    C -->|Conditional consumption| E
    X -->|Scoped credentials| VA[Vault]
    X --> M[Protected MCP workloads]
```

Logical view only. Exact network edges, current identity integration, ordering of credential acquisition, durable handoff, evidence and dispatch remain with their owning ADRs. Allow paths bypass review only when no mandatory review obligation applies; they never bypass authority verification.

### 3.1 Separate lifecycles

| Lifecycle | Question | Owner |
|---|---|---|
| Approval | Was eligible review established and does it remain applicable? | 08.01 / Governance |
| Authority | Can new protected admission occur, and has it been consumed? | 08.02 / Governance and independent Broker enforcement |
| Execution | What actually happened, and what evidence supports the outcome? | 08.03–08.05 / owning lifecycle modules |

An approved review, consumed authority and unknown external outcome may coexist. Consumption is not success. No automatic cancellation, reversal or replay follows from an external timeout or later invalidation.

### 3.2 Local operations and evidence

| Component | Incremental responsibility |
|---|---|
| Governance | Review and authority modules, immutable intent, authorized review/consumption contracts |
| Broker | Independent binding/current verification and controlled admission |
| PostgreSQL | Durable records, authoritative transitions and required evidence/handoff obligations |
| OPA | Contextual reviewer and dispatch obligations |
| Keycloak | Reviewer identities, scoped workload/interface access, current identity evidence |
| Vault | Existing scoped downstream credentials; no additional signing capability required |
| Gateway/agent | Authorized lifecycle mapping, pending review and accurate outcome presentation |
| Observability | Separate review waiting, expiry, rejection, invalidation, authority verification/consumption and execution measurements |

Additional required runtime services: **0**. Existing three core backend deployment boundaries remain unchanged. No workflow engine, broker messaging service, distributed replay cache or custom token issuer required. Measure incremental overhead under calibrated local conditions; no numeric SLO or HA promise.

### 3.3 Traceability and validation allocation

| Product use case | Batch evidence |
|---|---|
| UC-02/03 | Independently verified exact constrained authority; invalid requests blocked |
| UC-04/05 | Durable distinct-human review, binding, expiration, invalidation and replay prevention |
| UC-06 | Concurrent admission safety, restart durability and uncertain outcomes |
| UC-07 | Authorized interfaces and no direct privileged fallback; Domain 11 containment tests remain required |
| UC-08 | Correlated minimized review, authority and execution evidence |

The batch preserves all 34 validation requirements from the evaluation (14 for 08.01 and 20 for 08.02). Suggested allocation: xUnit for state transitions, binding/canonicalization and typed outcomes; native OPA tests for reviewer and obligation rules; Testcontainers for real PostgreSQL/OPA/Keycloak integration, concurrent consumption and current-state changes; deterministic MCP client/Python runner for bypass, tampering, replay, restart and interrupted execution. Domain 13 owns exact suite allocation, fixtures, frequency and reporting. Real agent demonstrations supplement, not replace, independent tests. No test has been executed by this ADR.

# 4. Explicit non-decisions and qualification obligations

| Open concern | Owning ADR |
|---|---|
| Broker orchestration, credential/evidence ordering and protected dispatch | 08.03 |
| Work claiming, idempotency, retry, cancellation, recovery and safe replacement of expired unused authority | 08.04, coordinated with 08.02 |
| Final execution lifecycle and results/evidence binding | 08.05 |
| Vault authentication, scopes, leases and rotation | 09.01–09.02 |
| Physical PostgreSQL schemas, data-access libraries and record design | 10.01–10.02 |
| Exact transaction isolation, fencing, locking, durable handoff and authoritative admission ordering | 10.03, coordinated with 08.03–08.04 |
| Retention, backup, restoration and replay-safe recovery | 10.04 |
| Compose networks, TLS, interfaces and runtime hardening | Domain 11 |
| Audit schema, integrity, retention and telemetry implementation | Domain 12 |
| Executable tests, performance benchmarks and calibrated thresholds | Domain 13 / 01.05 |

Implementation qualification still required: exact canonicalization profile and library/conformance vectors; numeric lifetimes and clock semantics; concrete review/authority API and state serialization; current external identity observation/propagation limits; cross-component invalidation/admission ordering; crash-safe durable admission handoff. These are unresolved mechanisms, not accepted claims of correctness. No external specification verification or implementation testing was performed during consolidation. RFC 8785 is retained as the accepted evaluation's canonicalization reference (https://www.rfc-editor.org/rfc/rfc8785), not a claim of an already qualified implementation.

# 5. Decision register and project progress

| Slice | Status | Accepted option |
|---|---|---|
| 08.01 | Accepted | B — Policy-Driven Durable Approval State Machine with Contextual Reviewer Authorization |
| 08.02 | Accepted | B — Canonical Request Digest with Stateful Single-Use Execution Authorization |
| 08.03 | Open | Not selected |
| 08.04 | Open | Not selected |
| 08.05 | Open | Not selected |

Domains 01–07 remain complete. Domain 08 is partially accepted (2 of 5 slices). Overall progress: **40 of 63 slices accepted (63.5%); 23 remain open**. Acceptance establishes architectural obligations, not implementation completion. Further changes to accepted scope or guarantees require explicit decision-owner change control.


---

# Part II — Accepted batch ADR-08.03–08.05

> **Status:** Accepted — project owner explicitly selected B/B/B without architectural modifications.
> **Decision date:** 2026-11-27
> **Decision owner:** Project owner
> **Foundation:** ADR-000 High-Level ADR v2 and all accepted predecessors in Part I.
> **Implementation status:** Architecture accepted; implementation and qualification outstanding.

## 0. Compatibility and decision discipline

The owner requested one complete Domain 08 Markdown record with the preceding batch copied verbatim. Part I is unchanged; this batch resolves its historical open decisions without superseding its accepted guarantees. The three new slices retain independent decision identities. The fixed stack remains .NET 10 / ASP.NET Core, official MCP C# SDK 2.x, Microsoft Agent Framework, host-native Ollama with Gemma 4 E4B, Keycloak, OPA plus application policies, PostgreSQL, Vault, Docker Compose, OpenTelemetry, Jaeger, Prometheus, Grafana, Serilog, structured audit storage, xUnit, Testcontainers and Python scenario runner. All runtime workloads other than Ollama remain containerized. No additional runtime service is required. All INV-01–INV-14, UC-01–UC-08, FR-01–FR-15 and SEC-01–SEC-14 remain binding. No claim of host-compromise containment, host-level HA or measured performance is introduced.

| Predecessor | Binding consequence |
|---|---|
| 01.01–01.05 | Bounded product, distinct actors, risk-driven requirements, reproducible local operations and hard security/protocol gates; numeric budgets provisional. |
| 02.01–02.05 | Three distinct backend deployments, independent Broker enforcement, authenticated versioned HTTP/JSON, layered identity, immutable intent and authoritative fail-safe transitions. |
| 03.01–03.05 | Responsibility-aligned modules, SDK-aware pipeline, explicit contracts, hybrid command-driven durable processing and bounded risk-aware resilience. |
| 04.01–04.05 | Governed virtual Gateway, bounded version compatibility, curated registry, bounded resources, trusted mapping and effect/result/disclosure separation. |
| 04.06–04.08 | Stateless Streamable HTTP, bounded modern Tasks and non-sensitive pre-execution MRTR; clarification is not approval. |
| 05.01–05.06 | Single bounded agent, native Ollama adapter, governed catalog, context-scoped memory, deterministic controller and independent security evaluation. |
| 06.01–06.04 | Normalized principals, distinct Keycloak workload authentication, authoritative bounded delegation and applicable current identity checks. |
| 07.01–07.05 | Hybrid RBAC/ABAC, centralized OPA with distributed PEPs, controlled policy activation, revisioned trust/quarantine and contextual mandatory obligations; no reusable positive invocation decision cache. |
| 08.01 | Durable request-bound review, distinct eligible human reviewer, current applicability and bounded validity. |
| 08.02 | Canonical versioned intent and SHA-256 binding, authoritative stateful single-use authority, Governance-owned authenticated conditional consumption and independent Broker verification. |

The complete predecessor filenames and detailed invariant register in Part I remain applicable. No accepted predecessor is silently rewritten. Examples, state labels, diagrams and logical module names below are explanatory, not independently accepted physical schemas, wire formats or SDK APIs. Comparisons are qualitative, not benchmarks.

---

# ADR-08.03 — Secure Execution Broker Architecture, Request Dispatch & Target Invocation

**Status:** Accepted  
**Selected:** B — Modular Secure Execution Pipeline with Hybrid Immediate and Durable Dispatch  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 02–13

## Context and problem

Broker is the privileged runtime boundary with scoped access to protected MCP workloads. Authentication alone does not authorize a generic forwarding interface: arbitrary endpoint, tool, resource or credential selection risks confused-deputy behavior. Immediate and deferred execution must satisfy equivalent applicable controls. Governance owns authority consumption while Broker owns execution, creating a cross-service handoff that must survive ambiguous acknowledgments and crashes. Durable processing cannot depend on an agent or open connection.

## Alternatives considered

| Option | Design | Security / reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Direct synchronous secure Broker | Inline request processing with supplementary durable handling where required | Can satisfy invariants; greater HTTP lifecycle coupling and risk of divergent immediate/deferred paths | Low–moderate; potentially lowest immediate latency | Low overhead; very good local fit, less natural deferred handling |
| **B — Modular hybrid secure pipeline (accepted)** | Shared controlled pipeline for bounded immediate processing and native hosted durable workers | Common independent enforcement, recoverable handoff and explicit dispatch gate | Moderate; bounded scheduling and persistence overhead | Low–moderate; excellent Compose fit, no additional service |
| C — Uniform durable job-based Broker | Every execution scheduled through PostgreSQL-backed workers | Uniform durable handling; queued authority freshness and work-claim risks | Medium–high; extra scheduling latency for short tools | Moderate; good local fit, exclusive job model would require review of 03.04 |

All options must preserve independent verification, durable responsibility, exact intent and mandatory pre-effect evidence. A purely connection-dependent implementation is not compliant.

## Accepted decision

1. Preserve the independent security-oriented Broker deployment and authenticated internal HTTP/JSON contracts. Broker owns execution preparation, lifecycle progression, dispatch, attempts and observed outcomes. Governance remains the authority owner. No direct Gateway/agent privileged route or generic arbitrary forwarding API is permitted.
2. Implement one applicable controlled execution pipeline shared by bounded immediate execution and deferred PostgreSQL-backed processing using native .NET hosted workers where needed. Scheduling differences do not weaken security checks. Use explicit module contracts and selective abstractions consistent with Domain 03.
3. Independently authenticate and authorize the submitting workload; resolve authoritative intent and authority through authorized contracts; verify versioned canonical binding, recipient, invocation identity and applicable principal/delegation/review references. A caller assertion or reference is not authority.
4. Independently establish current applicable identity, delegation, tool trust, policy, risk and mandatory obligations, including applicable direct evaluation against the shared OPA PDP. Reject unsupported or unestablished conditions. No reusable positive invocation decision caching or privileged fallback.
5. Resolve actual protected endpoint, upstream tool, resource, contract revision, transformations and credential scope from trusted approved mapping and bound intent. Reject arbitrary caller-specified routes, secret paths, credentials or unapproved transformations. Required defaults and security-relevant transformations must remain covered by the immutable binding.
6. Bound processing capacity before privileged work; establish durable execution identity and preparation before the ambiguous authority-consumption handoff. Acquire appropriately scoped Broker-only credentials after independent eligibility checks and near actual execution; avoid retaining credentials in queues. Recheck applicable validity after delays, including credential acquisition. Domain 09 owns credential mechanisms.
7. Consume authority using the accepted Governance-owned authenticated conditional-consumption interface, binding the single successful admission to the stable execution identity. Governance atomically records consumption and admission association. Broker durably establishes its own execution responsibility before protected dispatch. No cross-component private-state mutation in lieu of authorized contracts.
8. Make admission handoff recoverable and idempotent for the same exact execution identity and bound intent. Ambiguous acknowledgment must be resolved through the authoritative admission association; it does not authorize dispatch or fresh issuance. Competing execution identities cannot claim the same authority. Durable preparation and recoverable correlation must survive supported restarts. No distributed two-phase commit is mandated.
9. Require a final controlled dispatch gate covering applicable freshness, validity, cancellation, current work/attempt ownership, credential scope, authoritative admission and mandatory durable pre-effect evidence. Coordinate restrictive invalidation and dispatch ordering at defined authoritative boundaries; stale evidence cannot establish prohibited new progression. No claim of atomicity across external services or network effects. Domain 08.04 specifies dispatch commitment and Domain 10.03 implements coordination.
10. Use only Broker-owned official MCP SDK client integration for protected invocation, with approved independent upstream protocol profiles, bounded transport/client lifecycle, independent protocol identifiers, safe context-isolated connection reuse and bounded response handling. No unsupported callback relay, arbitrary target access or automatic credential transfer. Scoped metadata acquisition is a distinct authorized path, not execution entitlement.
11. Persist and expose observed outcomes through authorized owner contracts; maintain effect/result/delivery distinction and current disclosure controls under 08.05. A response loss, dependency fault or restart does not prove success, failure or absence of effect.
12. No additional Broker deployment, workflow engine, messaging system or generic privileged invocation adapter is required. Exact APIs, SDK hooks, class/assembly layout, connection pooling and physical persistence remain implementation qualification or later ADR work.

### Logical Broker pipeline

```mermaid
flowchart TD
    G[Governance] --> API[Authenticated Broker interface]
    API --> C[Execution coordinator and durable preparation]
    C --> I[Bounded immediate processing]
    C --> W[Durable hosted processing]
    I --> V[Shared independent verification]
    W --> V
    V --> R[Trusted target and credential scope]
    R --> K[Scoped credential acquisition]
    K --> A[Authoritative admission coordination]
    A <--> G
    A --> D[Current dispatch gate and durable commitment]
    D --> M[Broker-owned MCP client]
    M --> T[Enrolled protected MCP server]
    T --> O[Effect and result processing]
    O --> S[Durable outcome and evidence]
```

Logical order; final freshness and evidence checks apply after delays. Credential implementation is not selected by this diagram. The gate is mandatory on every protected path.

### Recoverable admission handoff

```mermaid
sequenceDiagram
    participant B as Broker
    participant BS as Broker durable state
    participant G as Governance authority owner
    participant GS as Governance durable state
    B->>BS: Persist stable execution preparation
    B->>G: Conditional consumption for exact execution ID
    G->>GS: Atomically consume and bind admission
    GS-->>G: Committed
    G--xB: Acknowledgment lost
    B->>G: Resolve same authoritative association
    G-->>B: Existing admission for same execution ID
    B->>BS: Reconcile durable responsibility
    Note over B,BS: Recheck applicable dispatch conditions
```

A lost acknowledgment does not establish failure. The same bound handoff may be retried/resolved without creating another admission. An association belonging to another execution is not transferable. A confirmed admission still does not prove external dispatch. Exact transaction boundaries and storage ownership remain 10.01–10.03.

## Rationale and consequences

B directly implements accepted 02.01–02.05 and 03.04 with common independent security enforcement. It avoids fragmented inline/deferred logic and avoids mandating scheduling overhead for every short operation. Existing PostgreSQL and native .NET workers are sufficient architectural foundations for bounded V1.

**Benefits:** one controlled privilege path; consistent immediate/deferred security; durable handoff; trusted target resolution; focused boundary tests; bounded local footprint.

**Costs and risks:** additional coordination, stale checks during preparation, authority expiry under load, ambiguous handoff, unsafe client pooling, credential lifetime mismatches, recovery races and result-handling complexity.

**Mitigations:** stable identity and idempotent authoritative handoff; current admission/dispatch checks; context-isolated credentials and clients; bounded capacity; explicit uncertainty; deterministic negative and fault tests. No claim of distributed atomicity or elimination of external TOCTOU windows.

| Related ADR | Required consequence |
|---|---|
| 02.02–02.05 | Independent enforcement, authenticated contracts, layered identity and recoverable handoff. |
| 03.03–03.05 | Explicit module ownership and common bounded execution path. |
| 04.03–04.06 | Trusted mapping and qualified Broker-owned MCP clients. |
| 06.02–06.04 | Valid workload provenance and applicable current identity/delegation. |
| 07.02–07.05 | Applicable direct policy verification, trust and obligation checks. |
| 08.02 | Governance-owned conditional consumption; immutable intent binding. |
| 08.04–08.05 | Work ownership, dispatch commitment, safe recovery and evidence-based outcomes. |
| 09.01–09.02 | Scoped Broker-only credentials and controlled lifecycle. |
| 10.01–10.03 | Durable preparation, admission association and recoverable handoff. |
| 11.02–11.03 | Actual privilege, endpoint and network containment. |
| 12.01–12.04 | Verification, admission, dispatch and evidence correlation. |
| 13.02–13.05 | Immediate/deferred equivalence, bypass and fault tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-08.03-01 | Unauthenticated Broker submission | Rejected without protected effects. |
| V-08.03-02 | Authenticated but unauthorized workload | Rejected. |
| V-08.03-03 | Invalid or modified intent binding | No protected dispatch. |
| V-08.03-04 | Stale policy, delegation or approval | Current invalid operation blocked. |
| V-08.03-05 | Arbitrary endpoint substitution | Rejected. |
| V-08.03-06 | Arbitrary credential selection | Rejected. |
| V-08.03-07 | Disabled or quarantined tool mapping | No invalid new dispatch. |
| V-08.03-08 | Vault or applicable credential acquisition failure | No privileged fallback. |
| V-08.03-09 | Immediate versus deferred processing | Equivalent applicable mandatory security enforcement. |
| V-08.03-10 | Background worker attempts unauthorized dispatch | Rejected by common execution gate. |
| V-08.03-11 | Consumption acknowledgment lost | Resolve authoritative state without new admission. |
| V-08.03-12 | Broker restart during admission handoff | Existing execution safely recovered or resolved. |
| V-08.03-13 | Required pre-dispatch evidence unavailable | Protected dispatch blocked. |
| V-08.03-14 | Authority expires during preparation | No new admission based on stale validation. |
| V-08.03-15 | Cross-context MCP client or credential reuse | No unauthorized authority transfer. |
| V-08.03-16 | Unsupported upstream protocol behavior | Safe rejection without capability expansion. |
| V-08.03-17 | Direct alternative privileged route attempt | No successful bypass within documented threat model. |
| V-08.03-18 | Overload and exhausted processing capacity | Bounded admission or processing; no unsafe fallback. |

---

# ADR-08.04 — Execution Concurrency, Idempotency, Retries, Cancellation & Failure Recovery

**Status:** Accepted  
**Selected:** B — Risk-Aware Durable Execution with Operation-Specific Idempotency and Recovery  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 02–13

## Context and problem

A valid authorized mutation may still be duplicated when acknowledgments are lost, workers race, leases expire or a client retries. Authority consumption is not exactly-once external execution. A timeout after a target mutation cannot establish absence of effect. Cancellation, client disconnect, timeout and host shutdown have distinct meanings. Recovery must preserve authority and attempt history without inventing a new operation or bypassing current restrictions.

## Alternatives considered

| Option | Design | Security / reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Conservative single-attempt execution | One protected attempt per admission; bounded internal retries and manual investigation | Strong conservative replay resistance; limited transient recovery | Low–moderate; predictable processing | Low initial overhead, greater manual work; excellent local fit |
| **B — Risk-aware durable execution (accepted)** | Layered capacity, durable ownership, qualified operation-specific retries, cancellation and evidence-aware recovery | Strong single-use admission and selective safe recovery; explicit uncertain effects | Moderate; bounded persistence and coordination | Moderate; excellent local fit using existing services |
| C — Uniform target-side idempotency | Require all protected mutations to expose qualified deduplication and reconciliation | Better recovery where contract genuinely supports it; target atomicity remains difficult | High; additional target persistence and lookup overhead | Medium–high target maintenance; feasible but restrictive |
| D — Distributed workflow and compensation | General durable multi-step workflows with independently authorized compensation | More partial-failure and authority paths; useful for broader workflows | Very high; extra orchestration overhead | High; disproportionate for bounded V1 |

A–D require the same mandatory security guarantees. Target-side idempotency is useful selectively under B, not a universal condition. Compensation is not implicitly authorized by original approval.

## Accepted decision

1. Enforce bounded admission, active Broker processing and per-upstream capacity; selectively coordinate conflicting operations by trusted resource scope when approved effect contracts require it. Bound waiting/backlog and processing budgets. Process-local primitives may manage capacity but cannot establish durable transition correctness. No distributed lock service is required.
2. Use authoritative durable conditional transitions for work claims, admission, cancellation and dispatch-attempt ownership. Associate ownership with a generation/revision and bounded lifetime where applicable. Reject stale transitions; recover claims only according to the durable execution phase. Exact physical work-claim, isolation, lease and fencing algorithms remain 10.03.
3. Distinguish submission deduplication, single-use authority consumption, attempt ownership and target-side idempotency. Stable durable submission identity is scoped to applicable initiating context and immutable intent. Same reference and same bound intent resolves the existing authorized lifecycle; changed intent conflicts; unrelated principals gain neither authority nor disclosure. Identical arguments may legitimately belong to a new independently governed invocation. Neither digest nor protocol/model request ID alone is a universal business idempotency key.
4. Preserve one admitted execution association per invocation under accepted 08.02 guarantees. Every eligible protected attempt is individually attributable to that execution. No reset of consumed authority, no minting fresh authority to evade a consumed admission, and no automatic creation of new logical operations to recover an old one.
5. Classify retry safety using approved, qualified effect contracts independently of policy risk tiers. Verified read-only and verified repeat-safe/deduplicated operations may permit bounded retries; non-idempotent and unknown/unqualified operations must not be blindly retried after possible dispatch. Untrusted MCP annotations do not establish effect or retry safety.
6. Permit downstream idempotency keys only for explicitly qualified target contracts. Bind stable key to the logical operation, not attempt; reuse it only for the same bound intent and within verified deduplication scope and retention. Target-side durable deduplication must actually prevent unintended repeated effects across supported failures; mere key receipt or a ledger alone is insufficient. No universal MCP header or key convention is assumed.
7. Separate safe internal lookups, token/credential acquisition and idempotent admission-resolution retries from protected effect retries. Use bounded attempt budgets, bounded exponential backoff with jitter where appropriate, overall deadlines, current applicable verification and durable attempt attribution. Prevent hidden transport/SDK/HTTP resilience retries from bypassing the coordinator. Numeric budgets remain qualification/calibration work.
8. Require a durable dispatch commitment before external transmission for each eligible attempt, atomically enforcing applicable ownership, cancellation, authoritative security conditions and required pre-effect evidence at the defined boundary. Commitment proves permission to begin an attempt, not transmission or target effect. Do not hold a database transaction across a network effect as an assumed atomicity solution.
9. Treat a crash after commitment and before reliable outcome as potentially externally effective unless reliable no-dispatch/no-effect evidence establishes otherwise. Lease expiry or local fencing does not stop a previously dispatched external request. Do not allow a recovered worker to repeat an ambiguous non-idempotent attempt just because the original worker disappeared. Qualified repeat-safe continuation must still prevent impermissible extra effects and satisfy current authority.
10. Replace expired unused authority only through explicit authoritative reissuance for unchanged intent, after confirming it was never consumed, no admission exists, and current identity, delegation, policy, trust and review conditions hold. Atomically prevent competing usable authorities/multiple admissions. Old authority remains expired; replacement has a new identity. Expired or inapplicable approval is not silently renewed. Invalidated authority cannot support progression.
11. Admission grants no indefinite right to initiate effects. First dispatch and any additional protected attempt require applicable current permission, validity/deadline, ownership, credential and obligation checks. Continued attempts must be explicitly covered within the same admitted lifecycle; consumed authority is not re-consumed. Stop progression if continued authority cannot be established. Already dispatched effects are not automatically stopped or rolled back by expiry or revocation.
12. Use independently authenticated and authorized business cancellation with authoritative ordering against admission and dispatch commitment. If cancellation wins before those respective boundaries, prevent corresponding new progression. After possible dispatch, record cancellation requested and use cooperative upstream interruption only where supported and appropriate; classify actual effects or uncertainty. A cancellation acknowledgment is not proof of no effect or rollback. Repeated authorized terminal cancellation/status access does not cause new execution.
13. Distinguish HTTP disconnect, business cancellation, processing deadline and host shutdown. Connection closure alone does not cancel committed durable work or trigger replay. Use bounded cooperative shutdown and safe recovery. Do not silently abandon authoritative responsibilities.
14. Use native hosted recovery in the owning Governance/Broker applications where required. Resolve ambiguous admission against its authoritative association; recover the same pre-commitment lifecycle when permitted; reconcile possible external effects through separately authorized qualified evidence paths; recover persisted outcomes and interrupted result processing without re-executing mutations. Unresolved outcomes remain explicit. No generalized compensation engine or unconditional retry is introduced.
15. Apply path-specific dependency gating. Missing required authority, current identity/policy, credentials or pre-effect persistence blocks affected progression. Post-effect persistence failure requires safe recovery or explicit uncertainty. Telemetry failure may degrade independently only when mandatory evidence remains satisfied. No privileged fallback.

### Concurrency and idempotency boundaries

| Layer | Purpose | Candidate mechanism (not final implementation) |
|---|---|---|
| Request admission | Bound submissions and status traffic | ASP.NET Core admission controls |
| Execution capacity | Limit active work | Bounded asynchronous limiter or worker capacity |
| Upstream capacity | Protect individual enrolled servers | Partitioned limits |
| Resource coordination | Prevent unsafe overlapping effects | Selective trusted resource-scoped serialization |
| Durable correctness | Prevent competing state/attempt transitions | PostgreSQL conditional claims and transitions |

| Guarantee | Does not imply |
|---|---|
| Submission deduplication | External effect occurs only once |
| Single-use consumption | Safe upstream retry |
| Durable attempt ownership | External server fences stale workers |
| Qualified target-side idempotency | General authority or unlimited retry window |

### Retry eligibility

| Scenario | Required treatment |
|---|---|
| Transient authoritative lookup, token acquisition, OPA or Vault acquisition | Bounded internal retry may be eligible; no substituted allow or privileged fallback. |
| Lost admission acknowledgment | Resolve/retry same idempotent admission interaction. |
| Proven pre-dispatch failure | Recover same lifecycle if current continuation is permitted. |
| Verified read-only timeout | Bounded retry may be eligible after current checks. |
| Qualified downstream deduplication | Conditional retry with same logical key, valid window and current permission. |
| Non-idempotent timeout or unknown safety | No blind retry after possible dispatch. |
| Malformed result | Do not infer no effect. |
| Denial, revocation, expiry, cancellation or budget exhaustion | No prohibited additional dispatch or renewal-based bypass. |

### Processing and recovery flow

```mermaid
flowchart TD
    A[Durably associated execution] --> C[Bounded authoritative work claim]
    C --> V[Independent current verification]
    V --> G[Admission or permitted continuation]
    G --> D[Durable dispatch commitment]
    D --> M[Protected MCP attempt]
    M --> O{Evidence-based outcome}
    O -->|Confirmed resolved| T[Close execution]
    O -->|Qualified safe retry| R[Bounded additional attempt]
    R --> C
    O -->|Possible effect and uncertainty| Q[Authorized reconciliation]
    Q -->|Sufficient evidence| T
    Q -->|Insufficient evidence| U[Unknown outcome and no blind replay]
```

### Stale ownership and cancellation races

```mermaid
sequenceDiagram
    participant A as Worker A
    participant D as Authoritative execution state
    participant B as Worker B
    A->>D: Claim generation 1
    Note over A: Stalls before dispatch commitment
    B->>D: Eligible recovery claim generation 2
    A->>D: Attempt stale dispatch commitment
    D-->>A: Rejected
    B->>D: Current checks and eligible commitment
```

This illustrates a recoverable pre-commitment case. A local generation check cannot fence a remote target without a qualified target contract. Once an attempt may have been transmitted, ownership transfer does not prove absence of effects.

```mermaid
flowchart TD
    C[Authorized cancellation] --> A{Authoritative phase and ordering}
    A -->|Before admission wins| N[Prevent admission]
    A -->|Before dispatch commitment wins| P[Prevent protected attempt]
    A -->|Commitment already crossed| R[Record cancellation requested]
    R --> I[Cooperative interruption if supported]
    I --> E[Classify actual effects or uncertainty]
    A -->|Terminal| T[Existing authorized outcome]
```

| Durable crash boundary | Recovery treatment |
|---|---|
| Before admission established | Resolve consumption association; do not assume failure or success. |
| Admitted, before dispatch commitment | Recover same lifecycle only after applicable verification. |
| After commitment, before send | Conservatively uncertain on restart unless reliable no-dispatch evidence exists. |
| After send, before durable outcome | Possible external effect; reconcile or retain uncertainty. |
| After durable outcome | Return existing authorized outcome, no new mutation. |
| During result processing | Resume eligible result processing, not the original mutation. |

Reconciliation requires a meaningful causal association with the original operation, e.g. a qualified operation receipt. A healthy target status alone is not proof that a particular restart occurred.

## Rationale and consequences

B preserves mandatory replay prevention while allowing useful resilience for qualified operations. It avoids universal target modification and generalized workflows. It separates durable local correctness from uncertain external effects, matching existing 02.05, 03.04–03.05, 04.05 and 08.02.

**Benefits:** bounded resource usage, safe duplicate admission handling, explicit cancellation ordering, selective retry/recovery, credible distributed systems evidence.

**Costs and risks:** work-claim races, lease expiry, hidden SDK retries, target deduplication gaps, stale continuation authority, contention and ambiguous dispatch windows. Selective resource coordination requires approved conflict semantics.

**Mitigations:** authoritative conditional transitions, dispatch commitment, conservative default retry classification, qualified target contracts, bounded budgets and deterministic concurrency/crash tests. Do not claim exactly-once external effects, automatic rollback or universal recoverability.

| Related ADR | Required consequence |
|---|---|
| 02.05, 03.04–03.05 | Authoritative transitions, bounded workers, path-specific failure and cancellation. |
| 04.03, 04.05, 04.07 | Approved effect/retry contracts and authorized Tasks projection/cancellation. |
| 05.05–05.06 | No agent blind resubmission or fabricated completion. |
| 06.03–06.04 | Applicable current authority during continued execution. |
| 07.04–07.05 | Trusted effect contracts and mandatory current obligations. |
| 08.01–08.03 | Approval applicability, safe replacement, common pipeline and recoverable handoff. |
| 08.05 | Effect classification, attempt evidence and terminal closure. |
| 09.02 | Scoped credentials during eligible continuation. |
| 10.01–10.04 | Durable claims, uniqueness, transaction coordination and replay-safe restoration. |
| 12.02–12.04 | Backlog, attempts, cancellation, recovery and uncertainty evidence. |
| 13.02–13.05 | Deterministic concurrency, race, crash and replay tests. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-08.04-01 | Concurrent identical submissions | No unintended duplicate lifecycle. |
| V-08.04-02 | Same deduplication reference with changed intent | Conflict or safe rejection. |
| V-08.04-03 | Cross-principal submission-reference reuse | No authority transfer or disclosure. |
| V-08.04-04 | Concurrent single-use admission | At most one successful admission. |
| V-08.04-05 | Competing workers claim same execution | Authoritative exclusive applicable ownership. |
| V-08.04-06 | Stale worker attempts dispatch | Stale transition rejected. |
| V-08.04-07 | Global or per-upstream capacity exhausted | Bounded processing; no uncontrolled backlog. |
| V-08.04-08 | Conflicting resource mutations | Required resource coordination enforced. |
| V-08.04-09 | Verified transient pre-dispatch failure | Eligible bounded recovery without duplicate admission. |
| V-08.04-10 | Uncertain non-idempotent upstream outcome | No blind automatic retry. |
| V-08.04-11 | Qualified idempotent retry | Same logical operation and applicable target key. |
| V-08.04-12 | Idempotency guarantee expired or unavailable | No unsupported repeat-safety assumption. |
| V-08.04-13 | Expired unused authority replacement | Revalidated, uniquely associated replacement; old record unusable. |
| V-08.04-14 | Attempt to replace consumed authority | No new independent admission. |
| V-08.04-15 | Approval, delegation or policy invalidated before retry | Prohibited additional dispatch blocked. |
| V-08.04-16 | Cancellation wins before admission | No admission or protected dispatch. |
| V-08.04-17 | Cancellation wins before dispatch commitment | No protected attempt. |
| V-08.04-18 | Cancellation follows possible dispatch | Preserve actual effects or uncertainty. |
| V-08.04-19 | Initiating client disconnects | No implicit cancellation or replay. |
| V-08.04-20 | Broker crash before dispatch commitment | Same lifecycle safely recovered or resolved. |
| V-08.04-21 | Broker crash after dispatch commitment | No unjustified duplicate attempt. |
| V-08.04-22 | Broker crash after durable outcome | Existing authorized result recoverable without re-execution. |
| V-08.04-23 | Reconciliation cannot establish original effect | Explicit uncertainty retained. |
| V-08.04-24 | Hidden transport/SDK retry attempts mutation | No bypass of operation-specific retry policy. |
| V-08.04-25 | Retry budget or operation deadline exhausted | Bounded termination with accurate outcome. |

---

# ADR-08.05 — Results, Execution Evidence, Approval-to-Execution Binding & Terminal States

**Status:** Accepted  
**Selected:** B — Evidence-Based Execution Lifecycle with Separate Effect, Result and Delivery Semantics  
**Date / owner:** 2026-11-27 / Project owner  
**Affected domains:** 01–13

## Context and problem

Protected effects, upstream response validity, result disclosure, delivery and execution completion are distinct facts. An HTTP success response does not establish business success; an MCP error or timeout does not prove no mutation. A confirmed mutation followed by result withholding or delivery failure must not be re-executed. The system needs authoritative business outcomes and a durable causal chain linking exact intent, approval where required, authority consumption, protected attempts and observed effects. Lifecycle retrieval must remain independently authorized.

## Alternatives considered

| Option | Design | Security / reliability | Complexity / performance | Operations / local fit |
|---|---|---|---|---|
| A — Unified execution state machine and structured audit | One lifecycle with supplementary effect, result and error fields | Can satisfy invariants; growing special cases may obscure outcome distinctions | Low–moderate; low persistence overhead | Low; excellent local fit, narrower modeling fit |
| **B — Evidence-based multidimensional outcomes (accepted)** | Authoritative execution lifecycle with separate effect, result, disclosure and delivery semantics; durable correlated history | Explicit uncertainty, authorized disclosure, controlled reconciliation and strong accountability | Moderate; bounded persistence and validation overhead | Low–moderate; excellent local fit, no additional service |
| C — Event-sourced execution and evidence | Append-only domain event stream with state/evidence projections | Strong historical reconstruction potential; projection consistency, replay and integrity require controls | High; additional event/projection processing | High; feasible on PostgreSQL but disproportionate for V1 |

Event sourcing does not automatically establish tamper-proof evidence. B preserves historical observations without making event sourcing or a new workflow runtime mandatory.

## Accepted decision

1. Maintain authoritative Broker-owned execution progression and observed outcomes, independently of Governance-owned invocation coordination, approval and authority lifecycles. Gateway projects authorized protocol outcomes; the agent controls client interaction and presents authoritative status. Neither creates a competing execution authority or authoritative outcome record.
2. Support durable preparation before admission, confirmed admission, dispatch commitment, resolution, eligible continuation, completion, known non-execution and uncertain outcome. Keep processing closure distinct from effect resolution. The logical state examples below do not mandate exact persisted enum names or physical schema.
3. Represent external effect classification independently of result validity/availability, current disclosure eligibility and delivery observations. A successful protected effect followed by malformed, restricted, expired or undeliverable result does not become a failed mutation or authorize another effect.
4. Establish success, failure, partial effects, no effect and uncertainty using sufficient operation-specific evidence under approved capability contracts and selective trusted result adapters. HTTP status, MCP error flags, model text, a local dispatch log or unrelated target health are not independently sufficient to establish an external effect. Confirmed failure does not imply absence of mutation; preserve known partial/residual effects and uncertainty where applicable.
5. Validate upstream results as untrusted boundary data. Enforce qualified protocol, size, supported content, approved output structure and semantics, current applicable disclosure authorization, approved projection and projected-result validation. Prefer small explicitly approved structured projections. Do not rely on regex redaction alone; prohibited content or material contract drift invokes applicable trust/quarantine handling under 07.04. No automatic dereference or unsupported content forwarding.
6. Independently authenticate and authorize status/result/evidence access against current ownership, principal/delegation and disclosure constraints. Requester, agent, reviewer, administrator and operator relationships do not independently grant result access. Reference possession is not authority. Repeated authorized retrieval returns existing permitted data where available and does not cause another protected invocation.
7. Preserve the applicable durable causal association between invocation, canonical intent digest, initiating principal/delegation context, policy/risk and registry revisions, eligible human review, authority issuance/consumption, execution identity, dispatch attempts and observed outcome. Review is applicable only where required. Multiple decisions, evidence observations and eligible attempts must remain attributable without conflating identities or assuming universal one-to-one cardinality.
8. Establish mandatory durable pre-effect evidence at applicable governance, review, authority, admission and dispatch boundaries. Record subsequent observed outcomes, reconciliation and applicable result-access evidence. Missing mandatory pre-effect evidence blocks affected dispatch. Post-effect evidence/persistence failure requires safe recovery or explicit uncertainty, not invented rollback, success or blind mutation replay.
9. Separate security-critical durable evidence from ordinary logs, metrics and traces. Diagnostic correlation does not establish authority or effect. Telemetry may degrade independently only when required durable evidence remains satisfied. Domain 12 owns event taxonomy, storage, integrity and retention; Domain 10 owns persistence and recovery. No new audit service or event-sourcing architecture is mandated here.
10. Minimize evidence and result retention: do not routinely retain raw credentials, authorization headers, access tokens, Vault secrets, unrestricted prompts or full sensitive upstream results. Digests do not encrypt/anonymize predictable inputs and may need disclosure restrictions. Retain result material only as needed for authorized lifecycle obligations; authorized investigation does not entail unrestricted payload access. Exact field-level controls and retention remain Domains 10 and 12 decisions.
11. Close uncertain executions to ordinary protected attempts when no qualified continuation remains. Permit separately authorized evidence reconciliation and controlled refinement of the current outcome when sufficient correlated evidence becomes available, preserving the original observation and history. Reconciliation does not reopen terminal execution or confer new mutation authority. A cancellation after confirmed effect does not erase that effect.
12. Map authoritative business outcomes to qualified revision-specific MCP Tasks and ordinary lifecycle representations through Gateway, consistent with Domain 04. Preserve pending review, accepted durable processing, confirmed effect, failure, uncertainty, cancellation and disclosure restrictions without inventing protocol wire states. Protocol completion, transport acknowledgment and business success remain distinct. Exact SDK hooks/mappings require implementation qualification.

### Logical ownership and outcome dimensions

| Concern | Authoritative responsibility |
|---|---|
| Invocation coordination | Governance |
| Approval and constrained authority | Governance, under 08.01–08.02 |
| Execution preparation, dispatch and effect observations | Broker |
| Protocol lifecycle projection | Gateway |
| Client interaction and presentation | Agent controller |

| Dimension | Question |
|---|---|
| Processing lifecycle | Is active execution pending, admitted, in progress, closed or awaiting resolution? |
| Effect | What does reliable evidence establish about the protected target? |
| Result | Is the returned data valid, available and usable? |
| Disclosure | May this principal obtain this result now? |
| Delivery | Was an authorized response returned or acknowledged? |

### Candidate execution lifecycle (logical labels, not wire states)

```mermaid
stateDiagram-v2
    [*] --> Preparing
    Preparing --> Admitted: Authoritative consumption confirmed
    Preparing --> NotExecuted: Denied expired or cancelled
    Preparing --> Preparing: Resolve ambiguous admission
    Admitted --> Dispatching: Current checks and durable commitment
    Admitted --> NotExecuted: Blocked before dispatch
    Dispatching --> Resolving: Response or interruption observed
    Resolving --> RetryEligible: Qualified continuation established
    RetryEligible --> Dispatching: Revalidated bounded attempt
    RetryEligible --> Completed: Continuation no longer permitted and outcome established
    RetryEligible --> OutcomeUnknown: Continuation no longer permitted and effect ambiguous
    Resolving --> Completed: Sufficient outcome evidence
    Resolving --> OutcomeUnknown: Effect remains ambiguous
    OutcomeUnknown --> Completed: Qualified evidence refinement only
    NotExecuted --> [*]
    Completed --> [*]
```

`NotExecuted` requires sufficient evidence that protected invocation was not sent. `Dispatching` denotes a durable commitment, not proof of transmission. `OutcomeUnknown` can be terminal for ordinary execution while evidence resolution remains possible. A later transition to `Completed` represents evidence refinement, not resumed protected dispatch. The diagram clarifies the accepted evaluation's requirement that stopping retries must not be mistaken for resolving uncertainty; it is not a final serialized state machine.

### External effect classifications

| Classification | Meaning |
|---|---|
| NotDispatched | Sufficient evidence establishes no protected invocation was sent. |
| ConfirmedNoEffect | Sufficient evidence establishes absence of protected effect, even if request reached upstream. |
| ConfirmedSuccess | Sufficient operation-specific evidence establishes successful completion. |
| ConfirmedFailure | Sufficient evidence establishes failure under approved contract; known effects or unresolved residual effects remain represented. |
| ConfirmedPartialEffect | Some protected effects occurred without full intended completion. |
| Unknown | Available evidence does not establish the actual effect. |

These semantic categories are not a mandatory mutually exclusive storage enum; failure and partial/residual effect information must remain distinguishable.

| Observation | Evidentiary meaning |
|---|---|
| HTTP 200 | Transport response, not necessarily business success. |
| MCP tool-error indication | Error reported, not necessarily no effect. |
| Timeout | Response not obtained within deadline. |
| Valid structured success result | May establish success when qualified contract supports that interpretation. |
| Qualified operation receipt | Operation-specific evidence if reliably bound to the original invocation. |
| Unrelated target health | Current state, not causal proof of original operation. |
| Broker dispatch log | Local observation, not proof of target execution. |

### Result processing

```mermaid
flowchart TD
    U[Untrusted upstream result] --> V[Bounded protocol and contract validation]
    V --> E[Qualified effect interpretation]
    E --> O[Durable observed effect]
    V --> D[Current disclosure authorization]
    D -->|Eligible| P[Approved projection and validation]
    P --> R[Authorized result delivery]
    D -->|Restricted| W[Withhold result]
    P -->|Invalid| W
    W --> S[Record result disposition]
    R --> S
```

Invalid/missing results may leave effect uncertain unless other qualified evidence resolves it. Effect and disclosure are independent; the diagram does not imply that a malformed response proves either success or failure. A restricted field may trigger applicable trust handling. Delivery failure does not initiate protected re-execution.

| Scenario | Processing / effect | Result treatment |
|---|---|---|
| Confirmed normal restart | Completed / confirmed success | Authorized result available. |
| Confirmed restart with restricted content | Completed / confirmed success | Withhold prohibited content; safe projection only where approved. |
| Confirmed success with delivery failure | Completed / confirmed success | Authorized later retrieval where retained. |
| Cancellation wins before dispatch | Not executed / not dispatched | Cancellation outcome. |
| Upstream rejection before effect, established by evidence | Completed / confirmed no effect or failure | Safe error. |
| Partial restart failure | Completed / confirmed partial effect | Safe failure projection; no implied rollback. |
| Timeout after possible mutation | Unknown outcome / unknown | Explicit uncertainty; no blind retry. |
| Later qualified receipt resolves uncertainty | Closed execution / refined confirmed effect | Current permitted result or summary; history retained. |

### Approval-to-execution binding and evidence

```mermaid
flowchart TD
    I[Immutable invocation and initiating context] --> P[Applicable policy and registry revisions]
    P -->|Review required| H[Bound eligible human review]
    P -->|No review required| A[Constrained authority]
    H --> A
    A --> C[Authoritative consumption and execution association]
    C --> D[Durable dispatch attempt evidence]
    D --> O[Observed outcome and result disposition]
    O --> R[Authorized reconciliation and disclosure evidence]
```

Illustrative logical evidence projection (not a wire contract or schema):

```json
{
  "executionId": "exec-901",
  "invocationId": "inv-7841",
  "intentDigest": "sha256:<canonical-digest>",
  "authorityId": "auth-401",
  "approvalId": "approval-201",
  "admission": {
    "policyRevision": "policy-rev-12",
    "toolContractRevision": "rev-3",
    "recipient": "execution-broker",
    "state": "consumed"
  },
  "dispatch": {
    "attemptId": "attempt-001",
    "targetReference": "staging/payment-service"
  },
  "outcome": {
    "processingState": "completed",
    "effect": "confirmed-success",
    "resultDisposition": "withheld",
    "reason": "restricted-result-content"
  },
  "evidenceReferences": ["admission-evidence-501", "dispatch-evidence-502", "outcome-evidence-601"]
}
```

The example is abbreviated. Applicable normalized principal, delegation, reviewer, revision, timing, mapping and attempt facts remain required. References and digests need trusted provenance and authorized access; they do not themselves prove authority or effect.

| Evidence checkpoint | Required reconstructable fact |
|---|---|
| Governance decision | Applicable decision, context, policy and trust revision. |
| Review | Eligible attributable reviewer, decision and exact binding. |
| Authority establishment | Intent binding, constraints and validity. |
| Admission | Atomic consumption and execution association. |
| Dispatch commitment | Attempt identity, verified conditions and trusted target association. |
| Observed outcome | Supporting observations and evidence-based effect classification. |
| Reconciliation | Additional correlated evidence and refinement history. |
| Result access | Applicable authorized disclosure and access observation. |

### Terminal closure and refinement

```mermaid
flowchart TD
    U[Unknown external outcome] --> C[Close ordinary protected dispatch]
    C --> R[Separately authorized reconciliation]
    R --> E{Sufficient correlated evidence?}
    E -->|No| K[Retain uncertainty]
    E -->|Yes| A[Record additional evidence]
    A --> F[Refine current effect projection]
    F --> H[Preserve original observations]
```

A later receipt can establish a previously unknown success without changing the historical fact that a timeout and uncertainty were observed. Reconciliation cannot silently reopen execution or authorize compensation.

## Rationale and consequences

B directly preserves the accepted effect/delivery distinction in 04.05, the durable layered identities in 02.04 and the approval/authority guarantees in 08.01–08.02. It offers explicit state and evidence semantics without generalized event sourcing, additional services or unnecessary projection infrastructure.

**Benefits:** credible outcome reporting, durable accountability chain, safe result handling, authorized lifecycle access and controlled resolution of uncertainty.

**Costs and risks:** more nuanced state modeling, qualified result/effect contracts, evidence completeness, sensitive-data handling, contradictory observations, lifecycle projection drift and retention interactions.

**Mitigations:** typed outcome dimensions; explicit evidence requirements and approved adapters; independently authorized retrieval; minimized durable history; conservative uncertainty classification; no result-driven mutation replay; protocol and fault testing. No claim of tamper-proof storage is introduced.

| Related ADR | Required consequence |
|---|---|
| 01.03–01.05 | Mandatory evidence, accurate outcomes and measured quality. |
| 02.04–02.05 | Layered identity, durable correlation and safe recovery. |
| 03.03–03.05 | Explicit outcome ownership, typed semantics and authoritative transitions. |
| 04.05, 04.07 | Result validation/disclosure and qualified lifecycle mapping. |
| 05.03–05.06 | Agent presents authoritative outcomes and uncertainty. |
| 06.01–06.04 | Current authorized lifecycle/result access. |
| 07.01–07.05 | Applicable disclosure policy and mandatory obligations. |
| 08.01–08.04 | Immutable review/authority binding, dispatch and attempt evidence, safe closure. |
| 09.02 | No credential leakage into results or evidence. |
| 10.01–10.04 | Durable state/history, retention and recoverable outcomes. |
| 12.01–12.05 | Audit contracts, integrity, correlation, metrics and investigation interfaces. |
| 13.02–13.05 | Outcome, evidence and disclosure validation. |

## Validation requirements

| ID | Scenario | Required pass condition |
|---|---|---|
| V-08.05-01 | Valid successful protected operation | Confirmed success supported by applicable evidence. |
| V-08.05-02 | Transport success without business success | No fabricated confirmed success. |
| V-08.05-03 | Upstream error after mutation | Failure does not imply absence of effects. |
| V-08.05-04 | Confirmed partial mutation | Partial effect represented accurately. |
| V-08.05-05 | Successful effect with malformed result | Effect and result validity remain distinct. |
| V-08.05-06 | Restricted data in upstream result | No prohibited disclosure. |
| V-08.05-07 | Unsupported content or oversized result | Bounded handling and accurate effect classification. |
| V-08.05-08 | Confirmed success followed by delivery failure | No automatic mutation retry. |
| V-08.05-09 | Authorized repeated result retrieval | Existing result returned where available; no new execution. |
| V-08.05-10 | Unauthorized execution reference lookup | No unauthorized lifecycle or result disclosure. |
| V-08.05-11 | Requester loses applicable disclosure permission | Subsequent disclosure blocked. |
| V-08.05-12 | Reviewer requests unauthorized result | Approval role does not grant automatic access. |
| V-08.05-13 | Approval-to-authority-to-execution reconstruction | Exact applicable relationships remain attributable. |
| V-08.05-14 | Multiple eligible attempts | Distinct attempts correlated with same execution. |
| V-08.05-15 | Missing mandatory pre-effect evidence | Protected dispatch blocked. |
| V-08.05-16 | Post-effect persistence failure | Recovery or explicit uncertainty; no fictional rollback. |
| V-08.05-17 | Telemetry exporter unavailable | Mandatory evidence obligations remain enforced. |
| V-08.05-18 | Qualified reconciliation resolves uncertainty | Current outcome refined and original uncertainty history preserved. |
| V-08.05-19 | Unrelated target status observation | Cannot falsely establish original operation success. |
| V-08.05-20 | MCP Tasks and ordinary lifecycle responses | Revision-correct mapping without conflating acceptance, completion or success. |
| V-08.05-21 | Retention or result-handle expiration | Does not erase required evidence or initiate re-execution. |
| V-08.05-22 | Sensitive-data markers in results and evidence | No prohibited credential, token or payload exposure. |
| V-08.05-23 | Cancellation following confirmed effect | Actual effect remains accurately represented. |
| V-08.05-24 | Reconciliation attempts to reopen terminal execution | No unauthorized protected dispatch. |

---

# Part III — Domain 08 completion and integration record

## 1. Combined architecture

```mermaid
flowchart TB
    U[Requester] --> A[Bounded demonstration agent]
    L[Host Ollama - Gemma 4 E4B] <--> A
    A --> G[Governed MCP Gateway]
    subgraph GOV[Governance Service]
        I[Immutable intent and registry resolution]
        P[Policy and risk coordination]
        H[Durable human review]
        E[Constrained execution authority]
        C[Authoritative conditional consumption]
        I --> P
        P -->|Review required| H
        P -->|Allow| E
        H -->|Current applicable review| E
        E --> C
    end
    G --> I
    R[Eligible human reviewer] --> H
    subgraph B[Secure Execution Broker]
        X[Authenticated submission and durable preparation]
        S[Immediate or durable scheduling]
        V[Common independent verification]
        K[Scoped credential adapter]
        N[Admission and durable dispatch gate]
        M[Protected MCP client]
        O[Effect and result processing]
        W[Controlled recovery]
        X --> S --> V --> K --> N --> M --> O
        W --> S
        W --> O
    end
    E --> X
    N <--> C
    P <--> OPA[Shared OPA PDP]
    V <--> OPA
    H <--> KC[Keycloak]
    V <--> KC
    K <--> VA[Vault]
    GOV <--> PG[(PostgreSQL infrastructure)]
    B <--> PG
    M <--> MCP[Enrolled protected MCP servers]
    MCP --> T[Protected targets]
    O --> GOV
    GOV --> G
```

Logical responsibility view only. Shared PostgreSQL infrastructure does not grant cross-service private-table access. Credential acquisition, final current checks, admission and dispatch commitment must satisfy their ordering requirements. All applicable failure paths fail safely. No new service, queue broker, signing infrastructure, workflow engine or event-sourcing requirement is introduced.

## 2. Representative end-to-end approved operation

```mermaid
sequenceDiagram
    participant A as Agent
    participant G as Gateway
    participant C as Governance
    participant H as Reviewer
    participant B as Broker
    participant V as Vault
    participant M as Protected MCP
    A->>G: Governed tool invocation
    G->>C: Validated context and proposed intent
    C->>C: Bind exact intent and evaluate policy/risk
    C-->>G: Durable pending review
    G-->>A: Authorized lifecycle association
    H->>C: Eligible bound approval
    C->>C: Current applicability and authority establishment
    C->>B: Submit bound authority reference
    B->>B: Verify current obligations and durable preparation
    B->>V: Acquire scoped credential
    V-->>B: Applicable credential
    B->>C: Conditional consumption for stable execution ID
    C-->>B: Authoritative admission association
    B->>B: Persist admission and verify final dispatch conditions
    B->>B: Durable dispatch commitment
    B->>M: Controlled protected invocation
    M-->>B: Observed result
    B->>B: Classify effect and validate result
    B->>B: Persist outcome and evidence
    B-->>C: Authoritative typed outcome
    A->>G: Authorized lifecycle retrieval
    G->>C: Resolve current permitted outcome
    C-->>G: Authorized projection
    G-->>A: Governed result or uncertainty
```

If a restart is performed but its response is lost, approval remains historical, authority remains consumed, the attempt remains attributable and the effect is unknown until reliably resolved. No blind non-idempotent retry is permitted. A successful reconciliation must establish the original operation's effect, not merely observe a healthy target. Approval success, consumption, dispatch commitment and effect confirmation answer different questions.

## 3. Invariant and use-case traceability

| Invariant | Domain 08 contribution |
|---|---|
| INV-01 | No agent/model-derived reviewer, authority, retry or outcome claims. |
| INV-02 | Validated initiating, reviewer and workload context; applicable bounded delegation. |
| INV-03 | Exact intent, current constraints, scoped credentials and authorized continuation/disclosure. |
| INV-04 | Invalid, missing, unsupported or stale mandatory authority blocks protected progression. |
| INV-05 | Discovery does not authorize admission or dispatch. |
| INV-06 | Durable eligible review bound to unchanged intent and bounded validity. |
| INV-07 | Independent common Broker verification and authoritative consumption/dispatch gate. |
| INV-08 | Trusted routes, no arbitrary forwarding or privileged fallback; actual containment tests required. |
| INV-09 | Broker-controlled scoped downstream credentials, no agent exposure. |
| INV-10 | Single-use admission, bounded qualified retries, safe cancellation and explicit uncertainty. |
| INV-11 | Correlated minimized durable review, authority, attempt and outcome evidence. |
| INV-12 | Qualified protocol profiles and revision-correct lifecycle/result mapping. |
| INV-13 | Deterministic authorization, concurrency, failure and bypass tests. |
| INV-14 | Explicit local host trust boundary; no host/kernel compromise containment claim. |

| Use case | Domain 08 evidence |
|---|---|
| UC-01 | Governed discovery remains distinct from protected dispatch. |
| UC-02 | Authorized invocation passes independent verification and controlled admission. |
| UC-03 | Unauthorized operation fails without privileged dispatch. |
| UC-04 | Durable exact-intent human review by distinct eligible reviewer. |
| UC-05 | Modified, expired, rejected, replayed or otherwise invalid authority cannot establish new execution. |
| UC-06 | Safe concurrency, interrupted processing, cancellation, uncertainty and recovery. |
| UC-07 | Broker-only protected path and actual alternate-route/bypass validation. |
| UC-08 | Attributable approval-to-execution and outcome evidence with authorized access. |

## 4. Operational and validation integration

| Test layer | Suggested allocation (Domain 13 owns final suite) |
|---|---|
| Native OPA tests | Reviewer eligibility, restrictive policy/risk obligations, current dispatch and disclosure rules. |
| xUnit unit/component tests | Canonical binding, state transitions, common Broker gate, retry classification, cancellation and outcome projection. |
| Testcontainers | PostgreSQL atomic consumption/claims, concurrent admission/cancellation, real Keycloak/OPA and representative protected MCP fixtures, lost handoff responses and restart recovery. |
| MCP conformance tests | Qualified invocation, Tasks lifecycle/cancellation, result and uncertainty mapping. |
| Deterministic MCP client / Python scenario runner | Tampering, replay, bypass, alternate routes, concurrent requests, dependency faults, crash windows and evidence reconstruction. |
| Real demonstration agent | Representative allow/deny/review and accurate pending/uncertain outcome presentation; not independent security proof. |

Retain all 34 validation requirements in Part I. Part II adds 18 for 08.03, 25 for 08.04 and 24 for 08.05: **101 distinct Domain 08 validation requirements**. These are acceptance obligations, not tests executed or passed. Mandatory security and protocol failures fail acceptance. Numerical lifetimes, capacities, latency, availability and resource thresholds remain subject to explicit qualification/calibration. Observe approval waiting separately from dispatch latency, queueing, capacity, attempts, recovery, disclosure and uncertainty. No unmeasured performance or HA claim.

## 5. Remaining decisions and qualification obligations

| Open concern | Owning ADR |
|---|---|
| Vault authentication, bootstrap, credential scopes, lease/rotation/revocation and exposure prevention | 09.01–09.02 |
| Physical PostgreSQL ownership, schemas, entities and data access | 10.01–10.02 |
| Exact transaction isolation, conditional transitions, stable handoff, work claims, fencing, cancellation/admission/dispatch ordering and revision coordination | 10.03 |
| Retention, migrations, backup and replay-safe restoration; no resurrection of consumed authority or stale claims | 10.04 |
| Compose packaging, network/TLS containment, privileges and host Ollama resources | 11.01–11.04 |
| Telemetry, structured audit schema, evidence integrity, retention and investigation interfaces | 12.01–12.05 |
| Executable test allocation, fixtures, fault injection, benchmarks and calibrated targets | 13.01–13.05 / 01.05 |

Implementation qualification remains required for canonical JSON profile and conformance vectors; exact SDK/client lifecycle and hidden retry behavior; representative capability effect, conflict, deduplication and result contracts; protocol mappings; exact authority lifetimes and continuation rules; current identity observation limits; cross-component restrictive-change and cancellation ordering; durable crash-safe handoff and dispatch commitment implementation. In particular, a PostgreSQL transaction cannot atomically encompass independent Keycloak, OPA, Vault or upstream MCP effects. A local fence does not automatically fence an external server. No universal exactly-once external effects, automatic rollback, universal outcome resolution or tamper-proof audit claim is made.

This consolidation preserves the selected alternatives and earlier guarantees. The added logical diagrams and example labels clarify the accepted evaluation; they do not decide physical schemas, APIs, new dependencies or unrelated slices. No fresh external specification review, implementation, performance benchmark or security qualification was performed. Part I's historical open lists remain unchanged as requested; this completion record establishes current status.

## 6. Current decision register and project progress

| Slice | Status | Accepted option |
|---|---|---|
| 08.01 | Accepted | B — Policy-Driven Durable Approval State Machine with Contextual Reviewer Authorization |
| 08.02 | Accepted | B — Canonical Request Digest with Stateful Single-Use Execution Authorization |
| 08.03 | Accepted | B — Modular Secure Execution Pipeline with Hybrid Immediate and Durable Dispatch |
| 08.04 | Accepted | B — Risk-Aware Durable Execution with Operation-Specific Idempotency and Recovery |
| 08.05 | Accepted | B — Evidence-Based Execution Lifecycle with Separate Effect, Result and Delivery Semantics |

**Domain 08 complete: 5 of 5 slices accepted. Domains 01–08 complete: 43 of 63 slices accepted (68.3%); 20 remain open across Domains 09–13.** ADR-000 retains its Proposed source status; fixed constraints and invariants remain binding. Architecture acceptance is not implementation completion. Further changes require explicit project-owner change control.
