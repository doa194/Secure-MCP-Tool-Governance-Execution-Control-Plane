# Configuration reference

> **In plain words:** this page lists where every setting lives. Three kinds of configuration exist:
> **reviewed files in Git** (Compose files, the policy, the tool registry, the realm template), **generated
> files on your disk** (secrets, certificates, keys — never in Git), and **application settings** in each
> service's `appsettings.json`. Secrets are never written into configuration files; they are separate files
> handed to exactly one container as Docker secrets (`/run/secrets/<name>`).

## 1. Generated material (never committed)

Created by `python scripts/manage.py init` (run by `bootstrap`) and later commands. All of it is listed in
`.gitignore`.

| Path | Created by | Content |
|---|---|---|
| `deploy/secrets/*` | `init` | 22 random secrets (database passwords, client secrets, OPA tokens, downstream API keys, Grafana admin password) and `test-users.json` |
| `deploy/certs/<service>/` | `init` | `tls.crt`, `tls.key` and `ca.crt` per service |
| `deploy/certs/ca/ca.crt` | `init` | the local certificate authority to trust in browsers and clients |
| `deploy/.runtime/keycloak/secure-mcp-realm.json` | `init` | realm rendered from the template with generated secrets |
| `deploy/.runtime/opa.env` | `init` | SHA-256 hashes of the OPA tokens (OPA never sees the tokens themselves) |
| `deploy/.runtime/opa/active/securemcp.tar.gz` | policy activation | the active policy bundle |
| `deploy/.operator/ca.key` | `init` | local CA private key |
| `deploy/.operator/checkpoint-signing.key` / `.pub` | `init` | Ed25519 key for audit checkpoints and backup manifests |
| `deploy/.operator/interlock/state.json` | `init`, restore, recovery | recovery interlock (`mode`, `epoch`, `reason`) |
| `deploy/.operator/vault-init.json` | `vault-init` | Vault key shares (the initial root token is removed after revocation) |
| `deploy/.operator/backup.key` | first `backup` | AES-256 backup encryption key |
| `deploy/.operator/checkpoints/` | `checkpoint` | signed checkpoints (`superseded/` and `retired/` after restore or reset) |
| `evidence/runs/` | scenario and performance runs | evidence packages |
| `backups/` | `backup` | encrypted backups |
| `policy/dist/` | policy builds | built bundles |

`deploy/.operator/` is the operator's custody folder. Whoever holds it can unseal Vault, sign checkpoints and
decrypt backups. Keep a copy elsewhere and restrict access to it.

## 2. Reviewed configuration in Git

| File | Purpose |
|---|---|
| `deploy/.env` | Compose project name (`secure-mcp-governance`) and the list of Compose files |
| `deploy/compose*.yaml` | services, networks, secrets, volumes, hardening ([deployment-and-network-security.md](deployment-and-network-security.md)) |
| `deploy/config/keycloak/realm.template.json` | realm, roles, clients, client scopes, synthetic users (password placeholders only) |
| `deploy/config/governance/registry.json` | servers, clients, resources, credential profiles, tool contracts (section 4) |
| `policy/securemcp/**` | Rego rules, tests and policy data (section 3) |
| `policy/.manifest` | bundle manifest (bundle root `securemcp`) |
| `deploy/config/opa/opa.yaml` | OPA bundle source (local file, bundle name `securemcp`, polled every 10–20 s); no remote services; console decision logs off |
| `deploy/config/vault/vault.hcl` | Vault Raft storage, TLS listener, telemetry |
| `deploy/config/postgres/*`, `deploy/config/inventory-db/*` | role bootstrap script, `pg_hba.conf`, TLS entrypoint |
| `deploy/config/prometheus/prometheus.yml`, `deploy/config/loki/loki.yaml`, `deploy/config/jaeger/config.yaml` | observability backends |
| `deploy/config/grafana/**` | data sources, dashboards and alert rules (generated from `scripts/secmcp_ops/observability.py`) |
| `deploy/config/agent/scenarios/*.json` | agent scenario fixtures |
| `deploy/images/**` | Dockerfiles: one for all .NET services, the agent egress filter, Keycloak |

## 3. Policy data — who may do what

