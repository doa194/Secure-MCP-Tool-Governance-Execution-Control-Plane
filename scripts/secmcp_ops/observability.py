"""Single reviewed source for the Grafana dashboards (D01-D06) and Grafana-managed alert rules.

Why this file exists: dashboards and alerts are configuration that must match the REAL metric contract
(ADR-12.05, V-12.05-22). Generating both from one compact spec keeps names consistent, and `validate()`
runs every query against the live Prometheus so a renamed metric is caught before an operator relies on
an empty panel. Output files (committed, provisioned read-only into Grafana):
  deploy/config/grafana/dashboards/*.json
  deploy/config/grafana/provisioning/alerting/rules.yaml
Run:  python scripts/manage.py observability-generate   |   python scripts/manage.py observability-validate
"""
from __future__ import annotations

import json
import urllib.parse

from . import paths
from .shell import run

NO_TRAFFIC = "no data: no traffic, not running, or telemetry stale"
FRESHNESS = 'time() - max by (job) (timestamp(dotnet_process_cpu_count))'


def ts(title: str, expr: str, legend: str = "{{job}}", unit: str = "short", w: int = 12, h: int = 8, desc: str = "") -> dict:
    return {"type": "timeseries", "title": title, "expr": expr, "legend": legend, "unit": unit, "w": w, "h": h, "description": desc}


def stat(title: str, expr: str, legend: str = "{{job}}", unit: str = "short", w: int = 6, h: int = 5, desc: str = "", thresholds=None) -> dict:
    return {"type": "stat", "title": title, "expr": expr, "legend": legend, "unit": unit, "w": w, "h": h, "description": desc, "thresholds": thresholds}


def text(title: str, content: str, w: int = 24, h: int = 3) -> dict:
    return {"type": "text", "title": title, "content": content, "w": w, "h": h}


GREEN_RED = [{"color": "red", "value": None}, {"color": "green", "value": 1}]
ZERO_GOOD = [{"color": "green", "value": None}, {"color": "orange", "value": 1}]
STALE = [{"color": "green", "value": None}, {"color": "orange", "value": 120}, {"color": "red", "value": 300}]

