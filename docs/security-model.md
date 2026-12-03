# Security model

> **In plain words:** this page lists what the platform protects, what it assumes about its environment,
> and the fourteen security rules (invariants) it must always keep — with the mechanism that keeps each
> rule and the test that proves it.

Threats and attack paths are analyzed in [threat-model.md](threat-model.md). Proof from the running
platform is in [verification-evidence.md](verification-evidence.md).

## 1. Assets

| Asset | Why it matters | Where it lives |
|---|---|---|
| **Protected effects** | Restarting workloads and changing stock must happen only for the right person, within limits, exactly as approved | `operations-mcp`, `inventory-mcp` → `inventory-db` |
| **Downstream credentials** | Whoever holds them can act on the targets directly | Vault only; handed to the Broker per execution |
| **Decision and authority state** | Approvals, authorities and invocations decide what may run | PostgreSQL (`governance`, `approval`, `policy` schemas) |
| **Security evidence** | Proves who requested, who approved and what happened | Governance and Broker audit chains, Vault audit log |
| **Custody material** | Vault key shares, CA key, checkpoint signing key, backup key | `deploy/.operator/` on the host |
| **Identities** | Users, roles, service accounts | Keycloak |

## 2. Actors

| Actor | Trust | Can |
|---|---|---|
| Requester (Alice, Carol) | authenticated, limited by roles | start operations within role and environment scope |
| Reviewer (Bob) | authenticated, `approver` role | approve or reject high-risk requests from others |
| Governance administrator (Dave) | authenticated, `governance-admin` | change tool trust and availability |
| Platform operator (Erin) | authenticated, `platform-operator` | activate policy, reconcile, investigate, operate Vault and Grafana |
| AI agent | **untrusted** | propose function calls under a user's delegation |
| Any MCP client | **untrusted** | send MCP requests with a user token |
| Unentitled user (Mallory) | authenticated, no roles | nothing protected |
| Host administrator | **fully trusted** (outside the containment claim) | everything |

## 3. Assumptions

* **The host is trusted (INV-14).** Anyone with administrator access to the host or to Docker can read
  volumes, secret files and custody material. All containment claims are about the agent workload.
* **Ollama runs natively on the host** and is reached from the agent as `host.docker.internal:11434`.
* **Docker Desktop with WSL2** is the qualified runtime; behavior was verified there.
* **Synthetic data only.** Test users, workloads and stock are invented.
* **Cryptography:** ECDSA P-256 TLS certificates from a local CA, RS256-signed Keycloak tokens, SHA-256
  digests, Ed25519 checkpoint signatures, AES-256-GCM backup encryption.

## 4. The fourteen invariants

