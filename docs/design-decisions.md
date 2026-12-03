# Design decisions

> **In plain words:** this page explains *why* the platform is built the way it is. For each important
> choice it lists what was chosen, what else was considered, what we gain and what it costs.

The binding decisions are recorded as architectural decision records (ADRs) in [`docs/adr/`](adr/), starting
with [ADR-000](adr/Secure-MCP-Tool-Governance-High-Level-ADR-v2.md). This page summarizes the decisions
that shape the implementation most and points to the ADR slice each comes from.

---

## D1. Clients talk to a virtual MCP server, never to real servers

| | |
|---|---|
| **ADR** | ADR-02, ADR-04 |
| **Chosen** | The MCP Gateway exposes a curated catalog of *governed* tools. Protected servers are on networks clients cannot reach. |
| **Alternatives** | (a) A transparent proxy that forwards calls unchanged. (b) Plugins inside every MCP server. (c) Letting the agent call servers directly with per-user tokens. |
| **Why** | A proxy cannot bind a decision to an exact intent or hide unapproved tools. Plugins scatter policy and credentials over every server. Direct calls put credentials in reach of the agent. |
| **Benefits** | One enforcement point for identity, protocol rules and rate limits; protected servers stay simple. |
| **Trade-offs** | Every tool needs enrollment and an approved contract before use; the Gateway must keep up with MCP protocol revisions. |

## D2. Decide in one service, execute in another

| | |
|---|---|
| **ADR** | ADR-02.01, ADR-08 |
| **Chosen** | Governance decides and issues single-use authority; a separate Execution Broker independently re-verifies and is the only holder of downstream credentials. |
| **Alternatives** | One service that decides and executes. |
| **Why** | A bug or compromise in decision logic must not be enough to cause an effect. The Broker re-checks recipient, digest, expiry, current identity, policy and approval itself (ADR invariant INV-07). |
| **Benefits** | Defense in depth; credential exposure limited to one small component. |
| **Trade-offs** | More network hops and an explicit owner contract between the two services; visible in [performance.md](performance.md). |

## D3. Governance is a modular monolith

| | |
|---|---|
| **ADR** | ADR-03.01 |
| **Chosen** | Registry, discovery, delegation, policy coordination, risk, approvals, authority, operations and audit are modules in one process sharing one database transaction scope. |
| **Alternatives** | One microservice per concern. |
| **Why** | Issuing an authority must atomically combine approval, delegation, registry and gate state. One transaction is simpler and safer than distributed coordination. |
| **Benefits** | Strong consistency, fewer moving parts, simple deployment. |
| **Trade-offs** | Scaling is per process, not per concern. |

## D4. Policy in OPA with a strict decision contract

| | |
|---|---|
| **ADR** | ADR-07 |
| **Chosen** | Rego policy in a versioned bundle (`policy/securemcp`) evaluated by OPA. Governance and the Broker accept only decision contract v1 and treat anything else as a technical failure. |
| **Alternatives** | Rules in C# code; a different policy engine. |
| **Why** | Policy is reviewable and unit-tested separately from application code (`opa test`), and every decision carries the identity (revision) of the exact policy that produced it. |
| **Benefits** | Clear separation of "who may do what" from "how it is done"; verifiable policy releases. |
| **Trade-offs** | OPA is on the critical path; when it is down, protected work stops (intended fail-closed behavior, scenario FT-03). |

## D5. Verified policy activation behind a security gate

| | |
|---|---|
| **ADR** | ADR-07.03, ADR-10.03 |
| **Chosen** | A policy release is registered (revision + artifact digest), the gate is closed, the bundle is loaded, and Governance reopens the gate only if OPA's decision provenance reports exactly that revision. |
| **Alternatives** | Hot-reloading policy files; trusting that a deployment "probably worked". |
| **Why** | Decisions must never be made under an unknown or half-loaded policy. |
| **Trade-offs** | Activation briefly pauses new admissions. |

