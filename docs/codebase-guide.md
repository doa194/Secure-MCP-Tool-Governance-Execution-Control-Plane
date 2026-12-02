# Codebase guide

A map of the repository for someone opening it for the first time.

```text
.
├── src/                      .NET 10 services and libraries (solution: SecureMcpGovernance.slnx)
├── tests/                    .NET unit and integration tests, Python tooling tests
├── policy/                   OPA policy source (Rego, data, tests) and bundle manifest
├── deploy/                   Docker Compose files, images, service configuration
├── scripts/                  trusted host-side operations tooling (manage.py + secmcp_ops)
├── docs/                     documentation and architectural decision records (docs/adr)
├── Directory.Build.props     shared build settings (net10.0, nullable, warnings as errors)
├── Directory.Packages.props  central NuGet version pins
└── global.json               SDK version and Microsoft Testing Platform runner
```

## `src/`

| Project | Role | Notable files |
|---|---|---|
| `SecureMcp.Contracts` | shared contracts used by Governance and Broker | `Canonical/CanonicalJson.cs` (RFC 8785 subset), `Intent/OperationIntent.cs` (bound intent + digest), `Audit/AuditChain.cs`, `V1/*Contracts.cs` |
| `SecureMcp.ServiceDefaults` | hosting conventions | `Hosting/ServiceHosting.cs` (Serilog, OpenTelemetry, TLS listeners, health, safe errors), `Hosting/RecoveryInterlock.cs`, `Security/*` (JWT validation, local CA trust, workload tokens, caller requirements) |
| `SecureMcp.Gateway` | MCP Gateway | `Program.cs` (pipeline, MCP server setup), `Mcp/GovernedHandlers.cs` (tools, resources, Tasks, MRTR), `Mcp/ProtocolProfile.cs`, `Governance/GovernanceGatewayClient.cs` (token exchange + internal calls) |
| `SecureMcp.Governance` | Governance Service | `Modules/*` (Registry, Discovery, Delegation, Policy, Approvals, Authority, Gate, Operations, Identity, Resources, Administration, Execution client), `Persistence/*` (DbContext, entities, audit, migrations), `Workers/LifecycleWorker.cs`, `Api/InternalEndpoints.cs`, `Api/ManagementEndpoints.cs` |
| `SecureMcp.Broker` | Execution Broker | `Execution/ExecutionPipeline.cs` (verification → credential → admission → dispatch → effect), `Execution/RecoveryWorker.cs`, `Execution/EvidenceServices.cs` (reconciliation, metadata observation), `Credentials/VaultCredentialProvider.cs`, `Upstream/ProtectedMcpInvoker.cs` |
| `SecureMcp.ProtectedServers.Operations` | synthetic operations MCP server | `WorkloadTarget.cs` (state, receipts, fault modes), `Program.cs` (tools; `observe` and `fault` CLI for scenarios) |
| `SecureMcp.ProtectedServers.Inventory` | synthetic inventory MCP server | `Program.cs` (per-call database login from the Broker) |
| `SecureMcp.Agent` | demonstration agent | `Controller/AgentController.cs` (controller and proposal validation), `Mcp/GovernedMcpSession.cs`, `Identity/DeviceLogin.cs`, `AgentMetrics.cs` |

Each important file starts with a short comment explaining why it exists and how it fits in.

## `tests/`

| Project | Contents |
|---|---|
| `SecureMcp.UnitTests` | Contracts, Governance (tool contract, policy interpretation), ServiceDefaults (interlock), Agent (controller) |
| `SecureMcp.IntegrationTests` | `PostgresFixture.cs` (PostgreSQL 19 container with the real role script and migrations), audit evidence, authority consumption, outcome recording, Broker persistence |
| `python/` | operator tooling tests (chain and checkpoint verification, backup encryption) |

## `policy/`

`securemcp/*.rego` (invocation, discovery, review, delegation, meta, `system.authz`), `securemcp/config/data.json`,
`securemcp/invocation_test.rego`, `.manifest` (roots `securemcp`, `system`). Built bundles go to `policy/dist/`
(not committed).

## `deploy/`

Compose files (`compose*.yaml`, `.env`), `images/` (shared .NET Dockerfile, optimized Keycloak image,
agent egress filter), `config/` (per-service configuration, registry document, realm template, Grafana
provisioning, agent scenario fixtures). Generated `secrets/`, `certs/`, `.runtime/` and `.operator/` are not
committed.

## `scripts/`

`manage.py` is the single operator entry point. `secmcp_ops/` modules:

| Module | Responsibility |
|---|---|
| `provisioning.py` | secrets, CA and certificates, realm rendering, OPA token hashes, interlock, signing key |
| `vault.py` | init, unseal, configuration, operator login, root revocation |
| `policy.py` | bundle build, test, controlled activation |
| `governance.py`, `identity.py`, `http.py` | management API client, scripted test-user sign-in (PKCE, device approval), HTTPS client |
| `keycloak_admin.py` | realm client-scope reconciliation |
| `mcp_client.py` | independent MCP wire client (2026-07-28 and 2025-11-25) |
| `agent_runner.py` | runs the real agent for a fixture |
| `checkpoints.py` | independent audit-chain verification and signed checkpoints |
| `backup.py` | backup, restore, restore drill, recovery completion |
| `observability.py` | dashboard and alert generation and validation |
| `perf.py` | performance profile |
| `scenarios/` | runner framework, catalogue, evidence packages |

## Conventions

* .NET: nullable enabled, warnings as errors, analyzers at latest level, no XML documentation comments.
* Every security decision path fails closed and returns a stable reason code.
* No HTTP call inside a database transaction; evidence is appended inside the transaction it describes.
