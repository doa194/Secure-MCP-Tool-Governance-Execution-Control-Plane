# Setup guide

> **In plain words:** this guide takes a fresh copy of the repository to a running, verified platform on
> one computer. One command (`bootstrap`) creates all secrets and certificates, builds the images, starts
> 14 containers in the right order, initializes the vault, prepares the databases, activates the policy and
> registers the tools. On the reference laptop this takes about 4 minutes when the images are already built.

All commands run from the **repository root** in PowerShell on Windows. On Linux or macOS use the equivalent
shell syntax (`source .venv/bin/activate` instead of `.venv\Scripts\Activate.ps1`).

## 1. Prerequisites

| Requirement | Reference version | Why it is needed |
|---|---|---|
| Docker Desktop (Linux containers, WSL2 backend on Windows) with Compose v2 | Docker 29.10.1, Compose 5.8.1 | runs every platform component |
| About 8 GB of memory for Docker | the platform uses about 2 GB at rest; builds and Keycloak start-up need more | |
| Python 3.13 or newer | 3.15.2 | host-side operator tooling (`scripts/manage.py`), scenarios, tests |
| Ollama on the host, listening on `127.0.0.1:11434`, with `gemma4:e4b` pulled | Ollama 0.40.19 | the demonstration agent's model; **also checked by `preflight`, which `bootstrap` runs first** |
| .NET SDK 10.0.404 | 10.0.404 | only to build or test outside Docker (`dotnet test`) |
| Free loopback ports | | 7443 (Gateway), 8443 (Keycloak), 9443 (Governance), 3000 (Grafana), 16686 (Jaeger) |

The model is never downloaded by the platform's tools. Pull it yourself once:

```powershell
ollama pull gemma4:e4b
```

Only the agent uses Ollama at runtime; every other part of the platform works without it after bootstrap.

## 2. Python environment

```powershell
python -m venv .venv
```

```powershell
.venv\Scripts\Activate.ps1
```

```powershell
pip install -r scripts/requirements.txt
```

The only dependency is `cryptography` (certificates and Ed25519 signatures). All later commands assume the
virtual environment is active.

## 3. Preflight

```powershell
python scripts/manage.py preflight
```

It checks Docker, Compose, the Python package, host Ollama and the model, and that the five ports are free
(or already used by this project). Example output (here Ollama was not running, so one check failed):

```text
  [ok] docker engine reachable - 29.10.1
  [ok] docker compose v2+ - 5.8.1
  [ok] python cryptography package
  [FAIL] host Ollama reachable on loopback - <urlopen error [WinError 10061] No connection could be made …>
  [ok] port 127.0.0.1:7443 (gateway) free or owned by this project - in use
  [ok] port 127.0.0.1:8443 (keycloak) free or owned by this project - in use
  [ok] port 127.0.0.1:9443 (governance management) free or owned by this project - in use
  [ok] port 127.0.0.1:3000 (grafana) free or owned by this project - in use
  [ok] port 127.0.0.1:16686 (jaeger ui) free or owned by this project - in use
```

`bootstrap` stops if any check fails. Start Ollama (and pull the model) before bootstrapping.

## 4. Bootstrap

```powershell
python scripts/manage.py bootstrap
```

Add `--skip-build` when the images already exist. What happens, in order:

```mermaid
flowchart TD
    A["preflight"] --> B["init: secrets, local CA and certificates,<br/>rendered Keycloak realm, OPA token hashes,<br/>recovery interlock, checkpoint signing key"]
    B --> C["build: all images from pinned bases"]
    C --> D["start PostgreSQL, inventory DB, Keycloak, Vault,<br/>OPA and observability (security gate CLOSED)"]
    D --> E["reconcile Keycloak client scopes"]
    E --> F["Vault: initialize (3 shares, threshold 2),<br/>unseal, configure, revoke root token"]
    F --> G["database migrations<br/>(Governance and Broker, owner-scoped)"]
    G --> H["start protected servers, Broker,<br/>Governance, Gateway"]
    H --> I["activate policy → gate opens only after<br/>OPA reports the registered revision"]
    I --> J["enroll tools: provision → Broker observes →<br/>trust approval → enable"]
```

Real output of the last steps of a clean-slate bootstrap:

```text
[secmcp] keycloak client scopes reconciled (2 change(s))
[secmcp] vault initialized; key shares in deploy/.operator/vault-init.json (operator custody)
[secmcp] vault unsealed
[secmcp] administrative token revoked
[secmcp] vault configured (audit device, kv mcp-secrets, database engine with rotated root, jwt role, broker policy)
[secmcp] running governance-migrate
[secmcp] running broker-migrate
[secmcp] policy r-888b5907eeb6 activated and verified; security gate open
[secmcp] bootstrap complete
  inventory.adjust_stock             enabled=True  r1:trusted
  inventory.get_stock                enabled=True  r1:trusted
  operations.get_workload_status     enabled=True  r1:trusted
  operations.restart_workload        enabled=True  r1:trusted
```

On the reference host a bootstrap from empty volumes took **222 seconds** with prebuilt images. The first
image build adds several minutes (it downloads pinned base images and NuGet packages).

### What bootstrap creates on your disk

All of this is excluded from Git.

