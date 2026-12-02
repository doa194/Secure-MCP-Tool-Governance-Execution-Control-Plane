# Configuration reference

Where each setting lives, which files are generated, and which values matter for security. Secrets are
never in configuration files: they are files under `deploy/secrets/` delivered as Docker secrets
(`/run/secrets/<name>`).

## Generated material (never committed)

| Path | Created by | Content |
|---|---|---|
| `deploy/secrets/*` | `manage.py init` | 22 random secrets (database passwords, client secrets, OPA tokens, downstream API keys, Grafana admin) and `test-users.json` |
| `deploy/certs/<service>/` | `init` | `tls.crt`, `tls.key`, `ca.crt` per service; `deploy/certs/ca/ca.crt` |
| `deploy/.runtime/keycloak/secure-mcp-realm.json` | `init` | realm rendered from the template with secrets |
| `deploy/.runtime/opa.env` | `init` | SHA-256 hashes of the OPA tokens |
| `deploy/.runtime/opa/active/securemcp.tar.gz` | policy activation | the active policy bundle |
| `deploy/.operator/ca.key` | `init` | local CA private key |
| `deploy/.operator/checkpoint-signing.key/.pub` | `init` | Ed25519 key for audit checkpoints and backup manifests |
| `deploy/.operator/interlock/state.json` | `init`, restore, recovery | recovery interlock |
| `deploy/.operator/vault-init.json` | `vault-init` | Vault key shares (initial root token removed after revocation) |
| `deploy/.operator/backup.key` | first `backup` | AES-256 backup encryption key |
| `deploy/.operator/checkpoints/` | `checkpoint` | signed checkpoints |
| `evidence/runs/`, `backups/`, `policy/dist/` | scenario runs, backups, policy builds | evidence packages, encrypted backups, built bundles |

## Version-controlled configuration

| File | Purpose |
|---|---|
| `deploy/.env` | Compose project name and file list |
| `deploy/compose*.yaml` | services, networks, secrets, hardening |
| `deploy/config/keycloak/realm.template.json` | realm, roles, clients, scopes, users (password placeholders) |
| `deploy/config/governance/registry.json` | servers, clients, resources, credential profiles, tool contracts |
| `deploy/config/opa/opa.yaml` | OPA bundle source and logging |
| `deploy/config/vault/vault.hcl` | Vault storage, listener, telemetry |
| `deploy/config/postgres/*`, `deploy/config/inventory-db/*` | role bootstrap, `pg_hba.conf`, TLS entrypoint |
| `deploy/config/prometheus/prometheus.yml`, `loki/loki.yaml`, `jaeger/config.yaml` | observability backends |
| `deploy/config/grafana/**` | data sources, dashboards, alert rules (generated), plugins |
| `deploy/config/agent/scenarios/*.json` | agent scenario fixtures |
| `policy/securemcp/**`, `policy/.manifest` | policy source and bundle manifest |

## Application settings (`appsettings.json`)

Each .NET service reads `appsettings.json` and environment variables (`Section__Key`).

### Governance

| Setting | Default | Meaning |
|---|---|---|
| `Identity:Issuer` | `https://keycloak.localhost:8443/realms/secure-mcp` | required token issuer |
| `Identity:Audience` | `governance-service` | internal API audience (`governance-api` for the management API) |
| `Policy:OpaUrl`, `Policy:TimeoutMilliseconds` | `https://opa:8181`, 2000 | OPA endpoint and timeout |
| `Broker:BaseUrl`, `Broker:ImmediateWaitSeconds` | `https://broker:8443`, 20 | Broker endpoint; how long a synchronous call waits for the outcome |
| `Approval:ReviewDeadlineMinutes`, `Approval:UsableMinutes` | 15, 5 | review deadline; usability after approval |
| `Authority:LifetimeSeconds` | 60 | execution authority lifetime |
| `KeycloakAdmin:ReadScope` | `keycloak-user-read kc-admin-api` | scopes for current-identity lookups |
| `Recovery:InterlockFile` | `/run/interlock/state.json` | recovery interlock |
| `Database:*` | `Host=postgres;…;GSS Encryption Mode=Disable` | connection (runtime and migrator logins, CA file) |

### Broker

| Setting | Default | Meaning |
|---|---|---|
| `Broker:MaxConcurrentExecutions` | 8 | bounded execution capacity |
| `Broker:LeaseSeconds` | 60 | work claim lease |
| `Broker:MaxRetryAttempts` | 1 | extra attempts for repeat-safe / idempotent-key tools |
| `Broker:Upstreams:<server>` | endpoint, protocol version, 15 s timeout, receipt tool | protected servers |
| `Broker:CredentialProfiles:<profile>` | Vault path or role, delivery (`bearer` / `target-credential`) | trusted credential profiles |
| `Broker:VaultAddress`, `VaultRole` | `https://vault:8200`, `execution-broker` | Vault login |

### Gateway

| Setting | Default | Meaning |
|---|---|---|
| `Gateway:PublicResource` | `https://localhost:7443/mcp` | protected resource identifier in auth metadata |
| `Gateway:GovernanceScope`, `GovernanceAudience` | `aud-governance-service`, `governance-service` | token exchange target |
| `Gateway:AllowedOrigins` | empty | browser origins allowed to call the endpoint |
| `AllowedHosts` | `localhost;127.0.0.1;gateway;mcp-gateway.localhost` | host header filter |

### Agent

| Setting | Default | Meaning |
|---|---|---|
| `Agent:Inference:BaseUrl`, `Model`, `ExpectedDigest` | `http://host.docker.internal:11434`, `gemma4:e4b`, `dc35e8d9…` | local inference |
| `Agent:Inference:Temperature`, `MaxOutputTokens`, `TimeoutSeconds` | 0.2, 1024, 180 | inference options |
| `Agent:Budgets:*` | 6 model calls, 3 submissions, 2 corrections, 600 s, 12 messages, 2,000 chars, 10 task polls | run budgets |

### Shared telemetry and TLS

`Telemetry__OtlpTracesEndpoint`, `Telemetry__OtlpMetricsEndpoint` and `Telemetry__LokiUrl` are set in the
Compose files; `Tls:CertificateFile`/`KeyFile` point at `/run/tls`. `Serilog:MinimumLevel` controls log
verbosity.

## Infrastructure toggles

| Variable | Where | Use |
|---|---|---|
| `KC_LOG_LEVEL` | environment when recreating `keycloak` | e.g. `INFO,org.keycloak.services:debug` for troubleshooting |
