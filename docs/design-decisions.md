# Design decisions

The binding decisions are recorded as architectural decision records in [`docs/adr/`](adr/). This page
summarizes the decisions that shape the implementation most, why they were selected, which alternatives
were rejected and what they cost. Each entry names the ADR slice it comes from.

## 1. A virtual MCP server in front of real MCP servers (ADR-02, ADR-04)

**Selected:** clients talk only to the Gateway, which exposes a curated catalog of *governed* tools.
Protected servers are never reachable by clients.
**Alternatives:** a proxy that forwards calls unchanged; plugins inside each MCP server.
**Why:** a proxy cannot bind a decision to an exact intent or hide unapproved tools; per-server plugins
scatter policy and credentials.
**Trade-off:** tools must be enrolled and approved before use, and the Gateway must keep up with protocol
revisions.

## 2. Separate Governance and Broker deployments (ADR-02.01, ADR-08)

**Selected:** Governance decides and issues single-use authority; a separate Broker independently verifies
it and is the only component that holds downstream credentials and reaches protected servers.
**Alternatives:** one service that decides and executes.
**Why:** a compromise or bug in decision logic must not be enough to execute; the Broker re-checks the
digest, recipient, expiry, identity, policy and approval itself.
**Trade-off:** more network hops (visible in [performance.md](performance.md)) and an explicit owner
contract between the two services.

## 3. Governance as a modular monolith (ADR-03.01)

**Selected:** registry, policy coordination, risk, delegation, approvals, authority and audit live in one
process with module boundaries, sharing one transaction scope.
**Alternatives:** a microservice per concern.
**Why:** authority issuance must atomically combine approval, delegation, registry and gate state; one
database transaction is simpler and safer than distributed coordination.

## 4. Policy in OPA with a fail-closed decision contract (ADR-07)

**Selected:** Rego policy in a versioned bundle (`policy/securemcp`), evaluated by OPA; Governance and the
Broker interpret only decision contract v1 and treat anything else as a technical failure.
**Alternatives:** policy in application code.
**Why:** reviewable, testable policy (`opa test`) separated from application logic, with immutable
release identity verified through OPA decision provenance.
**Trade-off:** an extra dependency on the critical path; if OPA is down, protected work stops (by design).

## 5. A security gate row orders restrictions against admissions (ADR-10.03)

**Selected:** one PostgreSQL row acts as a reader/writer lock: restrictive changes lock it exclusively,
authority issuance/admission/commitment lock it shared.
**Alternatives:** per-object versions only; distributed locks.
**Why:** a revocation committed first must be visible to every later admission, without a separate lock
service. Shared locks keep admissions from queueing behind each other (measured improvement in
[performance.md](performance.md)).

## 6. Just-in-time credentials from Vault (ADR-09)

**Selected:** the Broker logs in to Vault with its Keycloak workload token (JWT auth), reads a static key
or obtains a dynamic database login per execution, and revokes dynamic leases after use.
**Alternatives:** static credentials in Broker configuration.
**Why:** credentials exist only for the duration of an approved execution and are never visible to the
agent, Gateway or Governance. Cleanup is tracked separately from the execution outcome.

## 7. Manual Shamir unseal and no standing root token (ADR-09.01)

**Selected:** 3 key shares, threshold 2, initial root token used once and revoked; later administration
through a Keycloak-authenticated `platform-operator` Vault role.
**Trade-off:** Vault must be unsealed after every restart (`manage.py vault-unseal`). Vault 2.x requires an
authenticated caller for root-token generation; break-glass uses the operator role.

## 8. Tamper-evident audit per owner (ADR-12.04)

**Selected:** each owner appends hash-linked events through `SECURITY DEFINER` functions inside the same
transaction as the state change; runtime roles cannot update or delete evidence; operators sign
checkpoints with an Ed25519 key kept outside the database.
**Alternatives:** logs as evidence; an external ledger.
**Why:** evidence is never missing for a committed transition and never present for a rolled-back one.
**Trade-off:** one linear chain per owner serializes appends.

## 9. Uncertainty is a first-class outcome (ADR-08.05)

**Selected:** a lost response after dispatch is reported as `uncertain`; non-idempotent tools are never
retried automatically; operators reconcile from target receipts.
**Why:** "maybe executed" must never be presented as success or silently repeated.

## 10. Stateless Streamable HTTP with Tasks and MRTR (ADR-04)

**Selected:** MCP 2026-07-28 as the primary revision (stateless, per-request capabilities), Tasks for
long-running or approval-bound work, and multi-round-trip requests for requester clarification;
2025-11-25 as a bounded compatibility revision without Tasks.
**Trade-off:** the C# SDK's alternate-result and custom-handler APIs used for Tasks are marked
experimental (`MCPEXP002`); see [limitations-and-open-decisions.md](limitations-and-open-decisions.md).

## 11. The agent proposes, a deterministic controller disposes (ADR-05)

**Selected:** one Agent Framework agent with a small local model; a controller validates every function
proposal, submits at most one at a time, never re-submits, enforces budgets and suppresses prose that
contradicts the authoritative outcome.
**Why:** the model is untrusted; governance must hold even when the model is persuaded (observed in
scenario AI-03, where the model proposed a production restart and Governance denied it).

## 12. External recovery interlock (ADR-10.04)

**Selected:** a file outside the database volume, written only by operator tooling, mounted read-only.
**Why:** a counter inside the database rolls back together with a restore and cannot detect it.

## 13. Default-deny Docker networks and an egress-filtered agent (ADR-11)

**Selected:** one internal network per communication purpose; host publication only on 127.0.0.1; the
agent shares the network namespace of a small container that installs an iptables default-deny filter
before the agent starts.
**Trade-off:** many networks to maintain; port-level filtering cannot restrict URL paths (see the Ollama
limitation).
