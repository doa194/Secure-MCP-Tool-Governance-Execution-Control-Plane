# Architecture

> **In plain words:** clients never talk to the systems that do real work. They talk to a Gateway that
> only forwards. A Governance service decides, a separate Broker executes, Vault holds the keys, and every
> step is recorded. Each component has one job and can refuse on its own.

This page describes the components, how they communicate, which data each one owns, where the trust
boundaries are and how the system is deployed. The step-by-step path of a single call is in
[governed-invocation-lifecycle.md](governed-invocation-lifecycle.md); the reasons behind the structure are in
[design-decisions.md](design-decisions.md). Beginners may want to read
[concepts-explained.md](concepts-explained.md) first.

## 1. Context

```mermaid
flowchart LR
    U["Human requester<br/>(signs in through Keycloak)"] --> A["AI agent or other MCP client"]
    A -- "MCP over HTTPS" --> CP["Governed control plane<br/>Gateway · Governance · Broker"]
    R["Human reviewer"] -- "management API" --> CP
    O["Platform operator"] -- "manage.py · management API · Grafana" --> CP
    CP -- "scoped calls with temporary credentials" --> T["Protected MCP servers<br/>and their data"]
```

The platform sits between MCP clients and protected MCP servers. Humans participate in three roles:
requesters (who start operations, directly or through an agent), reviewers (who approve high-risk
operations) and operators (who run and verify the platform).

## 2. Components

```mermaid
flowchart LR
    subgraph Clients
        A[Demonstration agent<br/>Agent Framework + Ollama]
        C[Direct MCP client<br/>scenario client]
    end
    subgraph Control["Governed control plane"]
        G[MCP Gateway<br/>virtual MCP server]
        GV[Governance Service<br/>registry · policy · risk ·<br/>approvals · authority · audit]
        B[Execution Broker<br/>verification · credentials ·<br/>dispatch · effects · audit]
    end
    subgraph Security["Security services"]
        K[Keycloak<br/>identity]
        O[OPA<br/>policy decisions]
        V[Vault<br/>credentials]
    end
    subgraph Data
        P[(PostgreSQL 19<br/>platform + Keycloak DBs)]
    end
    subgraph Protected["Protected MCP servers"]
        OM[operations-mcp]
        IM[inventory-mcp]
        ID[(inventory-db<br/>synthetic target)]
    end
    A -- MCP --> G
    C -- MCP --> G
    G -- "internal contract" --> GV
    GV -- "owner contract" --> B
    B -- "resolve / consume / commit" --> GV
    GV --> O
    B --> O
    G --> K
    GV --> K
    B --> K
    B --> V
    V --> ID
    GV --> P
    B --> P
    B -- "MCP + scoped credential" --> OM
    B -- "MCP + scoped credential" --> IM
    IM --> ID
```

| Component | Container | Technology | Responsibility | Never does |
|---|---|---|---|---|
| **MCP Gateway** | `gateway` | ASP.NET Core 10, official MCP C# SDK 2.4 | Virtual MCP server: OAuth-protected Streamable HTTP, protocol revisions, Tasks, requester clarification, per-user rate limiting, Origin checks, token exchange for subject evidence | execute tools, hold downstream credentials, decide policy |
| **Governance Service** | `governance` | ASP.NET Core 10, EF Core 10, Npgsql | Tool registry and trust, discovery, delegation, policy coordination, risk, approvals, intent binding, single-use authority, operation status and Tasks state, platform resources, Governance audit chain, lifecycle worker | contact protected servers or see their credentials |
| **Execution Broker** | `broker` | ASP.NET Core 10, EF Core 10, MCP SDK client | Independent verification, Vault credentials, admission and dispatch commitment, protected dispatch, effect classification, result projection, credential cleanup, recovery and reconciliation, Broker audit chain | accept work from clients or the Gateway |
| **operations-mcp** | `operations-mcp` | ASP.NET Core 10, MCP SDK server | Synthetic workloads with restart counters, operation receipts and fault injection for tests | trust anything except the Broker's API key |
| **inventory-mcp** | `inventory-mcp` | ASP.NET Core 10, MCP SDK server, Npgsql | Stock reads and idempotent adjustments in `inventory-db` using a per-call database login supplied by the Broker | hold a database password of its own |
| **Demonstration agent** | `agent` (+ `agent-egress`) | Microsoft Agent Framework 1.28, OllamaSharp, MCP SDK client | AI assistant with a deterministic controller; local model `gemma4:e4b` in host Ollama | reach anything but Gateway, Keycloak and Ollama |
| **Keycloak** | `keycloak` | Keycloak 26.8 (optimized image) | Users, roles, clients, token exchange, device sign-in, service accounts | |
| **OPA** | `opa` | Open Policy Agent 1.23 | Stateless policy decisions from a versioned bundle | accept policy or data writes |
| **Vault** | `vault` | HashiCorp Vault 2.2, Raft storage | Static secrets (KV v2), dynamic database logins, native audit log | serve anyone but the Broker role and operators |
| **PostgreSQL** | `postgres`, `inventory-db` | PostgreSQL 19 | Platform database (Governance + Broker schemas), Keycloak database; separate synthetic target database | |
| **Observability** | `jaeger`, `prometheus`, `loki`, `grafana` | Jaeger 2.23, Prometheus 3.16, Loki 3.7, Grafana 13 | Traces, metrics, logs, dashboards, alerts — diagnostic only | grant authority or serve as evidence |
| **Operator tooling** | host | Python 3.13+, `cryptography` | `scripts/manage.py`: provisioning, Vault custody, policy activation, enrollment, checkpoints, backups, scenarios | run inside any container |

