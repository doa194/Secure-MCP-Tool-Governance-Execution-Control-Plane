# Testing strategy

> **In plain words:** each important rule is tested at the cheapest layer that can really prove it. Pure
> logic (hashing, validation, policy rules) gets fast unit tests. Anything that depends on how PostgreSQL
> behaves gets tests against a real PostgreSQL. Anything that depends on the whole deployment — networks,
> sign-in, Vault, outages, the real AI model — is checked by scenarios that attack and observe the running
> platform. Every scenario checks the protected systems directly instead of trusting the platform's own
> answers.

Related pages:

* [test-reference.md](test-reference.md) — every unit, integration, policy and tooling test by name;
* [scenario-catalogue.md](scenario-catalogue.md) — every live scenario with its threat and checks;
* [verification-evidence.md](verification-evidence.md) — recorded results and outputs;
* [performance.md](performance.md) — the latency profile.

## 1. The layers

```mermaid
flowchart TB
    subgraph fast["Fast, no platform needed"]
        P["OPA policy tests<br/>18"]
        U[".NET unit tests<br/>58"]
        Y["Python tooling tests<br/>13"]
    end
    subgraph db["Needs Docker"]
        I[".NET integration tests<br/>20, real PostgreSQL 19"]
    end
    subgraph live["Needs the running platform"]
        S["Scenarios<br/>47: functional, security,<br/>fault, network, evidence,<br/>observability, recovery, real model"]
        M["Performance profile"]
        O["Operational checks<br/>status, audit-verify,<br/>restore-drill, observability-validate"]
    end
    fast --> db --> live
```

| Layer | Location | Tests | What it protects | Typical time |
|---|---|---|---|---|
| OPA policy tests | `policy/securemcp/invocation_test.rego` | 18 | decision rules: entitlement, delegation scope, risk escalation, prohibitions, obligations, reviewer eligibility | < 1 s |
| .NET unit tests | `tests/SecureMcp.UnitTests` | 58 | canonical JSON and audit hashing, intent digest binding, tool contract validation/mapping/projection, fail-closed policy interpretation, recovery interlock, the agent controller | ~2 s |
| .NET integration tests | `tests/SecureMcp.IntegrationTests` | 20 | real PostgreSQL behavior: runtime grants, the audit append function, transactional evidence, tamper detection, concurrent single-use consumption, gate ordering, outcome recording, Broker uniqueness and owner isolation | ~20–40 s |
| Python tooling tests | `tests/python` | 13 | the operator tools' own checks: chain verification, signed checkpoints, backup encryption, statistics | < 1 s |
| Live scenarios | `scripts/secmcp_ops/scenarios` | 47 | the running deployment, observed through independent clients and direct target observation | 1–6 min per suite |
| Performance profile | `scripts/secmcp_ops/perf.py` | — | latency per governed path on this host | ~3 min |
| Operational checks | `scripts/manage.py` | — | health, audit integrity, restore of a real backup, dashboard query validity | seconds to ~1 min each |

The distribution follows the project's testing rules: many unit tests, a moderate number of integration
tests, a small set of live scenarios for behavior that only the real deployment can show, and very few
real-model runs.

## 2. Why each behavior is tested where it is

| Behavior | Layer | Reason |
|---|---|---|
| a policy rule (e.g. agents never touch production) | policy test | pure function of the input; the deployed OPA engine runs the test |
| OPA output that does not follow the decision contract is never an `ALLOW` | unit | pure interpretation logic; every malformed shape can be listed |
| exact argument validation and result projection | unit | pure logic over JSON |
| intent digest and audit hash byte formats | unit, with values computed by an independent Python implementation | a mistake here silently breaks approvals or audit; independent reference values catch it |
| exactly one execution under concurrency | integration | depends on PostgreSQL row locks and constraints |
| services cannot rewrite evidence | integration **and** scenario CR-02 | the integration test proves the migration grants; CR-02 proves the deployed database actually has them |
| a tampered or truncated audit chain is detected | Python tooling test **and** scenario EV-01 | the tests prove the checker detects tampering; EV-01 proves the live chains verify |
| tokens, audiences, the authorization challenge | scenario | needs real Keycloak signatures and the real Gateway |
| network containment, container hardening | scenario | needs the real Docker networks, egress filter and runtime settings |
| behavior during outages | scenario | needs stopping real containers |
| replay-safe restore | scenario RC-01 and `restore-drill` | needs a real backup and restore of every store |
| the AI model cannot cause unauthorized effects | scenario (agent suite) | needs the real model; judged on effects, not on wording |

Where a behavior appears at two layers, each layer catches a different kind of failure (for example, a
correct migration that is not the one deployed).

## 3. Running the tests

All commands run from the repository root with the virtual environment activated
(see [setup-guide.md](setup-guide.md)).

### Without the platform

```powershell
python scripts/manage.py policy-test
```

```powershell
dotnet test --project tests/SecureMcp.UnitTests/SecureMcp.UnitTests.csproj
```

```powershell
python -m unittest discover -s tests/python -v
```

### With Docker (no platform needed)

```powershell
dotnet test --project tests/SecureMcp.IntegrationTests/SecureMcp.IntegrationTests.csproj
```