| # | Invariant | How it is enforced | How it is verified |
|---|---|---|---|
| **INV-01** | No model-derived authority | Authority comes only from tokens, roles, delegations and approval records. The agent controller labels tool results as data and never lets the model approve anything. | AI-03 (model proposed a production restart; denied), controller unit tests |
| **INV-02** | Authenticated principal context | Gateway validates JWTs (signature, issuer, audience, lifetime, `typ`) and requires `principal_type=human`; Governance receives Keycloak-issued subject evidence; agents need an active delegation. | ID-01…ID-05 |
| **INV-03** | Least privilege | Role × tool × environment grants; delegation scope and risk ceiling; per-recipient token audiences; Vault policy per path; per-table database grants. | AZ-01, ID-05, CR-02, operator read test in Vault |
| **INV-04** | Deny by default | OPA default decision is DENY; unknown policy output is a technical failure; unknown tools, schemas or extra arguments are refused. | AZ-03, AZ-04, `PolicyInterpretationTests` |
| **INV-05** | Discovery is not authorization | Discovery is filtered, but every call is evaluated again with its concrete target and arguments. | AZ-02 (a listed tool against a prohibited target is denied) |
| **INV-06** | Request-bound approval | Approval stores the exact intent digest; usable for 5 minutes; decided once; cancellation, restriction or restore invalidates it. | FN-04, AP-01…AP-03, EX-02, RC-01 |
| **INV-07** | Broker-side verification | The Broker resolves the intent itself and verifies recipient, digest, expiry, interlock, current identity, a fresh policy decision and the approval binding before it obtains credentials. | FT-05, authority integration tests |
| **INV-08** | Bypass resistance | Protected servers, Broker, Vault, databases and OPA are on internal networks the agent cannot reach; the agent's egress allows only Gateway, Keycloak and Ollama; no Docker socket anywhere. | NET-01, NET-02, NET-03 |
| **INV-09** | Credential separation | Downstream credentials only in Vault and the Broker; recipient-scoped token audiences; dynamic leases revoked after use. | FN-02, CR-01 |
| **INV-10** | Explicit uncertain outcomes | Lost responses become `uncertain`; non-idempotent tools are never retried automatically; reconciliation uses target receipts. | FT-01, FT-02, controller false-success tests |
| **INV-11** | Evidence with minimization | Transactional hash-chained audit; allowlisted result projection; no tokens, secrets or raw prompts in logs, traces or audit. | EV-01, CR-01, CR-02, audit integration tests, checkpoint tests |
| **INV-12** | Protocol-correct handling | Revision checks, capability-gated Tasks, auth discovery metadata, Origin checks, single-use continuations. | FN-06, FN-07, MCP-01…MCP-04, ID-01 |
| **INV-13** | Independent security testing | Deterministic scenarios with an independent MCP wire client and independent target observation; real-model runs evaluated separately. | [testing-strategy.md](testing-strategy.md) |
| **INV-14** | Host trust boundary stated | Section 3 above; loopback-only publication; no privileged containers. | NET-02, NET-03 |

## 5. Security controls by layer

| Layer | Controls |
|---|---|
| **Transport** | TLS on every service endpoint with the project CA; strict X.509 verification in tooling; certificates with subject/authority key identifiers |
| **Identity** | Keycloak tokens with audiences per recipient; token exchange for subject evidence; device and PKCE flows only (no password grant); live identity re-check for medium/high risk and before dispatch |
| **Protocol** | Revision allowlist, Origin allowlist, host filtering, per-user rate limit, ingress trace context ignored, auth discovery metadata |
| **Authorization** | OPA decision contract v1, fail-closed interpretation, monotonic risk, delegation ceilings, reviewer eligibility |
| **Approval** | Intent-bound, time-bounded, single decision, separation of duties (no self-approval) |
| **Execution** | Single-use authority, per-attempt commitment, independent Broker verification, bounded retries only for idempotent tools |
| **Credentials** | Vault JWT roles, path-scoped policies, dynamic database logins, lease revocation, no standing root token |
| **Data** | Owner/runtime role separation, column-level grants, append-only audit functions, TLS to the database |
| **Network** | 35 purpose-specific networks, 29 internal, loopback-only publication, iptables egress filter for the agent |
| **Container** | Read-only root filesystems, all capabilities dropped (documented exceptions), no-new-privileges, non-root users, memory/CPU/PID limits |
| **Recovery** | External interlock, replay-safe restore, encrypted and signed backups |
| **Evidence** | Hash chains, signed checkpoints, audited investigation access, disclosure scanning |

### Documented exceptions to the container baseline

| Container | Exception | Reason |
|---|---|---|
| `postgres`, `inventory-db` | start as root, add `CHOWN`, `DAC_OVERRIDE`, `FOWNER`, `SETGID`, `SETUID` | the official entrypoint prepares the data directory and TLS key ownership, then drops to the `postgres` user |
| `agent-egress` | runs as root with `NET_ADMIN`, `NET_RAW` | installs the iptables filter; it runs no application code and has 32 MB memory, 16 PIDs |

## 6. Security boundaries that are deliberately *not* claimed

* Protection against a malicious host administrator or anyone with Docker access.
* Making the AI model itself robust: the model can be persuaded to propose harmful actions; the platform's
  job is to refuse them.
* Confidentiality of telemetry inside the internal telemetry networks (backends are unauthenticated; see
  [limitations-and-open-decisions.md](limitations-and-open-decisions.md)).
* High availability or disaster tolerance.