Two more containers run only on demand: `governance-migrate` and `broker-migrate` (database migrations,
Compose profile `ops`).

## 3. Communication contracts

All service-to-service traffic is HTTPS with certificates from the project's own certificate authority, and
every call carries an OAuth access token whose **audience** names the receiving service.

### Gateway → Governance (internal API on `https://governance:8443`)

| Route | Purpose |
|---|---|
| `POST /internal/v1/discovery` | personalized tool catalog for the calling user |
| `POST /internal/v1/invocations` | a governed tool call (with optional clarification answer and submission key) |
| `POST /internal/v1/operations/status` | task / operation status for its owner |
| `POST /internal/v1/operations/cancel` | cancel an operation for its owner |
| `POST /internal/v1/resources/read` | read a platform resource |
| `POST /internal/v1/evidence` | report ingress observations (rejected protocol version, failed authentication) |

Each call has the Gateway's workload token (audience `governance-service`, `azp=mcp-gateway`) in
`Authorization` and the user's **subject evidence** token in `X-Subject-Token` (see
[identity-and-delegation.md](identity-and-delegation.md)).

### Governance ↔ Broker (owner contracts)

| Direction | Route | Purpose |
|---|---|---|
| Governance → Broker | `POST /internal/v1/executions` | submit an authority id |
| Governance → Broker | `GET /internal/v1/executions/{id}`, `GET …/by-authority/{id}` | execution status |
| Governance → Broker | `POST /internal/v1/executions/{id}/cancel` | request cancellation |
| Governance → Broker | `POST /internal/v1/executions/{id}/reconcile` | receipt-based reconciliation |
| Governance → Broker | `POST /internal/v1/metadata/observe` | observe upstream tool definitions |
| Governance → Broker | `GET /internal/v1/audit/head` | Broker audit chain head |
| Broker → Governance | `POST /internal/v1/authorities/resolve` | fetch the bound intent of an authority |
| Broker → Governance | `POST /internal/v1/authorities/consume` | single admission |
| Broker → Governance | `POST /internal/v1/commitments` | per-attempt dispatch commitment |

### Humans → Governance (management API on `https://localhost:9443`)

Delegations, approvals, registry administration, policy activation, audit investigation and reconciliation
— each behind a specific realm role. Full reference: [management-api.md](management-api.md).

### Broker → protected servers

Plain MCP (`tools/call`, `tools/list`) with a fresh client per dispatch. `operations-mcp` uses MCP revision
2026-07-28 and receives an API key as a bearer token; `inventory-mcp` uses 2025-11-25 and receives a
per-call database login in `X-Target-Credential`.

## 4. Data ownership

| Owner | Database schemas | Main records |
|---|---|---|
| Governance (`governance_owner`) | `registry`, `policy`, `delegation`, `approval`, `governance` | tools and trust, policy releases and the security gate, delegations, approvals, invocations, authorities, commitments, Governance audit chain |
| Broker (`broker_owner`) | `execution`, `credential_lifecycle` | executions, attempts, transitions, Broker audit chain, credential leases |
| Keycloak | `keycloak` database | identities and clients |
| Vault | Raft volume | secrets, leases, Vault configuration |
| Synthetic target | `inventory` database (separate instance) | items and adjustments |