## D6. A reader/writer gate orders restrictions before admissions

| | |
|---|---|
| **ADR** | ADR-10.03 |
| **Chosen** | One database row (`policy.security_gate`). Restrictive changes (revocation, disablement, quarantine, cancellation, policy changes) lock it exclusively; authority issuance, admission and dispatch commitment lock it shared. |
| **Alternatives** | Per-object version checks only; an external lock service. |
| **Why** | A restriction committed first must be visible to every later admission, and an in-flight admission must finish before a restriction takes effect. |
| **Benefits** | Strict ordering without extra infrastructure; admissions still run in parallel with each other. |
| **Trade-offs** | A restrictive change briefly waits for in-flight admissions. Proven by the integration test `An_admission_waits_for_an_in_flight_restriction_and_then_honours_it`. |

## D7. Intent binding with canonical JSON digests

| | |
|---|---|
| **ADR** | ADR-08.01, ADR-08.02 |
| **Chosen** | The full operation (tool, contract revision and digest, route, target, exposed and upstream arguments, initiator) is canonicalized (RFC 8785 subset) and hashed with SHA-256. Approvals, authorities and the Broker's verification all refer to this digest. |
| **Alternatives** | Binding approvals to a request id only. |
| **Why** | An approval for one set of arguments must not authorize another. Canonicalization makes the digest independent of property order and refuses ambiguous input (duplicate keys, fractions). |
| **Trade-offs** | The argument data model is deliberately small (strings, integers, booleans). |

## D8. Single-use authority with per-attempt commitment

| | |
|---|---|
| **ADR** | ADR-08.03, ADR-08.04 |
| **Chosen** | An execution authority lives 60 seconds and can be consumed once (conditional database update). Each dispatch attempt additionally needs a commitment, ordered against cancellation and restrictions. |
| **Alternatives** | Long-lived approvals; re-validating on every retry only in memory. |
| **Why** | Prevents replay and late execution after cancellation, revocation or outage (scenarios AP-03, EX-02, FT-05). |
| **Trade-offs** | If the Broker cannot admit an authority within 60 seconds it expires; the operation ends without an effect (for example `rejected` with `VERIFY_AUTHORITY_EXPIRED`, or `unavailable` when the Broker was unreachable) and must be requested again. |

## D9. Just-in-time credentials from Vault

| | |
|---|---|
| **ADR** | ADR-09 |
| **Chosen** | The Broker logs in to Vault with its Keycloak workload token. It reads a static key, or obtains a brand-new database login, per execution; dynamic logins are revoked right after use. |
| **Alternatives** | Static credentials in Broker configuration or environment variables. |
| **Why** | Credentials exist only while an approved execution runs and are never visible to the agent, Gateway or Governance (INV-09). |
| **Trade-offs** | Vault is on the critical path and must be unsealed after every restart (scenario FT-04). |

## D10. Manual unseal and no standing root token

| | |
|---|---|
| **ADR** | ADR-09.01 |
| **Chosen** | Shamir key sharing (3 shares, threshold 2). The initial root token is used once to configure Vault and then revoked. Later administration uses a Keycloak-authenticated, 15-minute `platform-operator` Vault role. |
| **Alternatives** | Development mode; keeping a root token; auto-unseal with a cloud KMS. |
| **Why** | No long-lived all-powerful credential exists; administration is attributable to a named operator. |
| **Trade-offs** | Operator action after each Vault restart; key shares need careful custody. |

## D11. Tamper-evident audit owned by each service

| | |
|---|---|
| **ADR** | ADR-12.04 |
| **Chosen** | Governance and the Broker each append hash-linked events through `SECURITY DEFINER` database functions in the same transaction as the state change. Runtime roles cannot update or delete evidence. Operators sign chain heads with an Ed25519 key kept outside the database. |
| **Alternatives** | Logs as evidence; an external ledger service. |
| **Why** | Evidence exists for every committed change and never for a rolled-back one; rewriting history is detectable. |
| **Trade-offs** | A single chain per owner serializes appends (a throughput limit); events after the latest signed checkpoint are only chain-protected until the next checkpoint. |

