# Architecture

This document explains how the platform is put together: which components exist, what each one is
responsible for, which trust boundaries separate them and how a governed tool call travels through them.
For the step-by-step lifecycle of one call see [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md);
for the reasoning behind the structure see [design-decisions.md](design-decisions.md).

## The problem the architecture solves

AI agents (and other MCP clients) can call tools that change real systems. A plain MCP server executes
whatever a connected client asks for. This platform puts a **governed control plane** between MCP clients
and the protected MCP servers so that every call is:

* tied to a validated human identity (and, for agents, to an explicit delegation),
* authorized by policy at the moment of the call, with risk classification and human approval when needed,
* executed only by a separate execution boundary that re-verifies everything and holds the credentials,
* recorded in tamper-evident audit evidence, with honest reporting of uncertain outcomes.

## Components

```mermaid
flowchart LR
    subgraph Clients
        A[Demonstration agent<br/>Agent Framework + Ollama]
        C[Direct MCP client<br/>e.g. scenario client]
    end
    subgraph Control["Governed control plane"]
        G[MCP Gateway<br/>virtual MCP server]
        GV[Governance Service<br/>registry, policy, risk,<br/>approvals, authority, audit]
        B[Execution Broker<br/>verification, credentials,<br/>dispatch, effects]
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
    G -- internal contract --> GV
    GV -- owner contract --> B
    B -- authority resolve / consume / commit --> GV
    GV --> O
    B --> O
    G --> K
    GV --> K
    B --> K
    B --> V
    V --> ID
    GV --> P
    B --> P
    B -- MCP + scoped credential --> OM
    B -- MCP + scoped credential --> IM
    IM --> ID
```

| Component | Runs as | Responsibility | Never does |
|---|---|---|---|
| **MCP Gateway** (`src/SecureMcp.Gateway`) | `gateway`, host `https://localhost:7443/mcp` | Virtual MCP server for clients: OAuth-protected Streamable HTTP, protocol profile, Tasks, clarification (MRTR), rate limiting, Origin checks. Exchanges the user token for Governance-audience subject evidence. | Execute tools, hold downstream credentials, decide policy |
| **Governance Service** (`src/SecureMcp.Governance`) | `governance`, management API `https://localhost:9443` | Modular monolith: tool registry and trust, discovery, delegation, policy coordination with OPA, risk, human approvals, immutable intent, single-use execution authority, operation status, platform resources, Governance audit stream, lifecycle worker. | Contact protected servers or read their credentials |
| **Execution Broker** (`src/SecureMcp.Broker`) | `broker`, internal only | Independent verification of every authority, just-in-time credentials from Vault, single admission, dispatch commitment, protected MCP dispatch, effect classification, result projection, credential cleanup, recovery and receipt-based reconciliation, Broker audit stream. | Accept requests from clients or the Gateway |
| **Protected MCP servers** (`src/SecureMcp.ProtectedServers.*`) | `operations-mcp`, `inventory-mcp`, internal only | Representative synthetic targets with real effects (restart counters, stock rows) and receipt tools for reconciliation. | Trust anything but the Broker's scoped credential |
| **Demonstration agent** (`src/SecureMcp.Agent`) | `agent` (Compose profile `agent`) | One Agent Framework agent backed by host-native Ollama (`gemma4:e4b`), wrapped in a deterministic controller. | Reach anything except Gateway, Keycloak and Ollama |
| **Keycloak 26.8** | `keycloak`, `https://keycloak.localhost:8443` | Users, roles, clients, token exchange, device sign-in, service accounts. | |
| **OPA 1.23** | `opa`, internal only | Stateless decision point for invocation, discovery, delegation and reviewer eligibility policy. | Accept policy or data writes over its API |
| **Vault 2.2** | `vault`, internal only | Static protected credentials (KV v2), dynamic database credentials, Vault audit log. | Issue anything to anyone except the Broker's JWT role (and operators) |
| **PostgreSQL 19** | `postgres` | One platform database (`mcp_governance`) with separately owned Governance and Broker schemas, plus a separate Keycloak database. | |
| **Observability** | `jaeger`, `prometheus`, `loki`, `grafana` | Traces, metrics, logs, dashboards and alerts. Diagnostic only, never authority or evidence. | |

## Trust boundaries

1. **Client → Gateway.** Untrusted input. Tokens are validated (issuer, audience `mcp-gateway`, signature,
   lifetime, `typ`), the principal must be human (`principal_type`), incoming trace context is ignored and
   requests are rate limited per subject.
2. **Gateway → Governance.** The Gateway sends two tokens: its own workload token (audience
   `governance-service`) and a token-exchanged *subject evidence* token proving which user is calling.
   Governance trusts neither the request body's identity claims nor the client.
3. **Governance → Broker.** Governance submits only an authority id. The Broker resolves the bound intent
   from Governance with its own workload token and re-verifies recipient, digest, expiry, current identity,
   current policy and approval before anything else.
4. **Broker → protected servers.** Only the Broker is on the execution networks, and only the Broker can
   obtain the credentials the servers accept.
5. **Operator → platform.** Host-side Python tooling (`scripts/manage.py`) holds the custody material
   (Vault key shares, CA key, checkpoint signing key, backup key) and uses the management API with the
   signed-in operator's own token.

Network-level isolation enforces the same boundaries: 35 purpose-specific Docker networks, internal by
default (see [deployment-and-network-security.md](deployment-and-network-security.md)).

## How the pieces cooperate

* **Single source of decisions.** Governance owns every decision record and authority; the Broker owns
  every execution record. Neither writes the other's tables (separate database owner roles).
* **Ordered security transitions.** A platform-wide *security gate* row orders restrictive changes
  (revocation, disablement, quarantine, policy activation, cancellation) against authority admission and
  dispatch commitment. Restrictions take it exclusively, admissions take it shared.
* **Recovery interlock.** A small state file outside the database (`deploy/.operator/interlock/state.json`,
  mounted read-only) blocks protected progression during restore or recovery.
* **Evidence.** Each owner appends to its own hash-chained audit stream inside the same transaction as the
  state change it records; operator tooling signs checkpoints of both chains.

## Where to go next

| Question | Document |
|---|---|
| What happens, step by step, when a tool is called? | [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md) |
| Why is it built this way? | [design-decisions.md](design-decisions.md) |
| Which security properties hold, and how? | [security-model.md](security-model.md) |
| How do I run it? | [setup-guide.md](setup-guide.md) |
| Where is the code? | [codebase-guide.md](codebase-guide.md) |
