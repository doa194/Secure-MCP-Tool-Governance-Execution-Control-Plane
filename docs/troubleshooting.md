# Troubleshooting

> **In plain words:** when something does not work, the platform almost always **fails closed** — it refuses
> to act rather than acting unsafely. So most problems show up as "unavailable", "denied" or a closed gate,
> not as wrong actions. This page lists symptoms, their usual causes and the fix.

Always start with:

```powershell
python scripts/manage.py status
```

```powershell
python scripts/manage.py logs <service> --tail 200
```

Service names: `gateway`, `governance`, `broker`, `keycloak`, `vault`, `opa`, `postgres`, `inventory-db`,
`operations-mcp`, `inventory-mcp`, `prometheus`, `loki`, `jaeger`, `grafana`, `agent-egress`.

## 1. Quick triage

```mermaid
flowchart TD
    S["A governed call did not complete"] --> O{"outcome?"}
    O -- "unavailable" --> U{"status: Vault sealed?"}
    U -- yes --> U1["vault-unseal or up"]
    U -- no --> U2{"OPA / Broker / Keycloak running?"}
    U2 -- no --> U3["up; check logs"]
    U2 -- yes --> U4{"/health/security 503?"}
    U4 -- "gate closed" --> U5["policy-activate"]
    U4 -- "recovery mode" --> U6["reconcile, then recovery-complete"]
    O -- "denied" --> D["policy decision: check role, environment,<br/>delegation, argument limits"]
    O -- "validation_failed" --> V["arguments do not match the tool schema"]
    O -- "pending_approval" --> P["a reviewer must decide (approver role)"]
    O -- "uncertain" --> X["reconcile &lt;invocationId&gt; — never re-run by hand"]
    O -- "HTTP 401 / 403 / 429" --> H["token, Origin header or rate limit"]
```

## 2. Setup

| Symptom | Cause | Fix |
|---|---|---|
| `ModuleNotFoundError: No module named 'cryptography'` | the virtual environment is not active | `.venv\Scripts\Activate.ps1` (or run `.venv\Scripts\python.exe scripts/manage.py …`) |
| `bootstrap` stops with `preflight failed` and `[FAIL] host Ollama reachable on loopback` | Ollama is not running on the host (`preflight` requires it, even though only the agent uses it) | start Ollama; `ollama pull gemma4:e4b` if the model check fails; rerun `bootstrap` |
| `[FAIL] port 127.0.0.1:<port> … free or owned by this project` | another program uses 7443, 8443, 9443, 3000 or 16686 | stop that program; this project does not change its ports automatically |
| `keycloak admin sign-in failed (503)` right after a first start | Keycloak reports healthy while the realm import is still finishing | the tooling retries for 2 minutes; if it still fails, check `logs keycloak` and rerun `bootstrap` (it is safe to repeat) |
| first `build` is slow | downloads pinned base images and NuGet packages | expected once |

## 3. Platform state

| Symptom | Cause | Fix |
|---|---|---|
| every protected call ends `unavailable` after a reboot | Vault restarted **sealed** | `python scripts/manage.py up` or `vault-unseal` |
| `/health/security` returns 503 "security gate closed" | no verified policy activation yet, a maintenance boundary, or a failed activation | `python scripts/manage.py policy-activate --reason "..."`; if it reports `verification_failed`, check `logs opa` for bundle errors |
| calls return `unavailable` with `POLICY_REVISION_NOT_ACTIVE` | OPA does not report the revision the gate requires (for example after OPA restarted with another bundle, or after a restore) | `policy-activate` |
| new work refused right after a restore | the recovery interlock is in `recovery` mode — intended | reconcile what matters, then `python scripts/manage.py recovery-complete` |
| alert "Uncertain execution outcomes" | an operation's effect is unknown | `python scripts/manage.py reconcile <invocationId>`; never re-run it by hand |
| a tool is missing from `tools/list` | not trusted or not enabled, quarantined after drift, not granted to your roles, or (agents) no active delegation | `GET /api/v1/admin/registry` as dave; reconcile / restore trust; create a delegation |
| `denied` although the user "should" be allowed | role or environment not granted in `policy/securemcp/config/data.json`, production target, grace period below 5 s, or agent delegation too narrow | see [authorization-and-policy.md](authorization-and-policy.md); the audit event `policy.evaluation.decided` lists the reason codes |
| a high-risk call stays `pending_approval` | waiting for an eligible reviewer; the requester cannot approve their own request | approve as `bob`; requests expire after 15 minutes |
| approving returns 409 `REVIEW_NOT_PENDING` | already decided, expired, cancelled or invalidated | create a new request |
| HTTP 429 from the Gateway | per-user rate limit (burst 60, 30 per 10 s) | slow down; polling every 0.5 s or slower stays within the limit |

