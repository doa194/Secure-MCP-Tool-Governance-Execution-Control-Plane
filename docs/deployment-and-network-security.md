# Deployment and network security

> **In plain words:** everything runs as one Docker Compose project on one computer. Each pair of
> components that needs to talk gets its own private network, and nothing else can join it. Only five
> addresses are reachable from the host, and only from the host itself. Every container runs with the
> fewest rights possible.

## 1. Compose files

`deploy/.env` sets `COMPOSE_PROJECT_NAME` and `COMPOSE_FILE`. Docker Compose commands run **from inside
`deploy/`** merge these files (Compose resolves `COMPOSE_FILE` relative to the working directory;
`scripts/manage.py` handles this automatically):

| File | Content |
|---|---|
| `compose.yaml` | project name |
| `compose.networks.yaml` | 35 networks with fixed subnets |
| `compose.secrets.yaml` | 22 Docker secrets read from `deploy/secrets/` |
| `compose.persistence.yaml` | `postgres`, `inventory-db` |
| `compose.security.yaml` | `keycloak` (custom optimized image), `opa`, `vault` |
| `compose.applications.yaml` | `governance`, `broker`, `gateway`; one-shot `governance-migrate`, `broker-migrate` (profile `ops`) |
| `compose.protected.yaml` | `operations-mcp`, `inventory-mcp` |
| `compose.observability.yaml` | `jaeger`, `prometheus`, `loki`, `grafana` |
| `compose.agent.yaml` | `agent-egress`, `agent` (profile `agent`) |

## 2. Images

| Image | Base | Size (reference host) |
|---|---|---|
| `secure-mcp/governance:local` | chiseled ASP.NET 10 runtime (no shell, non-root 1654) | 201 MB |
| `secure-mcp/broker:local` | same | 201 MB |
| `secure-mcp/gateway:local` | same | 192 MB |
| `secure-mcp/operations-mcp:local` | same | 191 MB |
| `secure-mcp/inventory-mcp:local` | same | 193 MB |
| `secure-mcp/agent:local` | same | 197 MB |
| `secure-mcp/agent-egress:local` | Alpine 3.22 + iptables | 27 MB |
| `secure-mcp/keycloak:26.8.2` | Keycloak 26.8.2, pre-built (optimized) so the root filesystem can be read-only | 756 MB |

All .NET images come from one multi-stage Dockerfile ([`deploy/images/dotnet.Dockerfile`](../deploy/images/dotnet.Dockerfile))
that publishes a single project; an image never contains another service's code. Third-party images are
pinned by digest:

| Image | Version |
|---|---|
| PostgreSQL | `postgres:19.0@sha256:4ea94de5…` |
| Vault | `hashicorp/vault:2.2.2@sha256:dfa48c2f…` |
| Keycloak (base) | `quay.io/keycloak/keycloak:26.8.2@sha256:7e66a96e…` |
| OPA | `openpolicyagent/opa:1.23.0-static@sha256:5eda3af0…` |
| Jaeger | `jaegertracing/jaeger:2.23.0@sha256:38238299…` |
| Prometheus | `prom/prometheus:v3.16.0@sha256:e0498764…` |
| Grafana | `grafana/grafana:13.0.12@sha256:28476aa8…` |
| Loki | `grafana/loki:3.7.11@sha256:4c86f2ad…` |
| .NET SDK / runtime | `sdk:10.0.404-noble@sha256:046c6df6…`, `aspnet:10.0.9-noble-chiseled@sha256:f820c4fb…` |
| Alpine | `alpine:3.22@sha256:49340b34…` |

## 3. Networks

Every network exists for one communication purpose and lists exactly the services that need it. 29 are
`internal: true` (no route to the host or the internet). The six others are the agent's inference network
(filtered by the egress container) and the five publication networks. Subnets are fixed `/24` blocks in
`10.213.0.0/16`.

| Purpose | Network | Members |
|---|---|---|
| Agent → Gateway | `agent_ingress_net` | agent-egress (agent), gateway |
| Agent → Keycloak | `agent_identity_net` | agent-egress, keycloak |
| Agent → host Ollama | `agent_inference_net` (not internal; egress-filtered) | agent-egress |
| Gateway → Governance | `governance_net` | gateway, governance |
| Governance ↔ Broker | `broker_control_net` | governance, broker |
| Services → Keycloak | `gw_identity_net`, `gov_identity_net`, `broker_identity_net`, `vault_identity_net`, `grafana_identity_net` | one service each + keycloak |
| Services → OPA | `gov_policy_net`, `broker_policy_net` | governance / broker + opa |
| Services → PostgreSQL | `gov_db_net`, `broker_db_net`, `identity_db_net` | governance / broker / keycloak + postgres |
| Broker → Vault | `vault_net` | broker, vault |
| Vault → target DB | `vault_target_net` | vault, inventory-db |
| Broker → protected servers | `exec_ops_net`, `exec_inv_net` | broker + operations-mcp / inventory-mcp |
| inventory-mcp → target DB | `inv_target_net` | inventory-mcp, inventory-db |
| Telemetry push | `tel_gateway_net`, `tel_governance_net`, `tel_broker_net`, `tel_ops_net`, `tel_inv_net` | one producer each + jaeger, prometheus, loki |
| Agent metrics scrape | `tel_agent_net` | agent-egress (agent), prometheus |
| Grafana → backends | `tel_backend_net` | grafana, prometheus, loki, jaeger |
| Infrastructure scrapes | `scrape_opa_net`, `scrape_vault_net`, `scrape_keycloak_net` | prometheus + one target each |
| Host publication | `edge_keycloak_net`, `edge_gateway_net`, `edge_governance_net`, `edge_grafana_net`, `edge_jaeger_net` | one published service each |