## D12. Uncertainty is an honest outcome

| | |
|---|---|
| **ADR** | ADR-08.05 |
| **Chosen** | A lost response after dispatch becomes `uncertain`. Non-idempotent tools are never retried automatically. Operators reconcile uncertain outcomes from target receipts. |
| **Alternatives** | Retrying until success; reporting timeouts as failures. |
| **Why** | "Maybe executed" must never be shown as success or silently repeated (INV-10). Scenario FT-01 proves exactly one effect and a reconciled outcome. |
| **Trade-offs** | Operators must resolve uncertain outcomes; an alert shows when this is needed. |

## D13. Stateless Streamable HTTP with Tasks and clarification

| | |
|---|---|
| **ADR** | ADR-04 |
| **Chosen** | MCP revision 2026-07-28 as the primary profile (stateless, per-request capabilities), the Tasks extension for long-running or approval-bound work, multi-round-trip requests (MRTR) for requester clarification, and 2025-11-25 as a bounded compatibility revision without Tasks. |
| **Alternatives** | Stateful sessions; supporting every historic revision. |
| **Why** | Stateless servers scale and recover simply; Tasks avoid holding connections open during approvals. |
| **Trade-offs** | The C# SDK APIs used for Tasks are marked experimental (`MCPEXP002`). |

## D14. The agent proposes, a deterministic controller disposes

| | |
|---|---|
| **ADR** | ADR-05 |
| **Chosen** | One Agent Framework agent with a small local model. A controller validates every function proposal, submits at most one at a time, never re-submits, enforces budgets and replaces success claims that contradict the authoritative outcome. |
| **Alternatives** | Letting the framework invoke tools automatically; multi-agent orchestration. |
| **Why** | The model is untrusted. Recorded runs show the local model proposing a prohibited production restart under prompt injection; Governance denied it every time. |
| **Trade-offs** | Less autonomy for the agent; more turns for multi-step tasks. |

## D15. External recovery interlock

| | |
|---|---|
| **ADR** | ADR-10.04 |
| **Chosen** | A small state file outside the database volume, written only by operator tooling and mounted read-only into Governance and the Broker. Restores switch it to recovery mode with a new epoch. |
| **Alternatives** | A counter inside the database. |
| **Why** | A counter inside the database rolls back together with a restore and cannot detect it. |
| **Trade-offs** | One more piece of operator-held state. |

## D16. Default-deny networks and an egress-filtered agent

| | |
|---|---|
| **ADR** | ADR-11 |
| **Chosen** | One internal Docker network per communication purpose; host publication only on `127.0.0.1`; the agent shares the network namespace of a small container that installs an iptables default-deny filter before the agent starts. |
| **Alternatives** | One shared network; relying on authentication alone. |
| **Why** | Even a fully compromised agent cannot reach the Broker, Vault, databases or protected servers (INV-08; scenario NET-01). |
| **Trade-offs** | Many networks to maintain; port-level filtering cannot restrict HTTP paths (Ollama limitation, see [limitations-and-open-decisions.md](limitations-and-open-decisions.md)). |

## D17. Trusted host-side Python tooling

| | |
|---|---|
| **ADR** | ADR-13.05 |
| **Chosen** | One reviewed command-line entry point (`scripts/manage.py`) for provisioning, custody, activation, enrollment, verification, backups and scenarios, with only one third-party dependency (`cryptography`). |
| **Alternatives** | Shell scripts; an operations container. |
| **Why** | Operator actions are reproducible, explicit about the Compose project they touch, and keep custody material on the host. |
| **Trade-offs** | Requires Python on the operator's machine. |