No service reads another owner's tables; the Broker and Governance exchange data only through the HTTP
contracts above. Details: [data-and-persistence.md](data-and-persistence.md).

## 5. Trust boundaries

| Boundary | What crosses it | What is checked |
|---|---|---|
| Client → Gateway | untrusted MCP requests | token signature, issuer, audience `mcp-gateway`, lifetime, `typ`, human principal, protocol revision, Origin, rate limit; incoming trace context is ignored |
| Gateway → Governance | requests on behalf of a user | Gateway workload token + Keycloak-issued subject evidence; Governance never trusts identity fields in the body |
| Governance → Broker | authority id only | the Broker resolves and re-verifies recipient, digest, expiry, interlock, current identity, fresh policy, approval binding |
| Broker → protected servers | one scoped call | a credential issued by Vault just for this execution |
| Agent → anything | network traffic | iptables default-deny: only Gateway, Keycloak and host Ollama |
| Operator → platform | custody and administration | operator files on the host; management API with the operator's own token and role |

The host machine and its administrator are trusted (see [security-model.md](security-model.md)).

## 6. Cross-cutting mechanisms

| Mechanism | Where | Purpose |
|---|---|---|
| **Security gate** | `policy.security_gate` row | orders restrictive changes before admissions (reader/writer lock) |
| **Recovery interlock** | `deploy/.operator/interlock/state.json`, read-only mount | blocks protected progression during restore/recovery |
| **Canonical JSON + SHA-256** | `SecureMcp.Contracts` | stable digests for intents and audit events |
| **Transactional audit** | `append_audit_event` functions | evidence written in the same transaction as the change |
| **Health endpoints** | every .NET service | `/health/live`, `/health/ready`, `/health/security` |
| **Safe errors** | every .NET service | generic error responses; details only in logs |
| **Telemetry** | OpenTelemetry + Serilog | traces, metrics, logs without secrets or user identifiers as labels |

## 7. Deployment view

```mermaid
flowchart TB
    subgraph Host["Windows host (trusted)"]
        OL[Ollama :11434<br/>gemma4:e4b]
        MG[manage.py<br/>operator tooling]
        subgraph Docker["Docker Desktop: project secure-mcp-governance"]
            subgraph Edge["published on 127.0.0.1 only"]
                GW[gateway :7443]
                KC[keycloak :8443]
                GVm[governance :9443]
                GF[grafana :3000]
                JU[jaeger UI :16686]
            end
            BR[broker]
            VA[vault]
            OP[opa]
            PG[(postgres)]
            OMS[operations-mcp]
            IMS[inventory-mcp]
            IDB[(inventory-db)]
            PR[prometheus]
            LK[loki]
            EG[agent-egress<br/>iptables] --- AG[agent]
        end
    end
    AG -. "only allowed path" .-> OL
    MG -. "HTTPS on loopback, docker compose" .-> Edge
```

One Docker Compose project with 14 long-running platform containers, the agent and its egress-filter
container (Compose profile `agent`), two one-shot migration jobs, and 35 purpose-specific networks, of
which 29 are internal (no route out). Only five endpoints are published,
and only on `127.0.0.1`. Details: [deployment-and-network-security.md](deployment-and-network-security.md).

## 8. Startup order

```mermaid
flowchart LR
    I[init: secrets, CA, realm] --> D[postgres, inventory-db]
    D --> K[keycloak]
    D --> V[vault: init / unseal / configure]
    K --> V
    O[opa: initial bundle, gate closed] --> M
    V --> M[migrations]
    M --> S[protected servers, broker, governance, gateway]
    S --> P[policy activation: gate opens]
    P --> E[tool enrollment]
```

`python scripts/manage.py bootstrap` performs these steps; see [setup-guide.md](setup-guide.md).

## Where to go next

| Question | Document |
|---|---|
| What exactly happens when a tool is called? | [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md) |
| Why this structure? | [design-decisions.md](design-decisions.md) |
| Which security properties hold, and how do we know? | [security-model.md](security-model.md), [verification-evidence.md](verification-evidence.md) |
| Where is the code? | [codebase-guide.md](codebase-guide.md) |