DASHBOARDS = {
    "platform-overview": ("D01 Platform Overview", [
        text("How to read this dashboard", "Diagnostic view only: authoritative outcomes and evidence live in Governance/Broker records and the audit chains. "
             "Stale or missing series are shown explicitly; a zero violation counter is not proof of correctness."),
        stat("Dependency scrape health (1 = up)", "up", thresholds=GREEN_RED, w=12, desc="Natively scraped dependencies. The agent target is down whenever no agent run is active."),
        stat(".NET telemetry age (seconds since last OTLP push)", FRESHNESS, unit="s", thresholds=STALE, w=12),
        ts("Request rate by service", 'sum by (job) (rate(http_server_request_duration_seconds_count[5m]))', unit="reqps"),
        ts("Server errors (5xx) by service", 'sum by (job) (rate(http_server_request_duration_seconds_count{http_response_status_code=~"5.."}[5m]))', unit="reqps"),
        ts("p95 request latency by service", 'histogram_quantile(0.95, sum by (job, le) (rate(http_server_request_duration_seconds_bucket[5m])))', unit="s",
           desc="Per-service percentiles; they must not be added up into an end-to-end figure."),
        ts("Governance decisions by outcome", 'sum by (outcome) (rate(governance_decisions_total[5m]))', legend="{{outcome}}", unit="ops"),
        stat("Pending human approvals", 'max(governance_approval_pending)', legend="pending", w=8),
        stat("Invocations dispatched and not finished", 'max(governance_invocations_in_flight)', legend="in flight", w=8),
        stat("Uncertain execution outcomes", 'max(broker_executions_unknown_outcomes)', legend="uncertain", w=8, thresholds=ZERO_GOOD),
    ]),
    "governance-security": ("D02 Governance & Security", [
        text("Valid denial vs. technical failure", "ALLOW / DENY / APPROVAL_REQUIRED are policy decisions. 'unavailable' and 'contract_invalid' are technical failures "
             "that fail closed - they are not denials and need operator attention."),
        ts("Policy decisions (valid decisions)", 'sum by (outcome) (rate(governance_decisions_total{outcome=~"ALLOW|DENY|APPROVAL_REQUIRED"}[5m]))', legend="{{outcome}}", unit="ops"),
        ts("Policy technical failures (fail-closed)", 'sum by (outcome) (rate(governance_decisions_total{outcome=~"unavailable|contract_invalid|other"}[5m]))', legend="{{outcome}}", unit="ops"),
        ts("Invocation outcomes", 'sum by (outcome) (rate(governance_invocation_outcomes_total[5m]))', legend="{{outcome}}", unit="ops"),
        ts("Policy decision latency p95", 'histogram_quantile(0.95, sum by (le) (rate(governance_decision_duration_seconds_bucket[5m])))', legend="p95", unit="s"),
        ts("Approval transitions", 'sum by (to) (rate(governance_approval_transitions_total[15m]))', legend="{{to}}", unit="ops"),
        stat("Pending approvals", 'max(governance_approval_pending)', legend="pending"),
        ts("Gateway authentication challenges (401)", 'sum by (job) (rate(aspnetcore_authentication_challenges_total{job="mcp-gateway"}[5m]))', unit="ops"),
        ts("Gateway authorization failures", 'sum by (job) (rate(aspnetcore_authorization_attempts_total{job="mcp-gateway",aspnetcore_authorization_result="failure"}[5m]))', unit="ops"),
        ts("Gateway rate-limit rejections", 'sum by (aspnetcore_rate_limiting_result) (rate(aspnetcore_rate_limiting_requests_total{job="mcp-gateway"}[5m]))',
           legend="{{aspnetcore_rate_limiting_result}}", unit="ops"),
    ]),
    "secure-execution": ("D03 Secure Execution & Credentials", [
        text("Effect, result and delivery are different facts", "confirmed_success / confirmed_no_effect are established by the target; 'unknown' means the effect may "
             "or may not have happened and is never retried automatically - reconcile it from the target receipt (manage.py reconcile)."),
        ts("Broker independent verification", 'sum by (outcome) (rate(broker_verifications_total[5m]))', legend="{{outcome}}", unit="ops"),
        ts("Not executed, by category", 'sum by (category) (rate(broker_not_executed_total[5m]))', legend="{{category}}", unit="ops"),
        ts("Dispatch attempts by observed effect", 'sum by (effect) (rate(broker_dispatch_attempts_total[5m]))', legend="{{effect}}", unit="ops"),
        ts("Final effect classification", 'sum by (effect) (rate(broker_effect_outcomes_total[5m]))', legend="{{effect}}", unit="ops"),
        stat("Uncertain outcomes awaiting reconciliation", 'max(broker_executions_unknown_outcomes)', legend="uncertain", thresholds=ZERO_GOOD),
        stat("Eligible pending Broker work", 'max(broker_executions_pending_work)', legend="pending"),
        stat("Credential cleanup pending", 'max(broker_credential_cleanup_pending)', legend="pending", thresholds=ZERO_GOOD),
        ts("Vault credential acquisitions", 'sum by (status) (rate(broker_credential_acquisitions_total[5m]))', legend="{{status}}", unit="ops"),
        ts("Dynamic lease cleanup", 'sum by (status) (rate(broker_credential_cleanup_total[5m]))', legend="{{status}}", unit="ops"),
    ]),
    "dependencies-resources": ("D04 Dependencies & Resources", [
        stat("Scraped dependency health", 'up{job=~"opa|vault|keycloak"}', thresholds=GREEN_RED, w=8),
        stat("Vault unsealed (1 = yes)", 'max(vault_core_unsealed)', legend="unsealed", thresholds=GREEN_RED, w=8),
        stat("Keycloak JVM heap used", 'sum(jvm_memory_used_bytes{job="keycloak",area="heap"})', legend="heap", unit="bytes", w=8),
        ts("Outbound call latency p95 (Gateway/Governance/Broker to dependencies)",
           'histogram_quantile(0.95, sum by (job, server_address, le) (rate(http_client_request_duration_seconds_bucket[5m])))', legend="{{job}} -> {{server_address}}", unit="s"),
        ts("Outbound call errors", 'sum by (job, server_address) (rate(http_client_request_duration_seconds_count{error_type!=""}[5m]))', legend="{{job}} -> {{server_address}}", unit="ops"),
        ts("PostgreSQL operation latency (mean)", 'sum by (job) (rate(db_client_operation_duration_seconds_sum[5m])) / sum by (job) (rate(db_client_operation_duration_seconds_count[5m]))', unit="s"),
        ts("PostgreSQL connections in use", 'sum by (job) (db_client_connection_count{db_client_connection_state="used"})'),
        ts("OPA request latency p95", 'histogram_quantile(0.95, sum by (le) (rate(http_request_duration_seconds_bucket{job="opa"}[5m])))', legend="opa p95", unit="s"),
        ts(".NET working set", 'max by (job) (dotnet_process_memory_working_set_bytes)', unit="bytes"),
        ts(".NET CPU", 'sum by (job) (rate(dotnet_process_cpu_time_seconds_total[5m]))', unit="percentunit"),
        ts(".NET thread-pool queue", 'max by (job) (dotnet_thread_pool_queue_length)'),
        ts(".NET GC collections", 'sum by (job) (rate(dotnet_gc_collections_total[5m]))', unit="ops"),
    ]),
    "agent-inference": ("D05 Agent & Local Inference", [
        text("Scope", "Counts only - no prompts, completions or tool content are collected. The agent is scraped only while a run is active; "
             "an empty panel usually means no agent is running. Model behaviour quality is assessed by scenario evidence, not here."),
        stat("Agent process scraped (1 = running)", 'max(up{job="agent"})', legend="agent", thresholds=GREEN_RED),
        stat("Runs (since agent start)", 'max(agent_runs_total)', legend="runs"),
        stat("Function proposals (since agent start)", 'max(agent_function_proposals_total)', legend="proposals"),
        stat("Mean inference duration", 'max(inference_duration_seconds_sum) / max(inference_duration_seconds_count)', legend="mean", unit="s"),
        ts("Governed outcomes seen by the agent", 'max by (outcome) (agent_governed_outcomes_total)', legend="{{outcome}}"),
        ts("Inference requests", 'max(inference_requests_total)', legend="requests"),
    ]),
    "observability-evidence": ("D06 Observability & Evidence Health", [
        text("Evidence integrity", "Audit-chain and signed-checkpoint verification is performed by trusted operator tooling (manage.py audit-verify / checkpoint) "
             "and recorded in evidence packages; it is not exported as a metric. A green panel here never proves integrity."),
        stat("Scrape targets up", 'up', thresholds=GREEN_RED, w=12),
        stat(".NET OTLP freshness (s)", FRESHNESS, unit="s", thresholds=STALE, w=12),
        ts("Jaeger accepted vs refused spans",
           'label_replace(sum(rate(otelcol_receiver_accepted_spans[5m])), "kind", "accepted", "", "") or label_replace(sum(rate(otelcol_receiver_refused_spans[5m])), "kind", "refused", "", "")',
           legend="{{kind}}", unit="ops"),
        ts("Jaeger export failures", 'sum(rate(otelcol_exporter_send_failed_spans[5m]))', legend="failed", unit="ops"),
        ts("Loki lines received", 'sum(rate(loki_distributor_lines_received_total[5m]))', legend="lines/s", unit="ops"),
        ts("Loki flush failures", 'sum(rate(loki_ingester_chunks_flush_failures_total[5m]))', legend="failures", unit="ops"),
        ts("Prometheus active series", 'prometheus_tsdb_head_series', legend="series"),
        ts("Prometheus scrape duration", 'max by (job) (scrape_duration_seconds)', unit="s"),
    ]),
}