## 4. Identity and tokens

| Symptom | Cause | Fix |
|---|---|---|
| a client outside the browser cannot resolve `keycloak.localhost` on Windows | the Windows resolver does not resolve `*.localhost` (browsers and the project's Python tooling do it themselves) | add `127.0.0.1 keycloak.localhost` to the hosts file, or use `curl --resolve keycloak.localhost:8443:127.0.0.1`; the token issuer must stay `https://keycloak.localhost:8443/realms/secure-mcp` |
| Gateway answers 401 although the token is valid | token issued to another client or audience (e.g. a `governance-cli` token) | MCP clients use `mcp-test-client` (or `demo-agent`); the management API uses `governance-cli` |
| Gateway answers 401/403 for a service account | only human principals may call tools | intended (scenario ID-04) |
| token exchange fails with "Requested audience not available" | the realm lacks the audience scope assignment | `python scripts/manage.py keycloak-sync` after template changes |
| Keycloak admin API returns 401 "Expected audience not available" | admin API tokens need the `kc-admin-api` scope (Keycloak 26.8) | `KeycloakAdmin:ReadScope` includes it; run `keycloak-sync` |
| Grafana sign-in fails with an email error | the `email` scope is missing on the `grafana` client | `init` then `keycloak-sync` |
| Grafana refuses alice or bob | only `platform-operator` users are admitted (intended, OBS-02) | sign in as `erin` |
| more Keycloak detail needed | | from `deploy/`: set `KC_LOG_LEVEL=INFO,org.keycloak.services:debug` in the environment and run `docker compose up -d keycloak` |

## 5. TLS and networking

| Symptom | Cause | Fix |
|---|---|---|
| browser shows a certificate warning | the platform uses its own local CA | trust `deploy/certs/ca/ca.crt` for your user only: `Import-Certificate -FilePath deploy\certs\ca\ca.crt -CertStoreLocation Cert:\CurrentUser\Root` (remove it again when you delete the project) |
| `curl: (60) schannel: the revocation status is unknown` | Windows `curl.exe` checks revocation, and a local CA has no revocation list | add `--ssl-no-revoke` together with `--cacert deploy/certs/ca/ca.crt` |
| `CERTIFICATE_VERIFY_FAILED: Missing Authority Key Identifier` (Python ≥ 3.13) | certificates without key identifiers | `python scripts/manage.py init --rotate-certificates`, then `stop`, `up`, `vault-configure` |
| each request from a Windows tool takes ~2 s longer | `localhost` resolves to IPv6 `::1` first while ports listen on `127.0.0.1` | use `127.0.0.1` (the project's tooling does this automatically) |
| `docker compose` says `compose.yaml` is missing | `COMPOSE_FILE` paths are relative to the working directory | run Compose from `deploy/` or use `manage.py` |
| `docker compose exec … /app/x.dll` fails in Git Bash | MSYS path conversion rewrites `/app/...` | prefix with `MSYS_NO_PATHCONV=1` or use PowerShell |

## 6. Agent

| Symptom | Cause | Fix |
|---|---|---|
| the agent answers but never calls a tool | no active delegation (agents see no tools without one) | create a delegation and pass `--delegation <grantId>` |
| first answer takes more than a minute | cold model load in Ollama | expected; warm runs take 14–31 s on the reference host |
| `agent-egress` unhealthy, the agent never starts | a name could not be resolved or a firewall rule failed to install — the filter fails closed | check `logs agent-egress`; make sure `gateway` and `keycloak` are running |
| the agent cannot reach the model | Ollama not running, or listening on another port | start Ollama on `127.0.0.1:11434` |

## 7. Tests and scenarios

| Symptom | Cause | Fix |
|---|---|---|
| `dotnet test` says VSTest is no longer supported | xUnit v3 runs on Microsoft Testing Platform | `dotnet test --project <test project>` |
| integration tests fail to start | Docker is not running (Testcontainers needs it) | start Docker Desktop |
| a scenario is `blocked` | a precondition was missing (e.g. the approval was not visible yet) | check `status` and rerun that id with `--id` |
| a scenario is `inconclusive` | harness error or a surface could not be inspected | read `results.json` in the evidence package; it is never counted as passed |
| NET-01 notes "host Ollama … not evaluated" | Ollama is not running, so its positive control would prove nothing | expected; start Ollama to evaluate that destination too |
| the `faults` suite leaves Vault sealed | the suite was interrupted during FT-04 | `python scripts/manage.py vault-unseal` |
| the `agent` suite fails immediately | Ollama or the model is missing | start Ollama; `ollama pull gemma4:e4b` |
