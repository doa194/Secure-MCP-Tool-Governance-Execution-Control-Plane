# Limitations and open decisions

> **In plain words:** this page lists, honestly, what the platform does not do or does only partly, and
> which questions the project owner still has to decide. Nothing here is hidden elsewhere: if a limitation
> affects security, it is also named in [security-model.md](security-model.md) or
> [threat-model.md](threat-model.md).

## 1. Open items that need an owner decision

These are choices the accepted architecture decisions (ADRs in [`docs/adr/`](adr/)) either require the owner
to make or leave open.

| # | Item | Current state | Options |
|---|---|---|---|
| 1 | **Ollama management API reachable from the agent's network** | The egress filter allows only the Ollama port. A port filter cannot restrict URL paths, so Ollama's management endpoints (`GET /api/tags`, and in principle model pull or delete) are reachable from the agent's network namespace. The agent and tooling never call them. ADR-11 asks for this to block readiness or be mediated. | (a) accept as a documented risk for the local demonstration; (b) add a small inference mediator that forwards only chat/generation (a new runtime component, needs approval) |
| 2 | **Unauthenticated telemetry ingestion and queries** | Prometheus' OTLP receiver, Loki push and Jaeger OTLP accept data from any container on their per-producer networks; the Jaeger UI (loopback only) and the Prometheus/Loki query APIs have no authentication. Telemetry is diagnostic only, so no decision depends on it, but anything on those networks could add or read telemetry. | (a) accept for local use; (b) put authenticating proxies or mutual TLS in front of the backends |
| 3 | **Experimental MCP SDK APIs** | Tasks use SDK 2.4.0 APIs marked `MCPEXP002` (alternate tool results, custom request handlers). | accept with the current scenario coverage, or wait for stable SDK APIs and adapt |
| 4 | **Vault key custody** | All three Shamir key shares are in `deploy/.operator/vault-init.json` (one operator). | keep for local use; split the shares or use auto-unseal for anything shared |

## 2. Functional limitations

| Limitation | Detail |
|---|---|
| Single host | no high availability; Vault, PostgreSQL and every service run once |
| Throughput | about 4.2 governed reads per second at concurrency 4 on the reference host, bounded by database commit latency and one audit chain per owner ([performance.md](performance.md)) |
| Restore scope | in-place restore covers the platform database only; Keycloak, Vault and target restores are manual; restoring Keycloak does not invalidate already-issued tokens (they expire after 5 minutes) |
| Reconciliation of reads | receipt tools record mutating operations only, so an uncertain **read** reconciles to `confirmed_no_effect` (correct about effects; the original result is not delivered) |
| Tool contract profile | only flat object schemas with string, integer and boolean properties can be approved |
| Tasks never ask for input | clarification happens before a Task exists; `tasks/update` is accepted but has nothing to deliver |
| No reviewer UI | reviewers use the management API |
| No alert delivery | alerts are visible in Grafana only; no notification channel is configured |
| Break-glass root token generation | implemented in the tooling but not exercised end to end |

## 3. Setup and environment limitations

| Limitation | Detail |
|---|---|
| `bootstrap` requires Ollama | `bootstrap` runs `preflight`, which fails if host Ollama or `gemma4:e4b` is missing, although only the agent uses the model at runtime |
| `keycloak.localhost` on Windows | the Windows resolver does not resolve `*.localhost`; browsers and the project's Python tooling handle it themselves, other clients need a hosts-file entry or `curl --resolve` ([troubleshooting.md](troubleshooting.md)) |
| Model digest | the expected model digest is checked by the agent's `inference-check` mode and recorded in evidence manifests, but not enforced on every agent run |
| Local CA | browsers show warnings until `deploy/certs/ca/ca.crt` is trusted; Windows `curl.exe` needs `--ssl-no-revoke` |
| Reference platform | verified on Windows 11 with Docker Desktop (WSL2); other hosts are expected to work but were not tested |

## 4. Assurance limitations

| Limitation | Detail |
|---|---|
| Model behavior is not a control | the small local model followed the direct prompt injection and proposed the production restart in all 3 recorded runs; governance denied every one. Results come from small samples with one model ([demonstration-agent.md](demonstration-agent.md)) |
| Audit between checkpoints | events after the latest signed checkpoint are protected by the hash chain alone until the next `checkpoint` run |
| Host trust | anyone with administrator access to the host or Docker can read secrets and bypass every control (INV-14) |
| Disclosure scan scope | Loki is covered indirectly (it receives the same events as the scanned container output); Prometheus series are not scanned because labels are bounded by construction |
| Keycloak "full scope allowed" | Keycloak 26.8 logs a deprecation warning for clients that still use it; a later release will require explicit role scope mappings |
| Tests | no load, soak or browser UI tests; scenarios are bounded evidence for the tested cases ([testing-strategy.md](testing-strategy.md#7-what-is-not-covered)) |
