# Observability

> **In plain words:** traces show the path of each request through the services, metrics show numbers over
> time, logs show individual events, and Grafana puts it all on dashboards with alerts. This helps people
> understand what the platform is doing. It never decides anything and is never used as proof — that is
> the audit chain's job ([audit-and-evidence.md](audit-and-evidence.md)).

## 1. Pipeline

```mermaid
flowchart LR
    S[".NET services<br/>gateway · governance · broker ·<br/>operations-mcp · inventory-mcp"] -- "OTLP/HTTP traces" --> J[Jaeger 2.23]
    S -- "OTLP/HTTP metrics" --> P[Prometheus 3.16]
    S -- "Serilog JSON" --> L[Loki 3.7]
    A["agent :9464"] -. scrape .-> P
    I["OPA · Vault · Keycloak ·<br/>Jaeger · Loki · Prometheus"] -. scrape .-> P
    G[Grafana 13] --> P
    G --> L
    G --> J
```

| Signal | Producer side | Backend and retention |
|---|---|---|
| Traces | OpenTelemetry .NET 1.21: ASP.NET Core, HttpClient, Npgsql and custom activity sources (`execution.process`, `execution.dispatch`, `governance.invocation`, …) | Jaeger 2.23, persistent Badger store, 72-hour span TTL |
| Metrics | OTLP to Prometheus' OTLP receiver (cumulative temporality); infrastructure and the agent are scraped | Prometheus 3.16, 7 days / 1 GB |
| Logs | Serilog compact JSON to the console and Loki | Loki 3.7, 7 days |

Rules that keep telemetry safe:

* Incoming trace context from MCP clients is **ignored** at the Gateway, so a client cannot choose trace
  ids or force sampling. Outgoing internal calls propagate context normally.
* Metric labels are bounded enumerations (outcome, effect, status). No user, invocation or resource id ever
  becomes a label.
* No tokens, secrets or tool payloads are logged; scenario CR-01 scans container logs and traces for
  secret values and bearer tokens.

## 2. Application metrics

| Metric | Meaning |
|---|---|
| `governance_decisions_total{outcome}` | policy decisions; `ALLOW`/`DENY`/`APPROVAL_REQUIRED` are decisions, `unavailable`/`contract_invalid` are fail-closed technical failures |
| `governance_decision_duration_seconds` | policy evaluation latency (histogram) |
| `governance_invocation_outcomes_total{outcome}` | governed outcomes |
| `governance_approval_transitions_total{to}`, `governance_approval_pending` | review activity and backlog |
| `governance_invocations_in_flight` | dispatched and not finished |
| `broker_verifications_total{outcome}`, `broker_not_executed_total{category}` | independent verification |
| `broker_dispatch_attempts_total{effect}`, `broker_effect_outcomes_total{effect}` | attempts and final effect classification |
| `broker_executions_unknown_outcomes`, `broker_executions_pending_work` | uncertainty and backlog, from durable state |
| `broker_credential_acquisitions_total{status}`, `broker_credential_cleanup_total{status}`, `broker_credential_cleanup_pending` | Vault credential lifecycle |
| `agent_runs_total`, `agent_function_proposals_total`, `agent_governed_outcomes_total{outcome}`, `inference_duration_seconds` | agent and local inference (scraped while an agent runs) |

Plus the standard `http_server_*`, `http_client_*`, `db_client_*`, `dotnet_*`, `aspnetcore_*`,
`vault_core_*`, `otelcol_*`, `loki_*` and `prometheus_*` series.

## 3. Dashboards (Grafana folder "Secure MCP Governance")

