# Deployment and network security

The whole platform is one Docker Compose project (`secure-mcp-governance`) assembled from several files in
[`deploy/`](../deploy). This page explains the files, the network layout, the hardening baseline and what is
published on the host.

## Compose files

`deploy/.env` sets `COMPOSE_PROJECT_NAME` and `COMPOSE_FILE`, so every `docker compose` command run **from
inside `deploy/`** merges the files below (Compose resolves `COMPOSE_FILE` relative to the working
directory; `scripts/manage.py` takes care of this):

| File | Content |
|---|---|
| `compose.yaml` | project name |
| `compose.networks.yaml` | 35 networks |
| `compose.secrets.yaml` | 22 Docker secrets read from `deploy/secrets/` |
| `compose.persistence.yaml` | `postgres`, `inventory-db` |
| `compose.security.yaml` | `keycloak` (custom optimized image), `opa`, `vault` |
| `compose.applications.yaml` | `governance`, `broker`, `gateway`, one-shot `governance-migrate` / `broker-migrate` (profile `ops`) |
| `compose.protected.yaml` | `operations-mcp`, `inventory-mcp` |
| `compose.observability.yaml` | `jaeger`, `prometheus`, `loki`, `grafana` |
| `compose.agent.yaml` | `agent-egress`, `agent` (profile `agent`) |

All third-party images are pinned by digest (for example `postgres:19.0@sha256:4ea9…`). First-party .NET
images are built from one multi-stage Dockerfile ([`deploy/images/dotnet.Dockerfile`](../deploy/images/dotnet.Dockerfile))
that publishes a single project onto the chiseled ASP.NET 10 runtime (no shell, non-root user 1654).

## Networks

Every network exists for one communication purpose and lists exactly the services that need it. All are
`internal: true` (no route to the host or internet) except the agent's inference network and the five
publication networks. Fixed `/24` subnets in `10.213.0.0/16` avoid address-pool exhaustion.

| Purpose | Networks |
|---|---|
| Agent | `agent_ingress_net` (→ gateway), `agent_identity_net` (→ keycloak), `agent_inference_net` (→ host Ollama, egress-filtered) |
| Control plane | `governance_net` (gateway → governance), `broker_control_net` (governance ↔ broker) |
| Identity | `gw_identity_net`, `gov_identity_net`, `broker_identity_net`, `vault_identity_net`, `grafana_identity_net` |
| Policy | `gov_policy_net`, `broker_policy_net` |
| Data | `gov_db_net`, `broker_db_net`, `identity_db_net` |
| Credentials | `vault_net` (broker → vault), `vault_target_net` (vault → inventory-db) |
| Execution | `exec_ops_net` (broker → operations-mcp), `exec_inv_net` (broker → inventory-mcp), `inv_target_net` (inventory-mcp → inventory-db) |
| Telemetry | one push network per producer (`tel_gateway_net`, `tel_governance_net`, `tel_broker_net`, `tel_ops_net`, `tel_inv_net`), `tel_agent_net` (scrape of the agent), `tel_backend_net` (Grafana → backends), `scrape_opa_net`, `scrape_vault_net`, `scrape_keycloak_net` |
| Host publication | `edge_keycloak_net`, `edge_gateway_net`, `edge_governance_net`, `edge_grafana_net`, `edge_jaeger_net` |

Telemetry networks are per producer so that sending telemetry never makes two application workloads
network neighbours.

## Published ports (host loopback only)

| URL | Service |
|---|---|
| `https://localhost:7443/mcp` | MCP Gateway |
| `https://keycloak.localhost:8443` | Keycloak (also `https://localhost:8443`) |
| `https://localhost:9443` | Governance management API and health |
| `https://localhost:3000` | Grafana |
| `http://localhost:16686` | Jaeger UI |

Every binding is `127.0.0.1` (scenario NET-02). The Broker, Vault, OPA, databases, protected servers,
Prometheus and Loki are not published at all.

## Hardening baseline

| Control | Applied to |
|---|---|
| `read_only: true` root filesystem with small `tmpfs` mounts | all services |
| `cap_drop: [ALL]` | all services; PostgreSQL adds back `CHOWN`, `DAC_OVERRIDE`, `FOWNER`, `SETGID`, `SETUID` for its entrypoint; `agent-egress` adds `NET_ADMIN`, `NET_RAW` |
| `no-new-privileges` | all services |
| non-root users | all application images (uid 1654) and most infrastructure images |
| memory, CPU and PID limits | all services |
| no Docker socket, no host paths except read-only config/cert mounts and operator-owned interlock directory | all services |
| bounded local log driver (`max-size`, `max-file`) | all services |

Scenario NET-03 inspects every running container for privileged mode, Docker socket mounts, writable root
filesystems and missing capability drops.

## Agent egress filter

`agent-egress` ([`deploy/images/agent-egress/egress.sh`](../deploy/images/agent-egress/egress.sh)) resolves
the Gateway, Keycloak and `host.docker.internal`, then installs `OUTPUT` default DROP with exceptions for
loopback, established connections, Docker DNS (127.0.0.11), `gateway:8443`, `keycloak:8443` and the Ollama
port 11434; inbound only TCP 9464 (metrics scrape). IPv6 is dropped entirely. If any rule fails the script
exits and the agent never starts (its `depends_on` requires the egress container to be healthy). Scenario
NET-01 probes 19 destinations from inside the agent's namespace with a non-root, capability-free probe
container, including same-host pairs (`keycloak:8443` allowed vs `keycloak:9000` blocked) that prove the
packet filter, not just name resolution, enforces the policy.

## TLS everywhere

`manage.py init` creates a local CA (key in `deploy/.operator/ca.key`) and per-service ECDSA P-256
certificates with subject/authority key identifiers (required by strict X.509 verifiers). Every service
endpoint uses TLS except these plain-HTTP endpoints, which exist only on internal networks: Jaeger,
Prometheus and Loki, Keycloak's management port 9000 (health and metrics), the agent's metrics endpoint and
the operations server's fault-control port (bound to the container's own loopback). Clients verify against
the project CA only.
