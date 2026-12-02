# Secure MCP Tool Governance & Execution Control Plane

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white)
![MCP](https://img.shields.io/badge/MCP-2026--07--28-000000)
![Microsoft Agent Framework](https://img.shields.io/badge/Agent%20Framework-1.28-5C2D91)
![Ollama](https://img.shields.io/badge/Ollama-gemma4%3Ae4b-000000?logo=ollama&logoColor=white)
![Keycloak](https://img.shields.io/badge/Keycloak-26.8-4D4D4D?logo=keycloak&logoColor=white)
![OPA](https://img.shields.io/badge/OPA-1.23-7D9199?logo=openpolicyagent&logoColor=white)
![Vault](https://img.shields.io/badge/Vault-2.2-FFEC6E?logo=vault&logoColor=black)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-19-4169E1?logo=postgresql&logoColor=white)
![Docker Compose](https://img.shields.io/badge/Docker%20Compose-v2-2496ED?logo=docker&logoColor=white)
![OpenTelemetry](https://img.shields.io/badge/OpenTelemetry-1.21-000000?logo=opentelemetry&logoColor=white)
![Jaeger](https://img.shields.io/badge/Jaeger-2.23-66CFE3)
![Prometheus](https://img.shields.io/badge/Prometheus-3.16-E6522C?logo=prometheus&logoColor=white)
![Grafana](https://img.shields.io/badge/Grafana-13-F46800?logo=grafana&logoColor=white)
![Loki](https://img.shields.io/badge/Loki-3.7-F46800)
![Python](https://img.shields.io/badge/Python-3.13%2B-3776AB?logo=python&logoColor=white)
![xUnit](https://img.shields.io/badge/xUnit-v3-5E2A84)
![Testcontainers](https://img.shields.io/badge/Testcontainers-4.17-2CA5E0)

A governed control plane for Model Context Protocol (MCP) tools. AI agents and other MCP clients call tools
through a **virtual MCP server**; every call is tied to a real human identity, authorized by policy at
call time, approved by a human when the risk is high, executed by a separate **execution boundary** that
re-verifies everything and holds the credentials, and recorded in **tamper-evident audit evidence**.

## Why it exists

Connecting an AI agent directly to MCP servers gives the model the power of whatever those servers can do.
Prompt injection, an over-eager model or a stolen token can then change real systems. This project shows,
end to end and runnable on one machine, how to keep that power behind identity, policy, human review,
just-in-time credentials and honest outcome reporting — without trusting the model.

## Main features

* **Gateway (virtual MCP server):** OAuth-protected Streamable HTTP, MCP 2026-07-28 with Tasks and
  requester clarification (MRTR), 2025-11-25 compatibility, personalized tool catalogs, rate limiting.
* **Governance:** tool registry with trust states and drift quarantine, agent delegation, OPA policy with
  risk escalation, human approval bound to the exact operation, single-use execution authority, verified
  policy activation behind a security gate.
* **Execution Broker:** independent verification, just-in-time Vault credentials (static keys and dynamic
  database logins revoked after use), single admission and per-attempt commitment, effect classification,
  explicit uncertainty and receipt-based reconciliation — never blind retries.
* **Demonstration agent:** Microsoft Agent Framework with a local Gemma 4 model in Ollama, wrapped in a
  deterministic controller and an egress-filtered network namespace.
* **Evidence:** per-owner hash-chained audit appended transactionally, signed checkpoints, operation
  investigation, encrypted and signed backups with replay-safe restore and an external recovery interlock.
* **Operations:** one hardened Docker Compose project with 35 purpose-specific networks, OpenTelemetry,
  Jaeger, Prometheus, Loki and Grafana with six dashboards and eight alerts.

## Architecture at a glance

```mermaid
flowchart LR
    Agent[Agent / MCP client] -->|MCP + user token| Gateway
    Gateway -->|subject evidence| Governance
    Governance -->|decisions| OPA
    Governance -->|authority id| Broker
    Broker -->|verify / consume / commit| Governance
    Broker -->|JIT credential| Vault
    Broker -->|scoped call| Servers[Protected MCP servers]
    Gateway & Governance & Broker -->|identity| Keycloak
    Governance & Broker --> PostgreSQL[(PostgreSQL)]
```

Details: [docs/architecture.md](docs/architecture.md) and
[docs/governed-invocation-lifecycle.md](docs/governed-invocation-lifecycle.md).

## Quick start

Prerequisites: Docker Desktop with Compose v2, Python 3.13+, and (for the agent only) Ollama on the host
with `gemma4:e4b` pulled. Full instructions: [docs/setup-guide.md](docs/setup-guide.md).

```powershell
python -m venv .venv
```

```powershell
.venv\Scripts\Activate.ps1
```

```powershell
pip install -r scripts/requirements.txt
```

```powershell
python scripts/manage.py bootstrap
```

`bootstrap` generates local secrets and certificates, builds the images, starts the stack, initializes and
configures Vault, migrates the databases, activates the policy and enrolls the tools.

| Endpoint | URL |
|---|---|
| MCP Gateway | `https://localhost:7443/mcp` |
| Keycloak (issuer) | `https://keycloak.localhost:8443/realms/secure-mcp` |
| Management API | `https://localhost:9443` |
| Grafana | `https://localhost:3000` (sign in as `erin`) |
| Jaeger | `http://localhost:16686` |

Synthetic test users (`alice`, `bob`, `carol`, `dave`, `erin`, `mallory`) and their generated passwords are
in `deploy/secrets/test-users.json`; the local CA is `deploy/certs/ca/ca.crt`.

## Test and verify

```powershell
python scripts/manage.py scenarios run --suite smoke
```

```powershell
dotnet test --project tests/SecureMcp.UnitTests/SecureMcp.UnitTests.csproj
```

```powershell
dotnet test --project tests/SecureMcp.IntegrationTests/SecureMcp.IntegrationTests.csproj
```

```powershell
python -m unittest discover -s tests/python
```

```powershell
python scripts/manage.py policy-test
```

Suites `security`, `faults`, `agent` and `all` cover identity, authorization, approvals, replay,
protocol, drift, faults, network containment, credential disclosure, audit integrity and real-model
behavior. See [docs/testing-strategy.md](docs/testing-strategy.md).

## Stop and clean up

```powershell
python scripts/manage.py stop
```

```powershell
python scripts/manage.py down
```

`down` keeps data volumes; `python scripts/manage.py reset --confirm secure-mcp-governance` deletes all
platform state. After a host restart, `python scripts/manage.py up` starts the stack and unseals Vault.

## Important limitations

* Local, single-host deployment with synthetic users and targets; not production-ready as is
  ([docs/production-considerations.md](docs/production-considerations.md)).
* The agent's allowed Ollama port also exposes Ollama's management API; telemetry backends are
  unauthenticated; some MCP SDK APIs used for Tasks are experimental. These and other items are listed in
  [docs/limitations-and-open-decisions.md](docs/limitations-and-open-decisions.md).
* The local model is persuadable (it proposed a prohibited production restart under prompt injection);
  the platform denies such requests, but model behavior itself is not a control.

## Documentation

All documentation is indexed in [docs/README.md](docs/README.md). Architectural decision records are in
[docs/adr/](docs/adr/).
