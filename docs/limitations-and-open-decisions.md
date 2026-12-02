# Limitations and open decisions

Known limitations of the current implementation, stated plainly. Items marked **owner decision** need a
decision by the project owner because the accepted ADRs either require it or leave the choice open.

## Open items requiring an owner decision

| # | Item | Current state | Options |
|---|---|---|---|
| 1 | **Ollama management API reachable from the agent context** | The egress filter allows only the Ollama port; port filtering cannot restrict URL paths, so `GET /api/tags` (and, in principle, model pull/delete endpoints) are reachable from the agent's network namespace. The tooling never calls them. ADR-11 requires this to block readiness or be mediated. | (a) accept as documented risk for the local demonstration; (b) add a small inference mediator that forwards only chat/generation endpoints (a new runtime component, needs approval) |
| 2 | **Unauthenticated telemetry ingestion and queries** | Prometheus' OTLP receiver, Loki push and Jaeger OTLP accept data from any container on their per-producer networks; Jaeger UI (loopback) and Prometheus/Loki queries have no authentication. Telemetry is diagnostic only, so no authority depends on it, but spoofed or read telemetry is possible for anything on those networks. | (a) accept for local use; (b) add mTLS/authenticating proxies in front of the backends |
| 3 | **Experimental MCP SDK APIs** | Tasks use SDK 2.4.0 APIs marked `MCPEXP002` (alternate tool results, custom request handlers). | accept with the scenario coverage, or wait for a stable SDK API and adapt |
| 4 | **Vault key custody** | All three Shamir shares are in `deploy/.operator/vault-init.json` (single operator). | keep for local use; split shares or use auto-unseal for anything shared |

## Other limitations

* **Single host.** No high availability; Vault, PostgreSQL and every service run once.
* **Throughput.** About 3.6 governed reads per second at concurrency 4 on the reference host, bounded by
  database commit latency and one audit chain per owner (see [performance.md](performance.md)).
* **Restore scope.** In-place restore covers the platform database. Keycloak, Vault and target restores are
  manual; restoring Keycloak does not invalidate already-issued JWTs.
* **Reconciliation of reads.** Receipt tools record mutating operations only, so an uncertain read resolves
  to `confirmed_no_effect` (correct for effects; the original result was not delivered).
* **Break-glass root generation** is implemented but not exercised end to end.
* **Agent behavior.** The small local model followed a direct prompt injection and proposed a production
  restart in both runs; Governance denied it. Model behavior is not a security control, and the observed
  rates come from small samples.
* **Keycloak "full scope allowed".** Keycloak 26.8 logs a deprecation warning for clients that still use
  it; a later Keycloak release will require explicit role scope mappings.
* **Audit assurance between checkpoints.** Events after the latest signed checkpoint are protected by the
  hash chain only until the next `checkpoint` run.
* **Alert delivery.** No notification channel is configured; alerts are visible in Grafana only.
* **Disclosure scan scope.** Loki is checked indirectly (it receives the same events as the container
  console, which is scanned); Prometheus series are not scanned (labels are bounded by construction).
* **Tool contract profile.** Only flat object schemas with string, integer and boolean properties can be
  approved.
