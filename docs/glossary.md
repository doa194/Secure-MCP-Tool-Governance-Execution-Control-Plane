# Glossary

> **In plain words:** short explanations of the words used across this documentation, in alphabetical
> order. Where a term is explained in depth, the last column links there.

| Term | Meaning in this project | More |
|---|---|---|
| **Admission (consumption)** | The Broker's one-time claim of an execution authority. A database operation guarantees that exactly one execution is admitted, even when many try at once. | [approvals-and-execution-authority.md](approvals-and-execution-authority.md) |
| **Agent** | An AI program that proposes tool calls. Here: the demonstration agent with a local model, wrapped in a deterministic controller. | [demonstration-agent.md](demonstration-agent.md) |
| **Approval** | A human reviewer's decision on a high-risk request, bound to the request's intent digest. Decided once, usable for 5 minutes. | [approvals-and-execution-authority.md](approvals-and-execution-authority.md) |
| **Audience (`aud`)** | The service a token is meant for. A token for the Gateway (`mcp-gateway`) is refused by Governance and the other way round. | [identity-and-delegation.md](identity-and-delegation.md) |
| **Audit chain** | An append-only list of events where each event contains the hash of the previous one, so edits, deletions and reordering are detectable. Governance and the Broker each keep one. | [audit-and-evidence.md](audit-and-evidence.md) |
| **Baseline risk** | The risk a tool has before looking at the target or arguments (from its contract). Policy can only raise it. | [authorization-and-policy.md](authorization-and-policy.md) |
| **Broker (Execution Broker)** | The only component allowed to call protected servers. It verifies everything again before executing. | [execution-broker.md](execution-broker.md) |
| **Canonical JSON** | One unique byte form of a JSON value (RFC 8785 subset), so two programs compute the same hash for the same data. | [audit-and-evidence.md](audit-and-evidence.md) |
| **Checkpoint** | An operator's Ed25519 signature over the head of an audit chain, kept outside the database. Detects even a careful rewrite or a rollback. | [audit-and-evidence.md](audit-and-evidence.md) |
| **Contract revision** | The approved definition of a governed tool: schema, argument mapping, target argument, baseline risk, retry safety, credential profile, result projection. | [tool-registry-and-trust.md](tool-registry-and-trust.md) |
| **Credential profile** | A reviewed description of which Vault credential the Broker may fetch, for which recipient and environment. | [credentials-and-vault.md](credentials-and-vault.md) |
| **Criticality** | A property of a target (`standard` or `critical`) from the registry. Critical targets raise the risk. | [configuration-reference.md](configuration-reference.md#4-tool-registry-document) |
| **Decision contract v1** | The exact shape of OPA's answer (`outcome`, `effective_risk`, `reason_codes`, `obligations`). Anything else is treated as a technical failure. | [authorization-and-policy.md](authorization-and-policy.md) |
| **Delegation** | A time-limited grant from a person that lets an agent act for them on specific tools and environments, up to a maximum risk. | [identity-and-delegation.md](identity-and-delegation.md) |
| **Device flow** | An OAuth sign-in for programs without a browser: the program shows a code, the person confirms it in a browser. Used by the agent. | [identity-and-delegation.md](identity-and-delegation.md) |
| **Dispatch commitment** | A record created just before the Broker sends one specific attempt to a protected server. Restrictions after it cannot be applied to that attempt; restrictions before it stop it. | [execution-broker.md](execution-broker.md) |
| **Effect** | What actually happened at the target: `confirmed_success`, `confirmed_no_effect`, `confirmed_failure`, `not_dispatched` or `unknown`. | [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md) |
| **Effective risk** | `low`, `medium`, `high` or `prohibited`, computed by policy for one concrete request. | [authorization-and-policy.md](authorization-and-policy.md) |
| **Egress filter** | Firewall rules in the agent's network namespace that allow only the Gateway, Keycloak and host Ollama. | [deployment-and-network-security.md](deployment-and-network-security.md) |
| **Elicitation** | An MCP mechanism for asking the person for input through a form. Used for requester clarification. | [mcp-protocol-profile.md](mcp-protocol-profile.md) |
| **Evidence package** | The bounded output of a scenario or performance run: `manifest.json`, `results.json`, `summary.md`. | [testing-strategy.md](testing-strategy.md) |
| **Execution authority** | A single-use, 60-second permission for the Broker to execute exactly one bound intent. | [approvals-and-execution-authority.md](approvals-and-execution-authority.md) |
| **Fail closed** | When a check cannot be completed, the protected action does not happen. | [security-model.md](security-model.md) |
| **Gateway** | The MCP server clients connect to. It authenticates callers and forwards to Governance; it decides nothing itself. | [architecture.md](architecture.md) |
| **Governance (service)** | The decision-maker: registry, policy decisions, approvals, authorities, audit. | [architecture.md](architecture.md) |
| **Governed outcome** | The result category of a tool call: `completed`, `denied`, `pending_approval`, `accepted`, `validation_failed`, `rejected`, `expired`, `cancelled`, `failed`, `uncertain`, `unavailable`. | [mcp-protocol-profile.md](mcp-protocol-profile.md#5-results-of-toolscall) |
| **Governed tool** | A tool exposed by the Gateway whose calls pass identity, policy, approval and the Broker. | [concepts-explained.md](concepts-explained.md) |
| **Intent (operation intent)** | The exact operation to perform (tool, contract, route, target, arguments, initiator), canonicalized and hashed. Approvals and authorities are bound to its digest. | [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md) |
| **Invariant (INV-xx)** | A security rule that must always hold, such as "no model-derived authority". | [security-model.md](security-model.md) |
| **Least privilege** | Every component and person gets only the rights needed for its job. | [security-model.md](security-model.md) |
| **MCP** | Model Context Protocol: a JSON-RPC protocol through which AI clients discover and call tools on servers. | [mcp-protocol-profile.md](mcp-protocol-profile.md) |
| **MRTR (multi-round-trip request)** | The server answers `input_required` and the client repeats the call with the requested input. Used for requester clarification. | [mcp-protocol-profile.md](mcp-protocol-profile.md#7-requester-clarification-multi-round-trip-requests) |
| **Obligation** | Something the application must do for a decision to hold, such as `human_approval` or `current_identity_revalidation`. | [authorization-and-policy.md](authorization-and-policy.md) |
| **OPA (Open Policy Agent)** | The policy engine that evaluates the Rego rules. | [authorization-and-policy.md](authorization-and-policy.md) |
| **PKCE** | Proof Key for Code Exchange: protects the OAuth Authorization Code flow against stolen codes. | [identity-and-delegation.md](identity-and-delegation.md) |
| **Projection (result projection)** | Passing back only allowlisted, simple result fields from a protected server. | [tool-registry-and-trust.md](tool-registry-and-trust.md) |
| **Protected MCP server** | An upstream MCP server whose tools have real effects; reachable only by the Broker. | [architecture.md](architecture.md) |
| **Quarantine** | Trust state for a tool revision whose upstream definition changed; it cannot be listed or invoked until explicitly restored. | [tool-registry-and-trust.md](tool-registry-and-trust.md) |
| **Receipt** | The protected server's own record of an operation, keyed by the operation id. Used for reconciliation. | [execution-broker.md](execution-broker.md) |
| **Reconciliation** | Establishing an uncertain outcome from the target's receipt, without re-executing. | [execution-broker.md](execution-broker.md) |
| **Recovery interlock** | A file outside the database that blocks protected work during restore and recovery. | [backup-and-recovery.md](backup-and-recovery.md) |
| **Rego** | OPA's policy language. | [authorization-and-policy.md](authorization-and-policy.md) |
| **Requester clarification** | Asking the person (not the model) to choose a missing target from the targets they are allowed to use. | [mcp-protocol-profile.md](mcp-protocol-profile.md#7-requester-clarification-multi-round-trip-requests) |
| **Restore drill** | Restoring a backup into a disposable, isolated container to prove it works, without touching live state. | [backup-and-recovery.md](backup-and-recovery.md) |
| **Scenario** | An automated experiment against the running platform that checks real effects. | [scenario-catalogue.md](scenario-catalogue.md) |
| **Security gate** | A database row used as a lock that orders restrictive changes (disable, revoke, close) against admissions; also the maintenance switch. | [approvals-and-execution-authority.md](approvals-and-execution-authority.md) |
| **Shamir unseal** | Vault's key is split into 3 shares; any 2 are needed to unseal it after a restart. | [credentials-and-vault.md](credentials-and-vault.md) |
| **Submission key** | An optional client-supplied key that makes repeating the same call safe: the same key returns the same operation. | [mcp-protocol-profile.md](mcp-protocol-profile.md) |
| **Subject evidence** | Proof, obtained by token exchange, that tells Governance which user is calling through the Gateway. | [identity-and-delegation.md](identity-and-delegation.md) |
| **Tasks** | An MCP extension for long-running work: a call returns a task handle that the client polls. | [mcp-protocol-profile.md](mcp-protocol-profile.md#6-tasks-2026-07-28-extension) |
| **Token exchange** | Keycloak swaps one token for another with a different audience, so each service receives a token meant only for it. | [identity-and-delegation.md](identity-and-delegation.md) |
| **Trust state** | The registry state of a tool revision: candidate, trusted, quarantined, rejected or retired. | [tool-registry-and-trust.md](tool-registry-and-trust.md) |
| **Uncertain outcome** | The effect may or may not have happened (for example the response was lost). Never shown as success and never retried automatically. | [governed-invocation-lifecycle.md](governed-invocation-lifecycle.md#3-states-of-an-invocation) |
| **Vault** | HashiCorp Vault: stores downstream credentials and creates temporary database users. | [credentials-and-vault.md](credentials-and-vault.md) |
