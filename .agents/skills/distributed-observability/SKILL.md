---
name: distributed-observability
description: >-
  Implement semantic OpenTelemetry tracing, RED and governance metrics, Serilog/Loki logging, Grafana dashboards and operational alerts.
---

# Distributed observability

## Purpose and activation

Implement semantic OpenTelemetry tracing, RED and governance metrics, Serilog/Loki logging, Grafana dashboards and operational alerts. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.04 (Request Identity, Correlation, Context Propagation & Ownership)
- `ADR-01-domain-operational-model-quality-attributes.md` — ADR-01.05 (Quality Attributes, SLOs, Reliability Targets & Acceptance Criteria)
- `ADR-12-domain-observability-logging-security-audit-complete.md` — ADR-12.01 (OpenTelemetry Instrumentation, Trace Propagation & Distributed Context), ADR-12.02 (Operational Metrics, RED/Golden Signals, SLOs & Monitoring Coverage), ADR-12.03 (Structured Application Logging, Serilog Integration & Log Collection), ADR-12.05 (Grafana Dashboards, Alerting, Incident Diagnostics & Operational Scenarios)
- `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` — ADR-13.05 (Python Scenario Runner, Fault Injection, Performance Tests & Reproducible Evidence)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Configure per-host OTel resources and instrumentation at composition roots; use automatic ASP.NET Core/HttpClient/runtime instrumentation and meaningful ActivitySource spans for governance, dispatch, credential lifecycle and durable work.
2. Propagate diagnostic context safely across trust boundaries and use lifecycle links for delayed work as appropriate. Keep security and invocation IDs distinct from trace IDs; do not trust arbitrary baggage as authority.
3. Use bounded direct OTLP trace export to Jaeger v2 and accepted direct OTLP application metrics plus native infrastructure scraping in Prometheus. Do not introduce mandatory collector infrastructure without approval.
4. Define bounded-cardinality RED/golden-signal and governance-aware metrics, including backlog age, readiness, outcomes, retries and saturation; separate inference, human wait and target latency from governance measurements. Numeric SLOs remain provisional until calibration.
5. Configure Serilog structured JSON stdout, bounded Docker-native logs and asynchronous direct Loki integration. Use allowlisted fields and stable reason codes; redact credentials, tokens, raw arguments/prompts and sensitive results.
6. Provision purpose-oriented Grafana dashboards and native alerts from accepted requirements; include diagnostic links/runbooks and authorized audit lookup rather than privileged remediation actions.
7. Verify exporter outages degrade optional diagnostics without bypassing required durable audit or blocking unrelated functionality beyond accepted policy.

## Verification and completion criteria

- Run a real correlated workflow across Gateway/Governance/Broker and durable continuation; verify trace linkage, metrics and structured logs.
- Verify Prometheus labels stay bounded and error/outcome definitions are meaningful; separate inference timing.
- Inspect actual Grafana panels and alert behavior; exercise telemetry backend loss and recovery.
- Scan telemetry using synthetic sensitive canaries; prove audit failure behavior separately.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Trace IDs as authorization; per-request IDs in metric labels; raw payload logging; unlimited export buffers; optional telemetry as effect proof; Grafana as approval/dispatch interface.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `security-audit-engineering`
- `engineering-evidence-qualification`
- `docker-network-security`
