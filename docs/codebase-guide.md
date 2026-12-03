# Codebase guide

> **In plain words:** a map of the repository for someone opening it for the first time: what each folder
> and project is for, where a tool call travels through the code, which files to read first, and how to make
> common changes such as adding a tool.

## 1. Top level

```text
.
├── src/                      .NET 10 services and libraries (solution: SecureMcpGovernance.slnx)
├── tests/                    .NET unit and integration tests, Python tooling tests
├── policy/                   OPA policy source (Rego, data, tests) and bundle manifest
├── deploy/                   Docker Compose files, Dockerfiles, per-service configuration
├── scripts/                  host-side operator tooling: manage.py + the secmcp_ops package
├── docs/                     this documentation and the architecture decision records (docs/adr/)
├── .agents/                  instructions for AI coding assistants working in this repository
├── INITIAL_PROMPT.md         the original project specification
├── AGENTS.md, CLAUDE.md      engineering rules for contributors (testing, documentation, comments)
├── Directory.Build.props     shared build settings (net10.0, nullable, warnings as errors, analyzers)
├── Directory.Packages.props  central NuGet version pins
├── global.json               SDK version and the Microsoft Testing Platform test runner
├── .gitattributes            LF line endings for files that are read inside Linux containers
└── .gitignore                excludes secrets, certificates, keys, evidence, backups, build output
```

Generated folders that never appear in Git: `deploy/secrets/`, `deploy/certs/`, `deploy/.runtime/`,
`deploy/.operator/`, `evidence/`, `backups/`, `policy/dist/`, `TestResults/`, `.venv/`, `bin/`, `obj/`.

## 2. `src/` — the services

```mermaid
flowchart LR
    GW[SecureMcp.Gateway] --> C[SecureMcp.Contracts]
    GOV[SecureMcp.Governance] --> C
    BR[SecureMcp.Broker] --> C
    GW --> SD[SecureMcp.ServiceDefaults]
    GOV --> SD
    BR --> SD
    OPS[ProtectedServers.Operations] --> SD
    INV[ProtectedServers.Inventory] --> SD
    AG[SecureMcp.Agent] --> SD
    SD --> C
```

Arrows point from a project to the project it references. No service references another service: they talk
only over HTTP contracts. The Agent uses only the shared hosting conventions and talks to the platform over
MCP, like any external client.

| Project | Role | Start reading at |
|---|---|---|
| `SecureMcp.Contracts` | shared, dependency-free contracts between Governance and Broker | `Canonical/CanonicalJson.cs` (canonical JSON), `Intent/OperationIntent.cs` (intent and digest), `Audit/AuditChain.cs` (hash chain), `V1/*` (internal HTTP contracts and outcome names) |
| `SecureMcp.ServiceDefaults` | the hosting conventions every service uses | `Hosting/ServiceHosting.cs` (logging, OpenTelemetry, TLS listeners, health, safe error responses), `Hosting/RecoveryInterlock.cs`, `Security/*` (JWT validation, local CA trust, service tokens, caller requirements) |
| `SecureMcp.Gateway` | the MCP server clients talk to | `Program.cs` (request pipeline), `Mcp/GovernedHandlers.cs` (tools, resources, Tasks, clarification), `Mcp/ProtocolProfile.cs` (revisions), `Governance/GovernanceGatewayClient.cs` (calls to Governance) |
| `SecureMcp.Governance` | decisions, approvals, authorities, registry, audit (modular monolith) | `Modules/Operations/InvocationCoordinator.cs` (a tool call arrives), `Modules/Operations/ExecutionProgression.cs` (authority and dispatch), `Workers/LifecycleWorker.cs` (approved work, expiry), `Api/InternalEndpoints.cs`, `Api/ManagementEndpoints.cs` |
| `SecureMcp.Broker` | the only component that executes | `Execution/ExecutionPipeline.cs` (verify → credential → admit → commit → dispatch → classify), `Credentials/VaultCredentialProvider.cs`, `Upstream/ProtectedMcpInvoker.cs`, `Execution/RecoveryWorker.cs`, `Execution/EvidenceServices.cs` (reconciliation, metadata observation) |
| `SecureMcp.ProtectedServers.Operations` | synthetic workload server | `WorkloadTarget.cs` (state, receipts, fault modes), `Program.cs` (MCP tools; `observe` and `fault` commands used by scenarios) |
| `SecureMcp.ProtectedServers.Inventory` | synthetic inventory server | `Program.cs` (logs in to the inventory database with the per-call credential the Broker passes) |
| `SecureMcp.Agent` | the demonstration AI agent | `Controller/AgentController.cs` (validation, budgets, truthful reporting), `Mcp/GovernedMcpSession.cs`, `Identity/DeviceLogin.cs`, `AgentMetrics.cs` |