ALERTS = [
    # (uid, title, expr, operator, threshold, for, severity, dashboard, summary, linked panel title)
    ("smcp-policy-technical-failure", "Policy evaluation failing closed", 'sum(increase(governance_decisions_total{outcome=~"unavailable|contract_invalid"}[10m]))',
     "gt", 0, "2m", "warning", "governance-security", "Policy decisions are failing technically; protected work is blocked (fail-closed).", "Policy technical failures (fail-closed)"),
    ("smcp-uncertain-outcomes", "Uncertain execution outcomes awaiting reconciliation", 'max(broker_executions_unknown_outcomes)',
     "gt", 0, "5m", "warning", "secure-execution", "At least one operation may or may not have taken effect. Reconcile from the target receipt; never re-run it blindly.", "Uncertain outcomes awaiting reconciliation"),
    ("smcp-credential-cleanup", "Dynamic credential cleanup pending", 'max(broker_credential_cleanup_pending)',
     "gt", 0, "10m", "warning", "secure-execution", "Vault lease revocation has not been confirmed for at least one execution.", "Credential cleanup pending"),
    ("smcp-approval-backlog", "Approval backlog", 'max(governance_approval_pending)',
     "gt", 10, "15m", "warning", "governance-security", "More than 10 approvals are waiting for review.", "Pending approvals"),
    ("smcp-dependency-down", "Security dependency not scrapeable", 'min(up{job=~"opa|vault|keycloak"})',
     "lt", 1, "2m", "warning", "dependencies-resources", "OPA, Vault or Keycloak is not responding to scrapes.", "Scraped dependency health"),
    ("smcp-vault-sealed", "Vault sealed", 'max(vault_core_unsealed)',
     "lt", 1, "1m", "critical", "dependencies-resources", "Vault is sealed: no protected credential can be issued until an operator unseals it.", "Vault unsealed (1 = yes)"),
    ("smcp-telemetry-stale", "Service telemetry stale", 'max(' + FRESHNESS + ')',
     "gt", 300, "5m", "warning", "observability-evidence", "A .NET service has not pushed metrics for more than 5 minutes.", ".NET OTLP freshness (s)"),
    ("smcp-gateway-5xx", "Gateway server errors", 'sum(rate(http_server_request_duration_seconds_count{job="mcp-gateway",http_response_status_code=~"5.."}[5m]))',
     "gt", 0, "5m", "warning", "platform-overview", "The MCP Gateway is returning server errors.", "Server errors (5xx) by service"),
]