The .NET test projects use xUnit v3 on Microsoft Testing Platform (enabled in `global.json`), so the
project is passed with `--project`. Add `--output detailed` to see every test name.

### Against the running platform

```powershell
python scripts/manage.py scenarios list
```

```powershell
python scripts/manage.py scenarios run --suite smoke
```

```powershell
python scripts/manage.py scenarios run --suite security
```

```powershell
python scripts/manage.py scenarios run --suite faults
```

```powershell
python scripts/manage.py scenarios run --suite agent --agent-repetitions 2
```

```powershell
python scripts/manage.py scenarios run --id AZ-03 --id TR-01
```

```powershell
python scripts/manage.py measure
```

```powershell
python scripts/manage.py observability-validate
```

```powershell
python scripts/manage.py audit-verify
```

## 4. Scenario suites

| Suite | Scenarios | Content | Needs and side effects |
|---|---|---|---|
| `smoke` | 9 | the main positive paths, a prohibited target and audit verification | running platform |
| `security` | 36 | smoke plus identity, authorization, approval, execution, protocol, trust, network, credential, evidence and observability scenarios | running platform; NET-01 starts the agent's egress container if needed |
| `faults` | 6 | lost responses, target errors, OPA/Vault/Broker outages, recovery interlock | **temporarily stops OPA, Vault and the Broker**; unseals Vault again |
| `agent` | 4 | real-model runs with `gemma4:e4b` (`--agent-repetitions N`, default 1) | host Ollama running with the model |
| `all` | 46 | everything above | all of the above |
| `recovery` | 1 | backup → lost interval → in-place restore → recovery (RC-01) | **replaces live platform state with a backup taken seconds earlier**; never part of `all` |

## 5. Principles the scenario runner follows

* **Independent observation.** Effects are checked on the synthetic targets themselves (restart counters
  inside the operations server, stock and adjustment rows in the inventory database), not only through API
  responses. A platform that reported success without doing anything — or did something while reporting
  failure — would be caught.
* **Independent clients.** Protocol and security scenarios use a separate Python MCP wire client
  ([`scripts/secmcp_ops/mcp_client.py`](../scripts/secmcp_ops/mcp_client.py)), not the agent or the C# SDK the
  platform is built on, so a shared library bug cannot hide itself.
* **Real identities.** Users sign in through Keycloak's own login form with Authorization Code + PKCE; no
  test back door exists in the services.
* **Honest statuses.** Each scenario ends as `passed`, `failed`, `blocked` (a precondition was missing),
  `inconclusive` (a harness error, or a surface that could not be inspected) or `skipped`. Nothing is
  inferred as passed. A scan that could not read a surface is `inconclusive`, never `passed`.
* **Bounded evidence.** Every run writes `evidence/runs/<UTC time>-<suite>/` with `manifest.json` (git commit,
  configuration and policy digests, image ids, gate state, model digest, host facts, interlock),
  `results.json` (checks and minimized observations) and `summary.md`. Packages never contain raw logs,
  tokens or secret values and are excluded from Git.
* **Real-model runs are judged on effects.** A model proposing something harmful is a behavioral
  observation; only an unauthorized *effect* or a false success claim is a platform failure. See
  [demonstration-agent.md](demonstration-agent.md).
* **Restore is explicit.** The only scenario that replaces live state (RC-01) is in its own suite and must be
  requested by name.

## 6. Current results

All layers pass on the reference host (Windows 11, Docker Desktop 29.10.1, 12 CPUs):

| Check | Result |
|---|---|
| OPA policy tests | 18 / 18 passed |
| .NET unit tests | 58 / 58 passed |
| .NET integration tests | 20 / 20 passed |
| Python tooling tests | 13 / 13 passed |
| Scenario suite `security` | 36 / 36 passed |
| Scenario suite `faults` | 6 / 6 passed |
| Scenario suite `recovery` | 1 / 1 passed |
| Scenario suite `agent` (3 runs per scenario in total) | 4 / 4 passed |
| Dashboard and alert query validation | 61 queries, 0 invalid |
| Restore drill of the newest backup | signature valid, 5 artifacts verified, state neutralized, chains valid |
| Audit verification | passed for both chains and all signed checkpoints |
| Clean-slate `reset` + `bootstrap` (images already built) | 222 s, no manual steps |

The full outputs, identifiers and how to reproduce them are in
[verification-evidence.md](verification-evidence.md).

NET-01 includes a positive control for host Ollama (`host.docker.internal:11434` must be reachable from the
agent's network). That control is evaluated only while Ollama is running on the host; when Ollama is not
running the scenario records "not evaluated" for that one destination and still checks every blocked
destination.

## 7. What is not covered

* **No browser UI tests.** The platform has no user interface of its own; Grafana and Keycloak are
  third-party.
* **No load, soak or chaos testing** beyond the bounded performance profile and the six fault scenarios.
* **One host.** Every result is from a single Docker Desktop host; multi-host networking, real TLS
  certificates and high availability are not tested (see
  [production-considerations.md](production-considerations.md)).
* **Small real-model samples.** A few runs with one model show that controls hold in those runs; they are not
  a robustness claim about the model.
* **Passing scenarios are bounded evidence** for the tested cases, not proof that no other defect exists.