### Governance modules

| Module | Responsibility |
|---|---|
| `Registry` | tool records, contract revisions, trust states (`ToolContract.cs` validates schemas, maps arguments, projects results) |
| `Discovery` | personalized tool lists |
| `Policy` | builds OPA input (`PolicyInputBuilder.cs`) and interprets the answer fail-closed (`OpaPolicyClient.cs`) |
| `Approvals` | approval requests and reviewer decisions |
| `Authority` | issue, resolve and consume single-use authorities; `ApplicabilityChecker.cs` re-checks the world before issuance |
| `Gate` | the security gate (shared lock for admissions, exclusive for restrictions) |
| `Delegation` | agent delegations |
| `Identity` | current-identity lookups in Keycloak |
| `Operations` | invocation intake, clarification, progression, status projection, the `platform.*` tools |
| `Execution` | the HTTP client toward the Broker |
| `Administration` | registry administration and policy activation |
| `Resources` | the read-only MCP resources (guidance documents) |

### Following one tool call through the code

| Lifecycle step ([governed-invocation-lifecycle.md](governed-invocation-lifecycle.md)) | Code |
|---|---|
| 1. Gateway admits the request | `Gateway/Program.cs` → `Mcp/GovernedHandlers.cs` |
| 2. intent binding | `Governance/Modules/Operations/InvocationCoordinator.cs`, `Registry/ToolContract.cs`, `Contracts/Intent/OperationIntent.cs` |
| 3. policy decision | `Governance/Modules/Policy/*`, `policy/securemcp/invocation.rego` |
| 4. approval | `Governance/Modules/Approvals/ApprovalService.cs`, `policy/securemcp/review.rego` |
| 5. authority | `Governance/Modules/Authority/AuthorityService.cs`, `Modules/Operations/ExecutionProgression.cs` |
| 6. Broker verification and dispatch | `Broker/Execution/ExecutionPipeline.cs`, `Broker/Credentials/VaultCredentialProvider.cs`, `Broker/Upstream/ProtectedMcpInvoker.cs` |
| 7. effect classification | `Broker/Execution/ExecutionPipeline.cs` |
| 8. status for the client | `Governance/Modules/Operations/OperationProjector.cs`, `Gateway/Mcp/GovernedHandlers.cs` |
| audit at every step | `Governance/Persistence/GovernanceAudit.cs`, `Broker/Persistence/BrokerAudit.cs`, `Contracts/Audit/AuditChain.cs` |

## 3. `tests/`

| Project | Contents |
|---|---|
| `SecureMcp.UnitTests` | `Contracts/` (canonical encoding, intent digest), `Governance/` (tool contracts, policy interpretation), `ServiceDefaults/` (interlock), `Agent/` (controller) |
| `SecureMcp.IntegrationTests` | `PostgresFixture.cs` (PostgreSQL 19 container with the real role script and migrations), audit evidence, authority consumption, outcome recording, Broker persistence |
| `python/` | operator tooling: chain and checkpoint verification, backup encryption, statistics |

Every test is described in [test-reference.md](test-reference.md).

## 4. `policy/`

