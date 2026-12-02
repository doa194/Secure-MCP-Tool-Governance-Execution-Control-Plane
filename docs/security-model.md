# Security model

This page states what the platform protects, what it assumes, and how each binding security invariant
(INV-01 to INV-14 from [ADR-000](adr/Secure-MCP-Tool-Governance-High-Level-ADR-v2.md)) is enforced and
verified. Detailed mechanisms are in the linked documents.

## What is protected

* **Protected effects** on synthetic targets: workload restarts (`operations-mcp`) and stock adjustments
  (`inventory-mcp` → `inventory-db`). A protected effect must only happen for an authenticated human, within
  role and delegation scope, after policy (and approval where required), exactly as approved.
* **Downstream credentials** (operations API keys, inventory database logins) — never visible outside the
  Broker and Vault.
* **Security evidence** — decisions, approvals, authorities, dispatches and outcomes, tamper-evident.

## Assumptions and trust boundary (INV-14)

* The **host and its administrator are trusted**. Anyone with Docker or host administrator access can read
  volumes, secrets files and custody material. Containment claims apply to the agent workload, not to the
  host.
* Ollama runs **natively on the host** and is reached from the agent through `host.docker.internal:11434`.
* Docker Desktop (WSL2) is the qualified runtime; behavior was verified there, not on other runtimes.
* Test identities and synthetic targets only; no real systems are connected.

## Invariants and how they hold

| Invariant | Enforcement | Verified by |
|---|---|---|
| **INV-01** No model-derived authority | Authority comes only from validated tokens, roles, delegation and approval records. The agent's controller treats tool results as data. | AI-03 (model proposed a production restart; denied), unit tests of the controller |
| **INV-02** Authenticated principal context | Gateway validates JWTs and requires `principal_type=human`; Governance receives Keycloak-issued subject evidence via token exchange; agents need an active delegation. | ID-01…ID-05 |
| **INV-03** Least privilege | Role × tool × environment grants in policy data, delegation scope and max risk, per-recipient token audiences, Vault policies per path. | AZ-01, ID-05, Vault operator read test |
| **INV-04** Deny by default | OPA default decision is DENY; unknown policy output is a technical failure; unknown tools, schemas or arguments are refused. | AZ-03, AZ-04, `PolicyInterpretationTests` |
| **INV-05** Discovery ≠ authorization | Discovery is filtered by role/delegation but every call is evaluated again with its target and arguments. | AZ-02 (listed tool, prohibited target) |
| **INV-06** Request-bound approval | Approval stores the exact intent digest; usable for 5 minutes; single decision; cancelled or changed intent invalidates it. | FN-04, AP-01…AP-03, EX-02, RC-01 |
| **INV-07** Broker-side verification | Broker resolves the intent itself and verifies recipient, digest, expiry, interlock, current identity, fresh policy and approval before obtaining credentials. | FT-05, `AuthorityConsumptionTests` |
| **INV-08** Bypass resistance | Protected servers, Broker, Vault, databases and OPA sit on internal networks the agent cannot reach; the agent's egress is filtered to Gateway, Keycloak and Ollama. | NET-01, NET-02, NET-03 |
| **INV-09** Credential separation | Downstream credentials only in Vault and the Broker; recipient-scoped token audiences; dynamic leases revoked after use. | FN-02, CR-01 |
| **INV-10** Explicit uncertain outcomes | Lost responses become `uncertain`; non-idempotent tools are never retried; reconciliation uses target receipts. | FT-01, FT-02, controller false-success tests |
| **INV-11** Evidence with minimization | Transactional hash-chained audit; result projection allowlists; no tokens, secrets or raw prompts in logs/traces/audit. | EV-01, CR-01, CR-02, Python checkpoint tests |
| **INV-12** Protocol-correct handling | Revision checks, capability-gated Tasks, auth discovery metadata, Origin checks, single-use continuations. | FN-06, FN-07, MCP-01…MCP-04, ID-01 |
| **INV-13** Independent security testing | Deterministic scenarios with an independent MCP wire client and independent target observation; real-model runs are evaluated separately. | [testing-strategy.md](testing-strategy.md) |
| **INV-14** Host trust boundary stated | This section; loopback-only publication; no Docker socket mounts. | NET-02, NET-03 |

## Threats considered and the controls that answer them

| Threat | Main controls |
|---|---|
| Prompt injection makes the agent request harmful actions | Governance decides independently of the model; controller limits; production prohibited for agents |
| Forged, replayed or wrong-audience tokens | Signature/issuer/audience/`typ` validation, short lifetimes, token exchange for subject evidence |
| Unentitled user or over-scoped agent | Role grants, delegation scope and max risk, discovery filtering |
| Changed arguments after approval | Intent digest bound into approval, authority and Broker verification |
| Approval or authority replay | Single decision, single available authority, conditional single consumption, per-attempt commitment |
| Tool definition poisoning (rug pull) | Broker observation of upstream metadata; drift quarantines the revision; explicit restore |
| Direct access to protected servers | Network segmentation, Broker-only credentials |
| Credential leakage | Vault JIT credentials, lease revocation, minimized telemetry, disclosure scan |
| Duplicate effects after failures | Idempotency keys, uncertainty, receipt reconciliation, no automatic replay after restore |
| Evidence tampering | Append-only functions, runtime roles without UPDATE/DELETE, signed checkpoints |
| Restore of older state re-enabling old approvals | External interlock, recovery neutralization of executable state |
| Dependency outage turning into allow | Fail-closed handling of OPA, Vault, Keycloak and Broker failures |

## Known gaps

Open qualification items (for example Ollama's management API being reachable on the allowed port, and
unauthenticated telemetry backends) are listed in
[limitations-and-open-decisions.md](limitations-and-open-decisions.md).
