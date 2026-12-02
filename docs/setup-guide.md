# Setup guide

This guide takes a fresh checkout to a running, verified platform. All commands run from the repository
root in PowerShell (on Linux/macOS use the equivalent shell syntax for the virtual environment).

## Prerequisites

| Requirement | Verified with | Notes |
|---|---|---|
| Docker Desktop (Linux containers) with Compose v2 | Docker 29.10, Compose 5.8, WSL2 backend | about 8 GB memory for the containers |
| Python 3.13 or newer | 3.15.2 | host-side tooling only |
| Ollama running on the host | 0.40.19 | model `gemma4:e4b` already pulled (`ollama pull gemma4:e4b`); listening on `127.0.0.1:11434` |
| .NET SDK 10.0.404 | 10.0.404 | only for building and testing outside Docker |
| Free loopback ports | | 7443, 8443, 9443, 3000, 16686 |

Only the demonstration agent needs Ollama; the rest of the platform runs without it.

## 1. Python environment

```powershell
python -m venv .venv
```

```powershell
.venv\Scripts\Activate.ps1
```

```powershell
pip install -r scripts/requirements.txt
```

## 2. Preflight

```powershell
python scripts/manage.py preflight
```

Checks Docker, Compose, the Python packages, Ollama and the model, and the ports.

## 3. Bootstrap

```powershell
python scripts/manage.py bootstrap
```

`bootstrap` runs, in order:

1. `init` — creates `deploy/secrets/` (random passwords, client secrets, API keys, test-user passwords),
   the local CA and service certificates (`deploy/certs/`), the rendered Keycloak realm and OPA token hashes
   (`deploy/.runtime/`), the recovery interlock and the checkpoint signing key (`deploy/.operator/`);
2. `build` — builds all images (the first build downloads pinned base images and NuGet packages);
3. starts PostgreSQL, the inventory database, Keycloak, Vault, OPA and observability, with an initial
   policy bundle loaded but the security gate **closed**, and reconciles Keycloak client-scope assignments
   (the realm import does not apply references to Keycloak's built-in `kc-admin-api` scope);
4. initializes Vault (key shares to `deploy/.operator/vault-init.json`), unseals and configures it, then
   revokes the root token;
5. runs the database migrations;
6. starts the protected servers, Broker, Governance and Gateway;
7. activates the policy (the gate opens only after OPA reports the registered revision);
8. enrolls the tools (provision → Broker observation → trust approval → enable).

On the reference host a complete `bootstrap` from an empty state takes about 4 minutes when the images
are already built (the first image build adds several minutes). Generated files are excluded from Git. Keep `deploy/.operator/` safe: it holds the Vault key shares, the CA
key, the checkpoint signing key and (after the first backup) the backup encryption key.

## 4. Verify

```powershell
python scripts/manage.py status
```

```powershell
python scripts/manage.py scenarios run --suite smoke
```

The smoke suite runs 9 end-to-end scenarios (reads, a Medium-risk Task, a High-risk approval, idempotent
adjustment, both protocol revisions, clarification, a prohibited target and audit verification) and writes
an evidence package to `evidence/runs/`.

## 5. Use it

| What | Where |
|---|---|
| MCP endpoint | `https://localhost:7443/mcp` (OAuth: issuer `https://keycloak.localhost:8443/realms/secure-mcp`, client `mcp-test-client`, PKCE, redirect `http://127.0.0.1:8765/callback`) |
| Management API | `https://localhost:9443/api/v1/...` (client `governance-cli`); see [management-api.md](management-api.md) |
| Grafana | `https://localhost:3000` (sign in as `erin`) |
| Jaeger | `http://localhost:16686` |
| Test users and passwords | `deploy/secrets/test-users.json` |
| Local CA to trust in a browser or client | `deploy/certs/ca/ca.crt` |

Run the demonstration agent as described in [demonstration-agent.md](demonstration-agent.md).

## After a host or Docker restart

Containers restart automatically, but Vault comes back **sealed**:

```powershell
python scripts/manage.py up
```

`up` starts everything in dependency order and unseals Vault with the stored shares. Until then, protected
work fails closed (credential acquisition is refused).

## Stop and clean up

| Goal | Command |
|---|---|
| Stop containers, keep everything | `python scripts/manage.py stop` |
| Remove containers and networks, keep data volumes | `python scripts/manage.py down` |
| Delete **all** platform state (volumes) | `python scripts/manage.py reset --confirm secure-mcp-governance` |

`reset` keeps generated secrets, certificates, keys and backups. Material that belonged to the deleted
state is retired (moved, not deleted): the Vault custody file (`vault-init.<time>.retired.json`), the active
policy bundle (`deploy/.runtime/opa/retired/`) and the signed audit checkpoints
(`deploy/.operator/checkpoints/retired/`). A following `bootstrap` starts from empty databases. Built images
remain; remove them with Docker if needed.