Telemetry networks are per producer so that sending telemetry never makes two application services
network neighbors.

## 4. Published endpoints (host loopback only)

| URL | Service |
|---|---|
| `https://localhost:7443/mcp` | MCP Gateway |
| `https://keycloak.localhost:8443` (also `https://localhost:8443`) | Keycloak |
| `https://localhost:9443` | Governance management API and health |
| `https://localhost:3000` | Grafana |
| `http://localhost:16686` | Jaeger UI |

Every binding is `127.0.0.1` (scenario NET-02). The Broker, Vault, OPA, databases, protected servers,
Prometheus and Loki are not published.

## 5. Container hardening

Recorded on the running platform:

| Container | User | Read-only root | Capabilities | Memory | PIDs |
|---|---|---|---|---|---|
| gateway | 1654 | yes | none | 384 MB | 128 |
| governance | 1654 | yes | none | 512 MB | 192 |
| broker | 1654 | yes | none | 512 MB | 192 |
| operations-mcp / inventory-mcp | 1654 | yes | none | 192 MB | 96 |
| keycloak | 1000 | yes | none | 1 GB | 512 |
| opa | 1000 | yes | none | 128 MB | 64 |
| vault | vault | yes | none | 384 MB | 128 |
| jaeger | 10001 | yes | none | 512 MB | 128 |
| prometheus | nobody | yes | none | 512 MB | 128 |
| loki | 10001 | yes | none | 384 MB | 128 |
| grafana | 472 | yes | none | 256 MB | 128 |
| postgres / inventory-db | entrypoint drops to `postgres` | yes | CHOWN, DAC_OVERRIDE, FOWNER, SETGID, SETUID | 768 / 256 MB | 256 / 128 |
| agent-egress | root (iptables) | yes | NET_ADMIN, NET_RAW | 32 MB | 16 |

All containers: `no-new-privileges`, all capabilities dropped first, not privileged, no Docker socket, small
`tmpfs` mounts for temporary files, bounded `local` log driver. Mounted host paths are read-only
configuration and certificates, plus the operator-owned interlock directory (read-only). Scenario NET-03
inspects every running container against this baseline.

## 6. Agent egress filter

[`deploy/images/agent-egress/egress.sh`](../deploy/images/agent-egress/egress.sh) resolves `gateway`,
`keycloak` and `host.docker.internal`, then installs:

| Chain | Rules |
|---|---|
| `OUTPUT` (policy DROP) | loopback; established/related; Docker DNS 127.0.0.11:53; `gateway:8443`; `keycloak:8443`; host Ollama port 11434; everything else logged and dropped |
| `INPUT` (policy DROP) | loopback; established/related; TCP 9464 (metrics scrape) |
| `FORWARD` | DROP |
| IPv6 | all chains DROP |

If any rule cannot be installed, the script exits and the agent never starts (the agent depends on the
egress container being healthy). Scenario NET-01 probes 19 destinations from inside the agent's namespace
with a non-root, capability-free probe container, including same-host pairs (`keycloak:8443` allowed vs
`keycloak:9000` blocked) that prove the filter — not just name resolution — enforces the policy.

## 7. TLS

`python scripts/manage.py init` creates a local certificate authority (key in `deploy/.operator/ca.key`) and
per-service ECDSA P-256 certificates with subject and authority key identifiers (required by strict X.509
verifiers such as Python 3.13+). Every service endpoint uses TLS except these plain-HTTP endpoints, which
exist only on internal networks or loopback: Jaeger, Prometheus and Loki, Keycloak's management port 9000
(health and metrics), the agent's metrics endpoint and the operations server's fault-control port (bound to
the container's own loopback). Clients verify against the project CA only.

## 8. Secrets delivery

Bootstrap credentials (database passwords, client secrets, OPA tokens, downstream API keys, Grafana admin
password) are files in `deploy/secrets/`, delivered as Docker secrets and mounted only into the container
that owns them (`/run/secrets/<name>`). Downstream credentials are **not** mounted into the Broker: it obtains
them from Vault per execution. The protected servers receive only the key they validate.
