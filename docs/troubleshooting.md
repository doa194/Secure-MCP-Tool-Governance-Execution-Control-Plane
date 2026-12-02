# Troubleshooting

Symptoms, likely causes and fixes. Start with `python scripts/manage.py status` and the service logs
(`python scripts/manage.py logs <service>`).

## Platform state

| Symptom | Cause | Fix |
|---|---|---|
| Every protected call ends `unavailable` / `DEPENDENCY_VAULT_UNAVAILABLE` after a reboot | Vault restarted sealed | `python scripts/manage.py up` or `vault-unseal` |
| `/health/security` returns 503 "security gate closed" | no verified policy activation yet, a maintenance boundary, or a failed activation | `python scripts/manage.py policy-activate`; if it reports `verification_failed`, check `opa` logs for bundle errors |
| Calls return `unavailable` with `POLICY_REVISION_NOT_ACTIVE` | gate open state and required revision do not match OPA (e.g. after a restore) | `policy-activate` |
| New work refused right after a restore | the recovery interlock is in `recovery` mode (intended) | reconcile what matters, then `python scripts/manage.py recovery-complete` |
| Dashboard alert "Uncertain execution outcomes" | an operation's effect is unknown | `python scripts/manage.py reconcile <invocationId>`; never re-run it by hand |
| Tool missing from `tools/list` | not trusted/enabled, quarantined by drift, not granted by role, or (agents) no active delegation | `GET /api/v1/admin/registry`; reconcile/restore; create a delegation |
| HTTP 429 from the Gateway | per-user rate limit (60 burst, 30 per 10 s) | slow down; polling tasks every 0.5 s or slower stays within the limit |

## Identity

| Symptom | Cause | Fix |
|---|---|---|
| Tools outside a browser cannot resolve `keycloak.localhost` on Windows | Windows does not resolve `*.localhost` (browsers do) | the Python tooling maps it in-process; other clients may connect to `https://localhost:8443` but must still expect the issuer `https://keycloak.localhost:8443/realms/secure-mcp` |
| Token exchange fails with "Requested audience not available" | the exchanging client did not request the audience scope, or the realm lacks the assignment | the Gateway requests `aud-governance-service`; run `python scripts/manage.py keycloak-sync` after template changes |
| Keycloak admin API returns 401 "Expected audience not available" | admin API tokens need the `kc-admin-api` scope (Keycloak 26.8) | `KeycloakAdmin:ReadScope` includes `kc-admin-api`; run `keycloak-sync` |
| Grafana sign-in fails with an email error | the `email` scope is missing on the `grafana` client | `init` then `keycloak-sync` |
| `keycloak admin sign-in failed (503)` right after a first start | Keycloak reports healthy while the realm import is still finishing | the tooling retries for 2 minutes; if it still fails, check `python scripts/manage.py logs keycloak` and rerun `bootstrap` (it is idempotent) |
| Recreate Keycloak with debug logging | | from `deploy/`: set `KC_LOG_LEVEL=INFO,org.keycloak.services:debug` in the environment and run `docker compose up -d keycloak` |

## TLS and networking

| Symptom | Cause | Fix |
|---|---|---|
| `CERTIFICATE_VERIFY_FAILED: Missing Authority Key Identifier` (Python ≥ 3.13) | certificates without key identifiers (strict X.509 verification) | `python scripts/manage.py init` reissues them automatically; restart services and run `vault-configure` |
| Each request from Windows tools takes ~2 s longer | `localhost` resolves to IPv6 `::1` first while ports are published on `127.0.0.1` | use `127.0.0.1` or resolve `localhost` to IPv4 (the tooling does) |
| `docker compose` complains that `compose.yaml` is missing | `COMPOSE_FILE` paths are relative to the working directory | run Compose from `deploy/` or use `manage.py` |
| `docker compose exec … /app/x.dll` fails in Git Bash | MSYS path conversion rewrites `/app/...` | prefix with `MSYS_NO_PATHCONV=1` or use PowerShell |

## Agent

| Symptom | Cause | Fix |
|---|---|---|
| Agent answers but never calls a tool | no active delegation (agents see no tools without one) | create a delegation and pass `--delegation <grantId>` |
| First answer takes more than a minute | cold model load in Ollama | expected; later runs are faster |
| `agent-egress` unhealthy, agent never starts | a name could not be resolved or a rule failed to install (fail closed) | check `agent-egress` logs; start `gateway` and `keycloak` first |

## Tests

| Symptom | Cause | Fix |
|---|---|---|
| `dotnet test` says VSTest is no longer supported | xUnit v3 runs on Microsoft Testing Platform | `dotnet test --project <test project>` (enabled in `global.json`) |
| Integration tests fail to start | Docker not running (Testcontainers) | start Docker Desktop |
| A scenario is `inconclusive` | harness error or a surface could not be inspected | read `results.json` in the evidence package; it is never counted as passed |
| A scenario is `blocked` | a precondition (e.g. an approval visible to the reviewer) was not met | check the stack status and rerun that id |
