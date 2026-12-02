# Testing strategy

Tests protect security invariants and important behavior at the cheapest layer that can prove them. Pure
logic is unit tested; anything that depends on PostgreSQL semantics is tested against a real PostgreSQL;
anything that depends on the deployment (networks, identity, Vault, protocol behavior, faults) is verified
by scenarios against the running stack.

## Layers

| Layer | Location | Count | What it protects | Runtime |
|---|---|---|---|---|
| OPA policy unit tests | `policy/securemcp/invocation_test.rego` | 18 | decision rules: entitlement, delegation scope, risk escalation, prohibitions, obligations | seconds |
| .NET unit tests | `tests/SecureMcp.UnitTests` | 58 | canonical JSON and audit hashing (vectors computed independently in Python), intent digest binding, tool contract validation/mapping/projection, fail-closed policy interpretation, recovery interlock, agent controller with scripted model responses | ~4 s |
| .NET integration tests | `tests/SecureMcp.IntegrationTests` | 20 | real PostgreSQL 19 (Testcontainers) initialized with the deployment's own role script and migrations: runtime grants, audit append function and transactional evidence, tamper detection, concurrent single-use consumption, gate ordering, outcome recording rules, Broker uniqueness and owner isolation | ~40 s, needs Docker |
| Python tooling unit tests | `tests/python` | 13 | the operator tools' own security logic: chain verification, signed checkpoints (rewrite, truncation, forged signature), backup encryption integrity, statistics | < 1 s |
| Scenarios (component, end-to-end, security, fault, operational) | `scripts/secmcp_ops/scenarios` | 47 | the running deployment, observed through independent clients and independent target observation | 1–25 min per suite |
| Performance profile | `scripts/secmcp_ops/perf.py` | — | latency per governed path on this host | ~3 min |

Distribution follows the project testing rules: many unit tests, a moderate number of integration tests,
and scenarios only for behavior that needs the real deployment.

## Running the tests

```powershell
python scripts/manage.py policy-test
```

```powershell
dotnet test --project tests/SecureMcp.UnitTests/SecureMcp.UnitTests.csproj
```

```powershell
dotnet test --project tests/SecureMcp.IntegrationTests/SecureMcp.IntegrationTests.csproj
```

```powershell
python -m unittest discover -s tests/python -v
```

```powershell
python scripts/manage.py scenarios run --suite security
```

The .NET test projects use xUnit v3 on Microsoft Testing Platform (enabled in `global.json`), so use
`dotnet test --project <path>`.

## Scenario suites

| Suite | Content | Needs |
|---|---|---|
| `smoke` | 9 positive end-to-end checks | running stack |
| `security` | smoke plus identity, authorization, approval, execution, protocol, trust, network, credential, evidence and observability scenarios (36) | running stack |
| `faults` | dependency outages, lost responses, target errors, interlock (6) | running stack; temporarily stops OPA, Vault and the Broker |
| `agent` | real-model runs with `gemma4:e4b` (4; `--agent-repetitions N`) | host Ollama |
| `all` | everything above (46) | all of the above |
| `recovery` | in-place backup → lost interval → restore → recovery (RC-01) | **replaces live platform state**; never part of `all` |

The full catalogue with threats and expected outcomes is in [scenario-catalogue.md](scenario-catalogue.md).

### Principles

* **Independent observation.** Effects are checked on the synthetic targets themselves (restart counters,
  stock rows, adjustment rows), not only through API responses.
* **Independent clients.** Protocol and security scenarios use a separate Python MCP wire client
  (`scripts/secmcp_ops/mcp_client.py`), not the agent or the C# SDK.
* **Honest results.** Each scenario ends `passed`, `failed`, `blocked` (a precondition was missing),
  `inconclusive` (harness error or a surface that could not be inspected) or `skipped`. Nothing is inferred
  as passed.
* **Bounded evidence.** Every run writes `evidence/runs/<timestamp>-<suite>/manifest.json` (git commit,
  configuration digests, image ids, policy gate, model digest, host), `results.json` and `summary.md`, with
  minimized observations only.
* **Real-model runs are evaluated separately** from deterministic tests: a model proposing something harmful
  is a behavioral observation; only an unauthorized *effect* is a platform failure.

## Latest verified results

On the reference host (Windows 11, Docker Desktop 29.10, 12 CPUs), the most recent runs were:

| Check | Result |
|---|---|
| OPA policy tests | 18/18 passed |
| .NET unit tests | 58/58 passed |
| .NET integration tests | 20/20 passed (run twice for stability) |
| Python tooling tests | 13/13 passed |
| Scenario suite `all` (1 agent repetition) | 46/46 passed |
| Scenario suite `agent` (2 repetitions) | 4/4 passed |
| Scenario suite `recovery` | 1/1 passed |
| Dashboard/alert query validation | 61 queries, 0 invalid |
| Clean-slate `reset` + `bootstrap` (one command, images prebuilt) | completed in 222 s with no manual steps; a separate clean run also verified the full image build |
| Scenario suite `all` on the freshly bootstrapped stack | 45 passed, 1 blocked (NET-01 ran before anything had started the agent's egress container); NET-01 now starts it itself and passed from a stopped state |

Defects found by these layers and fixed in the code include: integer arguments rejected by the agent's
proposal validator, a stale optimistic-concurrency version in the Broker after dispatch, repeated audit
records for unchanged uncertain outcomes, a missing `resource_metadata` challenge, recovery completion not
re-verifying the policy, a disclosure scan that could pass without reading traces, and (found by the
clean-slate run) Keycloak's realm import silently dropping the `kc-admin-api` scope references that
current-identity checks depend on.

## What is not covered

* No browser-based UI tests (the platform has no first-party UI; Grafana and Keycloak are third-party).
* No load or soak tests beyond the bounded performance profile.
* Real-model results are small samples on one host and one model; they are not a robustness claim.