| Location | Content | Sensitivity |
|---|---|---|
| `deploy/secrets/` | generated database passwords, client secrets, API keys, OPA tokens, Grafana admin password, `test-users.json` | secret |
| `deploy/certs/` | local CA (`ca/ca.crt`) and one certificate + key per service | keys are secret |
| `deploy/.runtime/` | rendered Keycloak realm, OPA token hashes, policy bundles | internal |
| `deploy/.operator/` | Vault key shares (`vault-init.json`), CA key, checkpoint signing key, interlock, signed checkpoints and (after the first backup) the backup encryption key | **highest: keep a separate copy** |

Details of every file: [configuration-reference.md](configuration-reference.md).

## 5. Verify

```powershell
python scripts/manage.py status
```

Expected: every service `running` (those with health checks also `healthy`), `vault: initialized=True
sealed=False`, and `200` for `live`, `ready` and `security` on both Governance and the Gateway:

```text
  gateway            running    -          Up 3 hours
  governance         running    -          Up 3 hours
  keycloak           running    healthy    Up 3 hours (healthy)
  …
  vault: initialized=True sealed=False
  governance/health/security: 200 {"status":"Healthy","checks":{"policy-gate":{"status":"Healthy","description":"policy r-888b5907eeb6"},…
  gateway/health/security: 200 {"status":"Healthy",…
```

Then run the end-to-end smoke suite:

```powershell
python scripts/manage.py scenarios run --suite smoke
```

It runs 9 scenarios — reads with static and dynamic credentials, a medium-risk Task, a high-risk approval, an
idempotent adjustment, both protocol revisions, requester clarification, a prohibited production target and
audit verification — and writes an evidence package to `evidence/runs/`. All 9 should pass.

## 6. Use it

The fastest way in is the [getting-started tutorial](getting-started-tutorial.md).

| What | Where |
|---|---|
| MCP endpoint | `https://localhost:7443/mcp` — OAuth issuer `https://keycloak.localhost:8443/realms/secure-mcp`, public client `mcp-test-client` with PKCE, redirect `http://127.0.0.1:8765/callback` |
| Management API | `https://localhost:9443/api/v1/…` with client `governance-cli` ([management-api.md](management-api.md)) |
| Grafana | `https://localhost:3000`, sign in with Keycloak as `erin` |
| Jaeger | `http://localhost:16686` |
| Keycloak sign-in pages | `https://keycloak.localhost:8443/realms/secure-mcp` |
| Test users and passwords | `deploy/secrets/test-users.json` |
| Local CA for browsers and clients | `deploy/certs/ca/ca.crt` |
| Demonstration agent | `python scripts/manage.py agent-chat --delegation <grantId>` ([demonstration-agent.md](demonstration-agent.md)) |

About the name `keycloak.localhost`: it is the issuer name inside every token. Browsers resolve any
`*.localhost` name to the loopback address by themselves, and the project's Python tooling does the same
internally. The Windows system resolver does **not**, so other tools (for example `curl` or your own MCP
client) need either `--resolve keycloak.localhost:8443:127.0.0.1` or a hosts-file line
`127.0.0.1 keycloak.localhost`.

## 7. Run the tests

```powershell
python scripts/manage.py policy-test
```

```powershell
dotnet test --project tests/SecureMcp.UnitTests/SecureMcp.UnitTests.csproj
```

```powershell
dotnet test --project tests/SecureMcp.IntegrationTests/SecureMcp.IntegrationTests.csproj
```

```powershell
python -m unittest discover -s tests/python -v
```

```powershell
python scripts/manage.py scenarios run --suite security
```

The full test approach and every suite are in [testing-strategy.md](testing-strategy.md).

## 8. Day-to-day start and stop

| Goal | Command | Keeps data? |
|---|---|---|
| Start everything (and unseal Vault) | `python scripts/manage.py up` | yes |
| Stop all containers | `python scripts/manage.py stop` | yes |
| Remove containers and networks | `python scripts/manage.py down` | yes (volumes stay) |
| Delete **all** platform state | `python scripts/manage.py reset --confirm secure-mcp-governance` | **no** |

After a host or Docker Desktop restart the containers come back by themselves, but **Vault starts sealed**
and protected work fails closed until it is unsealed. Run:

```powershell
python scripts/manage.py up
```

`up` starts everything in dependency order and unseals Vault with the operator-held key shares.

## 9. Clean up completely

```powershell
python scripts/manage.py reset --confirm secure-mcp-governance
```

`reset` removes this project's containers, networks and **volumes**. It keeps generated secrets,
certificates, keys and backups. Material that belonged to the deleted state is moved aside, never deleted:
the Vault custody file (`vault-init.<time>.retired.json`), the active policy bundle
(`deploy/.runtime/opa/retired/`) and the signed audit checkpoints (`deploy/.operator/checkpoints/retired/`).
A following `bootstrap` starts from empty databases.

Built images remain. To remove them as well:

```powershell
docker image ls "secure-mcp/*"
```

```powershell
docker image rm secure-mcp/governance:local secure-mcp/broker:local secure-mcp/gateway:local secure-mcp/operations-mcp:local secure-mcp/inventory-mcp:local secure-mcp/agent:local secure-mcp/agent-egress:local secure-mcp/keycloak:26.8.2
```

To remove every generated file too, delete `deploy/secrets/`, `deploy/certs/`, `deploy/.runtime/`,
`deploy/.operator/`, `backups/` and `evidence/` yourself — after making sure you no longer need the
backups or the key material that decrypts them.

## 10. If something goes wrong

See [troubleshooting.md](troubleshooting.md). The most common causes are a sealed Vault after a restart, a
port already in use, or Ollama not running during `bootstrap`.
