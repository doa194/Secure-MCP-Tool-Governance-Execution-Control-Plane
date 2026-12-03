# Performance

> **In plain words:** every governed tool call passes through sign-in checks, a policy decision, a
> single-use permission, a separate execution service, a vault for credentials and an audit ledger. That
> safety costs time. On the reference laptop a governed read takes about 0.4–0.9 seconds in the typical case
> and the platform handles about 4 governed reads per second. Listing tools takes about 20–30 ms. This page
> shows the measured numbers, where the time goes, and what the numbers do **not** mean.

## 1. How it is measured

```powershell
python scripts/manage.py measure
```

The profile ([`scripts/secmcp_ops/perf.py`](../scripts/secmcp_ops/perf.py)):

1. signs in as `alice` through Keycloak and uses the independent Python MCP client against the real Gateway;
2. warms each path up with 5 requests;
3. runs fixed levels of **24 requests** at concurrency **1, 2 and 4**, with a 10-second cool-down between
   levels;
4. runs **6 sequential medium-risk Tasks** (restart `staging-inventory`) and measures both "accepted" and
   "confirmed completion" (polling every 0.5 s);
5. records `docker stats` for every container before and after;
6. writes `evidence/runs/<time>-performance/results.json` and `summary.md`.

The Gateway's per-user rate limit (burst 60, then 30 per 10 s) is a security control; the profile is sized
to stay under it, so rate limiting does not distort the numbers.

Percentiles are linearly interpolated (tested by `StatisticsTests.test_percentiles_interpolate`). With 24
samples per level, p99 is close to the maximum and should be read as "worst observed".

## 2. Results

Reference host: Windows 11, 12 CPUs, Docker Desktop 29.10.1 on WSL2 with 14.6 GB for containers, all
services on one machine. Run `20261202T203101Z`, every request succeeded (0 errors).

| Path | Concurrency | p50 ms | p95 ms | p99 ms | Mean ms | Max ms | Throughput/s |
|---|---|---|---|---|---|---|---|
| Discovery (`tools/list`) | 1 | 21.6 | 46.0 | 46.4 | 25.7 | 46.4 | 34.8 |
| Discovery | 2 | 21.8 | 30.3 | 40.4 | 23.8 | 43.3 | 80.6 |
| Discovery | 4 | 32.5 | 99.7 | 109.3 | 44.8 | 111.6 | 86.7 |
| Governed read (policy + Broker + Vault + target) | 1 | 407.7 | 1,755.4 | 2,306.6 | 610.6 | 2,446.2 | 1.6 |
| Governed read | 2 | 642.9 | 885.1 | 885.5 | 710.5 | 885.5 | 2.8 |
| Governed read | 4 | 941.1 | 1,033.8 | 1,086.0 | 930.3 | 1,099.8 | 4.2 |
| Medium-risk Task: submit → accepted | sequential | 72.2 | 111.2 | 111.6 | 78.1 | 111.7 | — |
| Medium-risk Task: submit → confirmed completion | sequential | 2,774.5 | 3,787.8 | 3,789.9 | 2,911.9 | 3,790.4 | — |

How to read this:

* **Discovery is cheap.** `tools/list` filters the catalog per user with one policy query, so it stays in
  the tens of milliseconds even at concurrency 4.
* **A governed call is not.** At concurrency 1 the median is about 0.4 s. The p95/p99 at concurrency 1
  (1.8–2.3 s) come from a few slow outliers (mean 611 ms against a median of 408 ms); the `docker stats`
  snapshot at the start of the run showed Vault and the Broker still busy (about 20 % CPU each) from earlier
  activity.
  The higher levels are much more even: at concurrency 4, p50 and p99 differ by only about 150 ms.
* **Throughput grows sub-linearly.** Doubling concurrency from 2 to 4 raises throughput from 2.8 to 4.2 per
  second while latency grows from 0.64 to 0.94 s. Requests are spending time waiting on shared, ordered
  resources (see section 4).
* **Tasks answer fast and finish later.** A Task is accepted in about 70 ms; the confirmed result is
  available after about 2.8 s including up to 0.5 s of polling delay, because the restart has a grace period
  and the Broker confirms the effect with the target.

## 3. Where the time goes: one traced request

A real trace of a governed read close to the median (trace `e6738c88a982d66d`, 945 ms, 111 spans), taken
from Jaeger:

| Start (ms) | Duration (ms) | Service | Step |
|---|---|---|---|
| 0.0 | 945.0 | mcp-gateway | `POST /mcp/` — the whole request |
| 0.9 | 943.4 | governance-service | `POST /internal/v1/invocations` — invocation, policy decision, authority issue |
| 16.2 | 76.0 | governance-service | PostgreSQL — record the invocation |
| 148.1 | 94.3 | governance-service | PostgreSQL — decision, authority and audit events |
| 292.9 | 572.9 | execution-broker | `POST /internal/v1/executions` — the Broker's whole part |
| 343.6 | 8.3 | governance-service | `authorities/resolve` — the Broker fetches the authority |
| 352.3 | 8.1 + 4.4 | execution-broker | two Keycloak lookups — re-check the user is still enabled and still has the role |
| 366.9 | 48.5 | execution-broker | PostgreSQL — create the execution |
| 417.8 | 47.8 | governance-service | `authorities/consume` — single-use consumption |
| 467.3 / 543.9 | 25.2 / 48.5 | execution-broker | PostgreSQL — admission and credential bookkeeping |
| 593.0 | 49.7 | governance-service | `commitments` — record the dispatch commitment before dispatch |
| 644.8 | 20.6 | execution-broker | PostgreSQL — attempt row |
| 715.6 | 3.9 | execution-broker | `execution.dispatch` — the call to `operations-mcp` |
| 719.9 / 769.3 | 45.6 / 46.2 | execution-broker | PostgreSQL — effect classification and audit |
| 871.0 | 21.8 | governance-service | PostgreSQL — final outcome and audit |

What this shows:

* **About 430 ms of the 945 ms are visible PostgreSQL spans** — roughly nine short transactions, each with a
  synchronous commit on Docker Desktop's virtual disk, plus the audit appends inside them.
* The **actual tool call is a few milliseconds.** The cost of governance is the bookkeeping that makes every
  step durable, single-use and auditable *before* moving on.
* Service-to-service hops (Gateway → Governance → Broker → Governance) and the current-identity lookups in
  Keycloak are each small (5–10 ms).

## 4. Design choices that set the limits

| Choice | Effect on performance | Why it is kept |
|---|---|---|
| **Durable step-by-step state** (invocation, decision, authority, consumption, commitment, attempt, outcome are separate commits) | several commits per call | a crash at any point leaves a state that is either clearly not executed or clearly uncertain, never a silent duplicate ([execution-broker.md](execution-broker.md)) |
| **One audit chain per owner** | each audited transition appends to a single ordered chain, which serializes appends | a simple, independently verifiable order ([audit-and-evidence.md](audit-and-evidence.md)) |
| **Security-gate lock ordering**: admissions take the gate row in shared mode, restrictions in exclusive mode | admissions do not block each other; a restriction waits for in-flight admissions and then wins | on this host, exclusive admission locks gave a concurrency-4 p95 of about 2.3 s against about 1.2 s with shared locks; restrictions still win races (tested by `An_admission_waits_for_an_in_flight_restriction_and_then_honours_it`) |
| **Current-identity re-check at execution** (Keycloak admin API) | two extra HTTP lookups per call (visible in the trace above) | a user disabled after the decision cannot still execute |
| **Fresh Vault credential per execution** | Vault requests per call; dynamic database credentials also need cleanup | no standing downstream credentials in the Broker ([credentials-and-vault.md](credentials-and-vault.md)) |
| **Fresh MCP connection to the protected server per dispatch** | connection setup per call | no shared session state between operations |

## 5. Resource use

`docker stats` after the profile (memory used / container limit):

| Container | Memory | | Container | Memory |
|---|---|---|---|---|
| keycloak | 655 MiB / 1 GiB | | prometheus | 91 MiB / 512 MiB |
| jaeger | 183 MiB / 512 MiB | | loki | 80 MiB / 384 MiB |
| grafana | 137 MiB / 256 MiB | | gateway | 77 MiB / 384 MiB |
| governance | 133 MiB / 512 MiB | | inventory-mcp | 74 MiB / 192 MiB |
| broker | 124 MiB / 512 MiB | | operations-mcp | 71 MiB / 192 MiB |
| postgres | 106 MiB / 768 MiB | | vault | 52 MiB / 384 MiB |
| inventory-db | 47 MiB / 256 MiB | | opa | 20 MiB / 128 MiB |
| agent-egress | < 1 MiB / 32 MiB | | | |

Together the platform containers used about 1.85 GiB of memory after the profile; Keycloak is the largest
single consumer.

## 6. The AI agent

Agent runs are dominated by local model inference, not by governance. With `gemma4:e4b` on this host a cold
first agent run took 75–78 s and warm runs 14–31 s, of which the governed tool call is under one second. See
[demonstration-agent.md](demonstration-agent.md).

## 7. What these numbers are not

* **Not capacity claims.** One host, one user, 24 samples per level, Docker Desktop disk characteristics.
* **Not comparable across machines.** Repeat `measure` on your own host; results vary between runs by tens of
  percent, especially the p95/p99 at concurrency 1.
* **No service-level objectives** have been set. What would change for production (dedicated database
  storage, connection reuse, horizontal scaling of stateless services, chain partitioning) is discussed in
  [production-considerations.md](production-considerations.md).