| File | Content |
|---|---|
| `securemcp/invocation.rego` | invocation and dispatch decisions (decision contract v1) |
| `securemcp/review.rego` | reviewer eligibility |
| `securemcp/delegation.rego` | whether a delegation may be created |
| `securemcp/lifecycle.rego` | discovery visibility and related documents |
| `securemcp/meta.rego` | readiness: reports the loaded bundle revision |
| `securemcp/common.rego` | shared helpers |
| `securemcp/authz.rego` | who may query OPA's API (token hashes; nobody may write) |
| `securemcp/config/data.json` | roles, reviewer scope, prohibitions, numeric constraints |
| `securemcp/invocation_test.rego` | the 18 policy tests |
| `.manifest` | bundle roots `securemcp` and `system`; decision contract version 1 |

## 5. `deploy/`

| Path | Content |
|---|---|
| `compose*.yaml`, `.env` | the Compose project split by concern ([deployment-and-network-security.md](deployment-and-network-security.md)) |
| `images/dotnet.Dockerfile` | one multi-stage Dockerfile that publishes any single .NET project onto a chiseled runtime image |
| `images/agent-egress/` | Alpine + iptables egress filter for the agent |
| `images/keycloak/` | pre-built (optimized) Keycloak image so its root filesystem can be read-only |
| `config/<service>/` | configuration per service, the registry document, the realm template, Grafana provisioning, agent fixtures |

## 6. `scripts/`

`manage.py` is the single operator entry point; each subcommand is a thin wrapper over a `secmcp_ops`
module:

| Module | Responsibility |
|---|---|
| `provisioning.py` | secrets, CA and certificates, realm rendering, OPA token hashes, interlock, signing key |
| `vault.py` | initialize, unseal, configure, operator login, root revocation |
| `policy.py` | bundle build, test, controlled activation |
| `governance.py`, `identity.py`, `http.py` | management API client, scripted sign-in of test users (PKCE, device approval), HTTPS client that trusts only the project CA |
| `keycloak_admin.py` | realm client-scope reconciliation |
| `mcp_client.py` | independent MCP wire client (2026-07-28 and 2025-11-25) |
| `agent_runner.py` | runs the real agent container for a fixture |
| `checkpoints.py` | independent audit-chain verification and signed checkpoints |
| `backup.py` | backup, restore, restore drill, recovery completion |
| `observability.py` | dashboard and alert generation and validation |
| `perf.py` | the performance profile |
| `scenarios/` | runner framework (`framework.py`), the catalogue (`catalogue.py`), evidence packages (`evidence.py`) |

## 7. Building

```powershell
dotnet build SecureMcpGovernance.slnx
```

```powershell
python scripts/manage.py build
```

The first builds and tests locally; the second builds every container image with pinned base images.

## 8. Common changes

### Add a tool to an existing protected server

1. Implement the tool in the protected server (for example `ProtectedServers.Operations/Program.cs`).
2. Add a tool entry with a contract revision to `deploy/config/governance/registry.json`: exposed name,
   upstream name, flat input schema with `additionalProperties: false`, argument mapping, resource argument,
   baseline risk, retry safety, credential profile and result projection.
3. Grant it to a role in `policy/securemcp/config/data.json`; add policy tests for the new rules.
4. `python scripts/manage.py policy-test`, then `policy-activate`.
5. Rebuild and restart the server, then `python scripts/manage.py enroll` (provision → observation → trust
   approval → enable).
6. Add a scenario if the tool brings a new kind of risk.

### Change who may do what

Edit `policy/securemcp/config/data.json` (and the Rego rules if the logic changes), extend
`invocation_test.rego`, run `policy-test` and `policy-activate`.

### Add a protected server

Add a service to `deploy/compose.protected.yaml` with its own internal network to the Broker, a credential
profile in Vault and the registry, a `Broker:Upstreams` entry, and a `servers` entry in the registry
document. Then enroll as above.

## 9. Conventions

* .NET: nullable reference types, warnings as errors, latest analyzers; no XML documentation comments.
* Every important file starts with a short comment that says why it exists and how it fits in.
* Every security decision path fails closed and returns a stable reason code.
* No HTTP call is made inside a database transaction; audit evidence is appended inside the transaction it
  describes.
* Outcome names are a closed set (`Contracts/V1`); an unknown value is never treated as success.