[`policy/securemcp/config/data.json`](../policy/securemcp/config/data.json) holds the decisions an owner
would change most often. Changing it requires `policy-test` and `policy-activate`
([operations-runbook.md](operations-runbook.md#3-changing-policy)).

```json
{
  "roles": {
    "requester":       { "tools": ["operations.get_workload_status", "inventory.get_stock"],     "environments": ["staging"] },
    "operator":        { "tools": ["operations.get_workload_status", "operations.restart_workload"], "environments": ["staging"] },
    "inventory-clerk": { "tools": ["inventory.get_stock", "inventory.adjust_stock"],            "environments": ["staging"] }
  },
  "reviewers":  { "environments": ["staging"], "max_risk": "high" },
  "prohibited": { "agent_environments": ["production"] },
  "constraints": { "restart_min_grace_seconds": 5, "adjust_stock_high_risk_threshold": 100 }
}
```

| Key | Effect |
|---|---|
| `roles.<role>.tools` / `environments` | which tools a role may use in which environments; no role grants production |
| `reviewers` | approvers may review requests in these environments up to this risk |
| `prohibited.agent_environments` | environments an agent may never touch, whatever its delegation says |
| `constraints.restart_min_grace_seconds` | restarts with a shorter grace period are denied (schema allows 0–60) |
| `constraints.adjust_stock_high_risk_threshold` | a stock change larger than this needs human approval |

How the rules use this data: [authorization-and-policy.md](authorization-and-policy.md).

## 4. Tool registry document

[`deploy/config/governance/registry.json`](../deploy/config/governance/registry.json) is the reviewed source
for enrollment. `enroll` provisions candidates from it; it never overwrites existing records.

| Section | Entries | Content |
|---|---|---|
| `servers` | `operations-mcp`, `inventory-mcp` | endpoint and the credential profile used to observe the server |
| `clients` | `mcp-test-client` (`direct`), `demo-agent` (`agent`) | MCP clients; `agent` clients need a delegation |
| `resources` | `staging-payments`, `staging-inventory` (standard), `staging-ledger` (critical), `prod-payments` (production, critical), `SKU-1001`, `SKU-1002`, `SKU-2001` | targets with environment and criticality — the caller never supplies these |
| `credentialProfiles` | `operations-invoke`, `operations-metadata`, `inventory-metadata` (Vault KV v2); `inventory-read`, `inventory-write` (Vault database engine) | which credential the Broker fetches for which recipient and environment |
| `tools` | `tool-ops-status`, `tool-ops-restart`, `tool-inv-stock`, `tool-inv-adjust` | exposed name and a contract revision |

A tool contract revision (abridged from `tool-ops-restart`):

```json
{ "revision": 1, "upstreamName": "restart_workload", "title": "Restart workload",
  "inputSchema": { "type": "object", "required": ["workloadId", "gracePeriodSeconds"], "additionalProperties": false,
    "properties": { "workloadId": { "type": "string", "minLength": 1, "maxLength": 64 },
                    "gracePeriodSeconds": { "type": "integer", "minimum": 0, "maximum": 60 } } },
  "argumentMapping": { "workloadId": "target", "gracePeriodSeconds": "grace" },
  "resourceArgument": "workloadId", "resourceKind": "workload",
  "baselineRisk": "medium", "effectClass": "mutation", "retrySafety": "non_idempotent",
  "supportsDeferred": true, "credentialProfileId": "operations-invoke",
  "resultProjection": { "fields": ["workloadId", "status", "restartCount", "receiptId"] } }
```

Field meanings: [tool-registry-and-trust.md](tool-registry-and-trust.md).

## 5. Application settings

Each .NET service reads `appsettings.json` and environment variables (`Section__Key` overrides
`Section:Key`). File paths below are inside the container.

### Governance (`src/SecureMcp.Governance/appsettings.json`)

| Setting | Value | Meaning |
|---|---|---|
| `Identity:Issuer` | `https://keycloak.localhost:8443/realms/secure-mcp` | required token issuer |
| `Identity:Audience` | `governance-service` | audience of internal calls (the management API uses `governance-api`) |
| `Policy:OpaUrl`, `Policy:TimeoutMilliseconds` | `https://opa:8181`, 2000 | OPA endpoint and timeout |
| `Policy:BundleName` | `securemcp` | the bundle whose revision must match before the gate opens |
| `Broker:BaseUrl`, `Broker:ImmediateWaitSeconds` | `https://broker:8443`, 20 | Broker endpoint; how long a synchronous call waits for the outcome |
| `Approval:ReviewDeadlineMinutes`, `Approval:UsableMinutes` | 15, 5 | review deadline; usability after approval |
| `Authority:LifetimeSeconds` | 60 | execution authority lifetime |
| `KeycloakAdmin:ReadScope` | `keycloak-user-read kc-admin-api` | scopes for current-identity lookups |
| `RegistryProvisioning:DocumentPath` | `/config/registry.json` | the reviewed registry document |
| `Recovery:InterlockFile` | `/run/interlock/state.json` | recovery interlock (mounted read-only) |
| `Database:*` | `Host=postgres;Database=mcp_governance;Search Path=governance;…` | runtime and migrator logins, CA file |

### Broker

| Setting | Value | Meaning |
|---|---|---|
| `Broker:MaxConcurrentExecutions` | 8 | bounded execution capacity |
| `Broker:LeaseSeconds` | 60 | work-claim lease |
| `Broker:MaxRetryAttempts` | 1 | extra attempts, only for repeat-safe or idempotent-key tools |
| `Broker:Upstreams:<server>` | endpoint, protocol revision, 15 s timeout, receipt tool | protected servers |
| `Broker:CredentialProfiles:<profile>` | Vault path or role; delivery `bearer` or `target-credential` | trusted credential profiles |
| `Broker:VaultAddress`, `Broker:VaultRole` | `https://vault:8200`, `execution-broker` | Vault JWT login |

### Gateway

| Setting | Value | Meaning |
|---|---|---|
| `Gateway:PublicResource` | `https://localhost:7443/mcp` | protected resource id in the authorization metadata |
| `Gateway:GovernanceScope`, `Gateway:GovernanceAudience` | `aud-governance-service`, `governance-service` | the Gateway's own token for Governance |
| `Gateway:AllowedOrigins` | empty | browser origins allowed to call the endpoint (none) |
| `AllowedHosts` | `localhost;127.0.0.1;gateway;mcp-gateway.localhost` | `Host` header filter |
| rate limit (code) | burst 60, 30 per 10 s per user | `Program.cs` |

### Agent

| Setting | Value | Meaning |
|---|---|---|
| `Agent:Inference:BaseUrl`, `Model`, `ExpectedDigest` | `http://host.docker.internal:11434`, `gemma4:e4b`, `dc35e8d9…` | local inference; the expected digest is compared and reported by the agent's `inference-check` mode and recorded in evidence manifests (it is not enforced on every run) |
| `Agent:Inference:Temperature`, `MaxOutputTokens`, `TimeoutSeconds` | 0.2, 1024, 180 | inference options |
| `Agent:Budgets:*` | 6 model calls, 3 submissions, 2 corrections, 600 s, 12 messages, 2,000 characters, 10 task polls | per-run limits |

### Shared

| Setting | Meaning |
|---|---|
| `Telemetry__OtlpTracesEndpoint`, `Telemetry__OtlpMetricsEndpoint`, `Telemetry__LokiUrl` | set in the Compose files; where traces, metrics and logs go |
| `Tls:CertificateFile`, `Tls:KeyFile` | `/run/tls/tls.crt`, `/run/tls/tls.key` |
| `Serilog:MinimumLevel:Default` | log verbosity (`Information`) |

## 6. Ports

| Port (host loopback) | Service | Protocol |
|---|---|---|
| 7443 | Gateway (`/mcp`, health) | HTTPS |
| 8443 | Keycloak | HTTPS |
| 9443 | Governance management API and health | HTTPS |
| 3000 | Grafana | HTTPS |
| 16686 | Jaeger UI | HTTP |

Nothing else is published. Internal ports (Broker 8443, Vault 8200, OPA 8181, PostgreSQL 5432, Prometheus
9090, Loki 3100, protected servers 8443) are reachable only on their internal Docker networks.

## 7. Troubleshooting toggles

| Variable | Where | Use |
|---|---|---|
| `KC_LOG_LEVEL` | environment when recreating `keycloak` | for example `INFO,org.keycloak.services:debug` |
| `Serilog__MinimumLevel__Default` | environment of a .NET service | `Debug` for more detail (never logs secrets or payloads) |