| Dashboard | Panels |
|---|---|
| **D01 Platform Overview** | how to read it; dependency scrape health; .NET telemetry age; request rate, 5xx and p95 latency per service; decision mix; pending approvals; in-flight invocations; uncertain outcomes |
| **D02 Governance & Security** | valid decisions vs fail-closed failures; invocation outcomes; decision latency p95; approval transitions and backlog; Gateway authentication challenges, authorization failures, rate-limit rejections |
| **D03 Secure Execution & Credentials** | verification results; not-executed categories; attempts and final effects; uncertain outcomes; pending Broker work; credential cleanup pending; Vault acquisitions; lease cleanup |
| **D04 Dependencies & Resources** | OPA/Vault/Keycloak health; Vault unsealed; Keycloak heap; outbound latency and errors per target; PostgreSQL latency and connections; OPA latency; .NET memory, CPU, thread-pool queue, GC |
| **D05 Agent & Local Inference** | agent running state; runs; proposals; mean inference duration; governed outcomes seen by the agent; inference requests — counts only, no content |
| **D06 Observability & Evidence Health** | evidence-integrity note; scrape targets; OTLP freshness; Jaeger accepted/refused spans and export failures; Loki ingestion and flush failures; Prometheus series and scrape duration |

Panels show "no data: no traffic, not running, or telemetry stale" instead of an empty graph, because zero
and unknown are different things. Audit integrity is deliberately **not** a metric; it is verified with
`manage.py audit-verify`.

Dashboards and alert rules are generated from one reviewed specification,
`scripts/secmcp_ops/observability.py`:

```powershell
python scripts/manage.py observability-generate
```

```powershell
python scripts/manage.py observability-validate
```

`observability-validate` evaluates all 61 dashboard and alert queries on the live Prometheus (through a
throwaway, capability-free probe container on the telemetry backend network). Scenario OBS-01 fails if any
query is invalid.

## 4. Alerts (Grafana-managed)

| Alert | Severity | Condition | Linked panel |
|---|---|---|---|
| Vault sealed | critical | `vault_core_unsealed < 1` for 1 min | D04 "Vault unsealed" |
| Policy evaluation failing closed | warning | technical policy failures in the last 10 min | D02 "Policy technical failures" |
| Uncertain execution outcomes awaiting reconciliation | warning | `broker_executions_unknown_outcomes > 0` for 5 min | D03 "Uncertain outcomes" |
| Dynamic credential cleanup pending | warning | pending lease revocations for 10 min | D03 "Credential cleanup pending" |
| Approval backlog | warning | more than 10 pending approvals for 15 min | D02 "Pending approvals" |
| Security dependency not scrapeable | warning | OPA, Vault or Keycloak down for 2 min | D04 "Scraped dependency health" |
| Service telemetry stale | warning | a .NET service silent for 5 min | D06 ".NET OTLP freshness" |
| Gateway server errors | warning | Gateway 5xx for 5 min | D01 "Server errors" |

No notification channel is configured; firing alerts are visible in Grafana's alerting view.

## 5. Access

| Endpoint | Access |
|---|---|
| Grafana `https://localhost:3000` | Keycloak sign-in; only `platform-operator` users are admitted (role Editor, strict role mapping); anonymous access and sign-up disabled; a local break-glass administrator `breakglass-admin` (password in `deploy/secrets/grafana_admin_password`) exists for emergencies |
| Jaeger UI `http://localhost:16686` | host loopback only, **no authentication** |
| Prometheus, Loki | internal networks only, **no authentication** |

The unauthenticated backends are an open owner decision
([limitations-and-open-decisions.md](limitations-and-open-decisions.md)).

## 6. Useful questions and where to look

| Question | Where |
|---|---|
| Is anything waiting for a human? | D01/D02 pending approvals |
| Did something possibly happen without confirmation? | D03 uncertain outcomes; alert; `manage.py reconcile <invocationId>` |
| Are denials policy decisions or outages? | D02 "valid decisions" vs "technical failures" |
| Which service is slow? | D01 p95 per service, D04 outbound latency; Jaeger trace of the request |
| Is Vault sealed? | D04, critical alert |
| Is telemetry still arriving? | D06 freshness panels |
| What exactly happened to operation X? | not telemetry: `GET /api/v1/admin/audit/operations/{id}` |