def _panels(spec: list[dict]) -> list[dict]:
    panels, x, y, row_h, pid = [], 0, 0, 0, 1
    for p in spec:
        if x + p["w"] > 24:
            x, y, row_h = 0, y + row_h, 0
        panel = {"id": pid, "type": p["type"], "title": p["title"], "gridPos": {"h": p["h"], "w": p["w"], "x": x, "y": y}}
        if p["type"] == "text":
            panel["options"] = {"mode": "markdown", "content": p["content"]}
        else:
            panel["datasource"] = {"type": "prometheus", "uid": "prometheus"}
            panel["description"] = p.get("description", "")
            panel["targets"] = [{"refId": "A", "expr": p["expr"], "legendFormat": p["legend"], "datasource": {"type": "prometheus", "uid": "prometheus"}}]
            defaults = {"unit": p["unit"], "noValue": NO_TRAFFIC}
            if p.get("thresholds"):
                defaults["thresholds"] = {"mode": "absolute", "steps": p["thresholds"]}
                defaults["color"] = {"mode": "thresholds"}
            panel["fieldConfig"] = {"defaults": defaults, "overrides": []}
            if p["type"] == "stat":
                panel["options"] = {"reduceOptions": {"calcs": ["lastNotNull"], "fields": "", "values": False}, "colorMode": "background", "textMode": "value_and_name"}
        panels.append(panel)
        x += p["w"]
        row_h = max(row_h, p["h"])
        pid += 1
    return panels


def dashboard(uid: str) -> dict:
    title, spec = DASHBOARDS[uid]
    return {"uid": uid, "title": title, "tags": ["secure-mcp"], "timezone": "browser", "schemaVersion": 39, "version": 1, "editable": False,
            "refresh": "30s", "time": {"from": "now-1h", "to": "now"}, "panels": _panels(spec)}


