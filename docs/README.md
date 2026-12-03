# Documentation

Start with the [project README](../README.md) for a short introduction. The documents below are grouped by
the question they answer. If you are new, read them in this order:
[concepts-explained](concepts-explained.md) → [getting-started-tutorial](getting-started-tutorial.md) →
[architecture](architecture.md) → [verification-evidence](verification-evidence.md).

## Start here

| Document | Answers |
|---|---|
| [concepts-explained.md](concepts-explained.md) | What is this, in plain language, and why does each piece exist? |
| [getting-started-tutorial.md](getting-started-tutorial.md) | How do I use it myself, step by step, with real outputs? |
| [faq.md](faq.md) | Short answers to common questions |
| [glossary.md](glossary.md) | What do the terms mean? |

## Understand the system

| Document | Answers |
|---|---|
| [architecture.md](architecture.md) | What are the components, contracts, data owners and trust boundaries? |
| [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md) | What happens, step by step, when a tool is called? |
| [design-decisions.md](design-decisions.md) | Why is it built this way, what were the alternatives, and what does it cost? |
| [security-model.md](security-model.md) | Which security invariants hold, how, and how are they verified? |
| [threat-model.md](threat-model.md) | Which attacks were considered, what stops each one, and what risk remains? |

## Concerns in depth

| Document | Topic |
|---|---|
| [identity-and-delegation.md](identity-and-delegation.md) | users, clients, tokens, token exchange, agent delegation |
| [authorization-and-policy.md](authorization-and-policy.md) | OPA bundle, decision contract, risk, controlled policy activation |
| [approvals-and-execution-authority.md](approvals-and-execution-authority.md) | human review, single-use authority, replay protection, security gate |
| [execution-broker.md](execution-broker.md) | independent verification, dispatch, effects, uncertainty, reconciliation |
| [credentials-and-vault.md](credentials-and-vault.md) | Vault bootstrap, custody, policies, just-in-time credentials |
| [mcp-protocol-profile.md](mcp-protocol-profile.md) | supported MCP revisions, wire examples, Tasks, clarification, errors |
| [tool-registry-and-trust.md](tool-registry-and-trust.md) | tool contracts, enrollment, trust states, drift and quarantine |
| [demonstration-agent.md](demonstration-agent.md) | the AI agent, its controller, local inference, containment, real-model results |
| [data-and-persistence.md](data-and-persistence.md) | databases, roles, migrations, transactions |
| [audit-and-evidence.md](audit-and-evidence.md) | audit chains, signed checkpoints, investigation, evidence packages |
| [deployment-and-network-security.md](deployment-and-network-security.md) | Compose layout, images, networks, hardening, egress filter, TLS |
| [observability.md](observability.md) | traces, metrics, logs, dashboards, alerts, access |

## Run and operate

| Document | Use it to |
|---|---|
| [setup-guide.md](setup-guide.md) | install, bootstrap, verify, stop and clean up |
| [operations-runbook.md](operations-runbook.md) | do routine operator tasks and handle alerts |
| [backup-and-recovery.md](backup-and-recovery.md) | back up, drill and restore safely |
| [management-api.md](management-api.md) | call the management API (approvals, registry, policy, investigation) |
| [configuration-reference.md](configuration-reference.md) | find settings, policy data, the registry document and generated files |
| [troubleshooting.md](troubleshooting.md) | fix common problems |

## Proof and testing

| Document | Contents |
|---|---|
| [verification-evidence.md](verification-evidence.md) | recorded output of the running platform for every major claim, and how to reproduce it |
| [testing-strategy.md](testing-strategy.md) | test layers, why each behavior is tested where it is, how to run, current results |
| [test-reference.md](test-reference.md) | every policy, unit, integration and tooling test by name and what it protects |
| [scenario-catalogue.md](scenario-catalogue.md) | all 47 live scenarios with threat, steps, pass criteria and latest result |
| [performance.md](performance.md) | measured latency, a traced request, design limits |

## Beyond this deployment

| Document | Contents |
|---|---|
| [production-considerations.md](production-considerations.md) | implemented vs simplified vs needed for production |
| [limitations-and-open-decisions.md](limitations-and-open-decisions.md) | known limitations and decisions for the owner |
| [codebase-guide.md](codebase-guide.md) | where things live in the repository and how to make common changes |

## Decision records

The accepted architecture decision records are in [`adr/`](adr/), starting with
[`Secure-MCP-Tool-Governance-High-Level-ADR-v2.md`](adr/Secure-MCP-Tool-Governance-High-Level-ADR-v2.md).
