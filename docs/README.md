# Documentation

Start with the [project README](../README.md) for a short introduction. The documents below are grouped by
the question they answer.

## Understand the system

| Document | Answers |
|---|---|
| [architecture.md](architecture.md) | What are the components, responsibilities and trust boundaries? |
| [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md) | What happens, step by step, when a tool is called? |
| [design-decisions.md](design-decisions.md) | Why is it built this way, and what does it cost? |
| [security-model.md](security-model.md) | Which invariants hold, how, and how are they verified? |
| [glossary.md](glossary.md) | What do the terms mean? |

## Concerns in depth

| Document | Topic |
|---|---|
| [identity-and-delegation.md](identity-and-delegation.md) | users, clients, tokens, token exchange, agent delegation |
| [authorization-and-policy.md](authorization-and-policy.md) | OPA bundle, decision contract, risk, controlled policy activation |
| [approvals-and-execution-authority.md](approvals-and-execution-authority.md) | human review, single-use authority, replay protection |
| [execution-broker.md](execution-broker.md) | independent verification, dispatch, effects, uncertainty, reconciliation |
| [credentials-and-vault.md](credentials-and-vault.md) | Vault bootstrap, custody, policies, just-in-time credentials |
| [mcp-protocol-profile.md](mcp-protocol-profile.md) | supported MCP revisions, Tasks, clarification, auth discovery |
| [tool-registry-and-trust.md](tool-registry-and-trust.md) | tool contracts, enrollment, trust states, drift |
| [demonstration-agent.md](demonstration-agent.md) | the agent, its controller, local inference, containment |
| [data-and-persistence.md](data-and-persistence.md) | databases, roles, migrations, transactions, security gate |
| [audit-and-evidence.md](audit-and-evidence.md) | audit chains, signed checkpoints, investigation |
| [deployment-and-network-security.md](deployment-and-network-security.md) | Compose layout, networks, hardening, egress filter |
| [observability.md](observability.md) | telemetry, dashboards, alerts, access |

## Run and operate

| Document | Use it to |
|---|---|
| [setup-guide.md](setup-guide.md) | install, bootstrap, verify, stop and clean up |
| [operations-runbook.md](operations-runbook.md) | do routine operator tasks |
| [backup-and-recovery.md](backup-and-recovery.md) | back up, drill and restore safely |
| [troubleshooting.md](troubleshooting.md) | fix common problems |
| [configuration-reference.md](configuration-reference.md) | find settings and generated files |
| [management-api.md](management-api.md) | call the management API |

## Verify

| Document | Contents |
|---|---|
| [testing-strategy.md](testing-strategy.md) | test layers, how to run them, latest results |
| [scenario-catalogue.md](scenario-catalogue.md) | every scenario with its threat and expected outcome |
| [performance.md](performance.md) | measured latency and its causes |

## Plan beyond this deployment

| Document | Contents |
|---|---|
| [production-considerations.md](production-considerations.md) | implemented vs simplified vs needed for production |
| [limitations-and-open-decisions.md](limitations-and-open-decisions.md) | known limitations and decisions for the owner |
| [codebase-guide.md](codebase-guide.md) | where things live in the repository |

## Decision records

The accepted architectural decision records are in [`adr/`](adr/), starting with
[`Secure-MCP-Tool-Governance-High-Level-ADR-v2.md`](adr/Secure-MCP-Tool-Governance-High-Level-ADR-v2.md).