def alert_rules_yaml() -> str:
    lines = ["# Generated by scripts/secmcp_ops/observability.py - edit the spec there, not this file.",
             "# Grafana-managed alert rules (ADR-12.05). Severity: critical = invariant/availability of a security control,",
             "# warning = degradation, backlog, uncertainty or cleanup. No external notification channel is configured;",
             "# firing alerts are visible in Grafana's alerting view.",
             "apiVersion: 1", "groups:", "  - orgId: 1", "    name: secure-mcp", "    folder: Secure MCP Governance", "    interval: 1m", "    rules:"]
    for uid, title, expr, op, threshold, for_, severity, dash, summary, panel_title in ALERTS:
        panel_id = next(i + 1 for i, p in enumerate(DASHBOARDS[dash][1]) if p["title"] == panel_title)
        lines += [
            f"      - uid: {uid}", f"        title: {json.dumps(title)}", "        condition: C", "        data:",
            "          - refId: A", "            relativeTimeRange: { from: 600, to: 0 }", "            datasourceUid: prometheus",
            f"            model: {{ refId: A, instant: true, expr: {json.dumps(expr)} }}",
            "          - refId: B", "            datasourceUid: __expr__", "            model: { refId: B, type: reduce, expression: A, reducer: last }",
            "          - refId: C", "            datasourceUid: __expr__",
            f"            model: {{ refId: C, type: threshold, expression: B, conditions: [ {{ evaluator: {{ type: {op}, params: [ {threshold} ] }} }} ] }}",
            "        noDataState: OK", "        execErrState: Error", f"        for: {for_}",
            f"        labels: {{ severity: {severity} }}",
            f"        annotations: {{ summary: {json.dumps(summary)}, __dashboardUid__: {dash}, __panelId__: \"{panel_id}\" }}",
        ]
    return "\n".join(lines) + "\n"


def generate() -> list[str]:
    out_dir = paths.DEPLOY / "config" / "grafana" / "dashboards"
    out_dir.mkdir(parents=True, exist_ok=True)
    written = []
    for uid in DASHBOARDS:
        target = out_dir / f"{uid}.json"
        target.write_text(json.dumps(dashboard(uid), indent=2) + "\n", encoding="utf-8")
        written.append(str(target.relative_to(paths.ROOT)))
    alerting = paths.DEPLOY / "config" / "grafana" / "provisioning" / "alerting"
    alerting.mkdir(parents=True, exist_ok=True)
    (alerting / "rules.yaml").write_text(alert_rules_yaml(), encoding="utf-8")
    written.append(str((alerting / "rules.yaml").relative_to(paths.ROOT)))
    return written


def all_queries() -> list[tuple[str, str]]:
    queries = [(f"{DASHBOARDS[uid][0]} / {p['title']}", p["expr"]) for uid in DASHBOARDS for p in DASHBOARDS[uid][1] if p["type"] != "text"]
    queries += [(f"alert {a[0]}", a[2]) for a in ALERTS]
    return queries


def validate() -> dict:
    """Evaluates every dashboard/alert query on the live Prometheus (through a throwaway probe container on
    the telemetry backend network; Prometheus is not published on the host)."""
    queries = all_queries()
    script = "; ".join(f"wget -q -O - 'http://prometheus:9090/api/v1/query?query={urllib.parse.quote(q, safe='')}' || echo '{{\"status\":\"error\"}}'; echo"
                       for _, q in queries)
    out = run(["docker", "run", "--rm", "--network", f"{paths.PROJECT}_tel_backend_net", "--user", "65534:65534", "--cap-drop", "ALL", "--read-only",
               "alpine:3.22@sha256:49340b346798875b5592e5d420241f2f9cfba5f47e62ebb1446a1b34734e898f", "sh", "-c", script], timeout=300).stdout
    answers = [line for line in out.splitlines() if line.strip()]
    report = {"total": len(queries), "invalid": [], "empty": []}
    for (label, _), answer in zip(queries, answers):
        data = json.loads(answer)
        if data.get("status") != "success":
            report["invalid"].append(label)
        elif not data["data"]["result"]:
            report["empty"].append(label)
    return report
