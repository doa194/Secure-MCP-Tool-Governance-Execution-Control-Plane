# Performance

The governed path adds identity, policy, approval, authority and verification steps to every tool call.
This page reports measured latency on the reference host, explains where the time goes and states what the
numbers do not mean.

## Method

```powershell
python scripts/manage.py measure
```

* Synthetic workload only, signed in as `alice`, through the real Gateway with the independent MCP client.
* Warmup (5 requests per path), then fixed-size levels of 24 requests at concurrency 1, 2 and 4 with a
  10 second cooldown between levels, then 6 sequential Medium-risk Tasks.
* The per-user Gateway rate limit (60 burst, 30 per 10 s) is a security control; the profile stays below it.
* Results and a container resource snapshot are written to `evidence/runs/<timestamp>-performance/`.

## Results (reference host)

Windows 11, 12 CPUs, 20 GB RAM, Docker Desktop 29.10 (WSL2), all services on one host.

| Path | Concurrency | p50 ms | p95 ms | p99 ms | Throughput/s | Errors |
|---|---|---|---|---|---|---|
| Discovery (`tools/list`) | 1 | 21 | 45 | 46 | 36.7 | 0 |
| Discovery | 2 | 24 | 41 | 44 | 75.3 | 0 |
| Discovery | 4 | 30 | 83 | 84 | 84.1 | 0 |
| Governed read (policy + Broker + Vault + target) | 1 | 462 | 665 | 935 | 2.0 | 0 |
| Governed read | 2 | 704 | 819 | 852 | 2.8 | 0 |
| Governed read | 4 | 1,082 | 1,204 | 1,207 | 3.6 | 0 |
| Medium-risk Task: submit → accepted | sequential | 64 | 109 | 120 | — | 0 |
| Medium-risk Task: submit → confirmed completion (0.5 s polling) | sequential | 1,992 | 2,643 | 2,747 | — | 0 |

## Where the time goes

A trace of a median governed read (about 1.1 s at the time of measurement) showed roughly half of the time
in PostgreSQL: about ten short transactions (invocation, decision, authority issue, consume, commitment,
attempt and execution updates, outcome), each with a synchronous commit on Docker Desktop's virtual disk,
plus audit appends. The rest is HTTP hops (Gateway → Governance → Broker → Governance), OPA evaluations, two
Keycloak current-identity lookups, Vault credential acquisition and a fresh MCP connection per dispatch.

Two design choices bound throughput:

* **Security-gate ordering.** Admissions take the gate row shared and restrictions exclusively. Switching
  admissions from an exclusive to a shared lock reduced p95 at concurrency 4 from about 2.3 s to 1.2 s and
  raised throughput from 2.5 to 3.6 per second.
* **One audit chain per owner.** Every audited transition appends to a single linear chain, which serializes
  appends. This is the price of a simple, independently verifiable order.

## What these numbers are not

* Not capacity claims: one host, one user, small samples, Docker Desktop disk characteristics.
* Not end-to-end latency for agent runs, which are dominated by local inference (warm runs 15–30 s,
  first run 75–100 s on this host with `gemma4:e4b`).
* No service-level objectives have been calibrated; see [production-considerations.md](production-considerations.md).
