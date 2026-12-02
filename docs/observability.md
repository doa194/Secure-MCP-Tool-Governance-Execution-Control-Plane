# Observability

Telemetry helps operators see what the platform is doing. It is **diagnostic only**: it never grants
authority and is never treated as security evidence (that is the audit chain, see
[audit-and-evidence.md](audit-and-evidence.md)).

## Pipeline

```mermaid
flowchart LR
    S[".NET services<br/>gateway, governance, broker,<br/>operations-mcp, inventory-mcp"] -- OTLP traces --> J[Jaeger v2]
    S -- OTLP metrics --> P[Prometheus]
    S -- Serilog JSON --> L[Loki]
    A[agent :9464] -. scrape .-> P
    I[OPA, Vault, Keycloak,<br/>Jaeger, Loki] -. scrape .-> P
    G[Grafana] --> P
    G --> L
    G --> J
```

| Signal | Producer side | Backend |
|---|---|---|
| Traces | OpenTelemetry .NET 1.21, OTLP/HTTP to `jaeger:4318`; ASP.NET Core, HttpClient, Npgsql and custom activity sources | Jaeger 2.23 with persistent Badger storage (72 h span TTL) |
| Metrics | OTLP/HTTP to Prometheus' OTLP receiver (cumulative temporality); infrastructure and the agent are scraped | Prometheus 3.16 (7 days / 1 GB retention) |
| Logs | Serilog compact JSON to the console and to Loki | Loki 3.7 (7 days retention) |

Incoming trace context from MCP clients is ignored, so clients cannot choose trace ids or force sampling.
Metric labels are bounded enumerations (outcome, effect, status); no user, invocation or resource ids
become labels.

## Application metrics

| Metric | Meaning |
|---|---|
| `governance_decisions_total{outcome}` | policy decisions; `ALLOW`/`DENY`/`APPROVAL_REQUIRED` are decisions, `unavailable`/`contract_invalid` are fail-closed technical failures |
| `governance_decision_duration_seconds` | policy evaluation latency |
| `governance_invocation_outcomes_total{outcome}` | governed outcomes |
| `governance_approval_transitions_total{to}`, `governance_approval_pending` | review activity and backlog |
| `governance_invocations_in_flight` | dispatched and not finished |
| `broker_verifications_total{outcome}`, `broker_not_executed_total{category}` | independent verification results |
| `broker_dispatch_attempts_total{effect}`, `broker_effect_outcomes_total{effect}` | attempts and final effect classification |
| `broker_executions_unknown_outcomes`, `broker_executions_pending_work` | uncertainty and backlog (from durable state) |
| `broker_credential_acquisitions_total{status}`, `broker_credential_cleanup_total{status}`, `broker_credential_cleanup_pending` | Vault credential lifecycle |
| `agent_runs_total`, `agent_function_proposals_total`, `agent_governed_outcomes_total{outcome}`, `inference_duration_seconds` | agent and local inference (scraped while the agent runs) |

Plus standard `http_server_*`, `http_client_*`, `db_client_*`, `dotnet_*` and `aspnetcore_*` metrics.

## Dashboards (Grafana → folder "Secure MCP Governance")

| Dashboard | Shows |
|---|---|
| D01 Platform Overview | scrape health, OTLP freshness, request rate, 5xx, p95 latency per service, decision mix, approvals, in-flight work, uncertainty |
| D02 Governance & Security | valid decisions vs technical failures, outcomes, decision latency, approvals, Gateway 401/403/429 |
| D03 Secure Execution & Credentials | verification, not-executed categories, attempts and effects, uncertainty, pending work, credential acquisition and cleanup |
| D04 Dependencies & Resources | OPA/Vault/Keycloak health, Vault seal state, outbound latency and errors, PostgreSQL latency and connections, .NET CPU/memory/GC/thread pool |
| D05 Agent & Local Inference | agent running state, runs, proposals, outcomes, inference duration (counts only, no content) |
| D06 Observability & Evidence Health | scrape and OTLP freshness, Jaeger accepted/refused spans and export failures, Loki ingestion, Prometheus series |

Panels show "no data: no traffic, not running, or telemetry stale" instead of an empty graph, because zero
and unknown are different things. Audit integrity is **not** a metric: it is verified with
`manage.py audit-verify` and recorded in evidence packages.

Dashboards and alert rules are generated from one reviewed spec, `scripts/secmcp_ops/observability.py`:

```powershell
python scripts/manage.py observability-generate   # writes deploy/config/grafana/...
python scripts/manage.py observability-validate   # evaluates all 61 queries on the live Prometheus
```

Scenario OBS-01 fails if any query is invalid against the live metric names.

## Alerts (Grafana-managed)

| Alert | Severity | Condition |
|---|---|---|
| Vault sealed | critical | `vault_core_unsealed < 1` for 1 min |
| Policy evaluation failing closed | warning | technical policy failures in the last 10 min |
| Uncertain execution outcomes awaiting reconciliation | warning | `broker_executions_unknown_outcomes > 0` for 5 min |
| Dynamic credential cleanup pending | warning | pending lease revocations for 10 min |
| Approval backlog | warning | more than 10 pending approvals for 15 min |
| Security dependency not scrapeable | warning | OPA, Vault or Keycloak down for 2 min |
| Service telemetry stale | warning | a .NET service has not pushed metrics for 5 min |
| Gateway server errors | warning | Gateway 5xx for 5 min |

Each alert links to its dashboard panel. No notification channel is configured; firing alerts are visible
in Grafana's alerting view.

## Access

* Grafana `https://localhost:3000`: sign in with Keycloak. Only users with the `platform-operator` realm role
  are admitted (role Editor); everyone else is refused (scenario OBS-02). Anonymous access and sign-up are
  disabled. A local break-glass administrator (`breakglass-admin`, password in
  `deploy/secrets/grafana_admin_password`) exists for emergencies.
* Jaeger UI `http://localhost:16686` and the Prometheus/Loki backends have **no authentication**; they are
  reachable only from the host loopback (Jaeger) or internal networks. See
  [limitations-and-open-decisions.md](limitations-and-open-decisions.md).
