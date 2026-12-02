# Glossary

| Term | Meaning in this project |
|---|---|
| **MCP** | Model Context Protocol: a JSON-RPC protocol through which AI clients discover and call tools on servers. |
| **Governed tool** | A tool exposed by the Gateway whose calls go through identity, policy, approval and the Broker. |
| **Protected MCP server** | An upstream MCP server whose tools have real effects; reachable only by the Broker. |
| **Contract revision** | The approved definition of a governed tool: schema, argument mapping, target argument, risk, retry safety, credential profile, result projection. |
| **Intent** | The exact operation to perform (tool, contract, route, target, arguments, initiator), canonicalized and hashed. Approvals and authorities are bound to its digest. |
| **Canonical JSON** | A unique byte representation of JSON (RFC 8785 subset) so that two components compute the same hash. |
| **Effective risk** | `low`, `medium`, `high` or `prohibited`, computed by policy; only escalates from the tool's baseline. |
| **Obligation** | Something the application must do for an ALLOW to hold, e.g. `human_approval`, `current_identity_revalidation`. |
| **Delegation** | A time-bounded grant from a user that lets an agent act for them on specific tools, environments and up to a maximum risk. |
| **Subject evidence** | A token obtained by token exchange that proves to Governance which user is calling through the Gateway. |
| **Execution authority** | A single-use, 60-second permission for the Broker to execute one bound intent. |
| **Admission / consumption** | The Broker's one-time claim of an authority for its execution. |
| **Dispatch commitment** | Permission for one specific attempt, recorded just before sending it to the protected server. |
| **Security gate** | A database row used as a reader/writer lock that orders restrictive changes against admissions. |
| **Recovery interlock** | A file outside the database that blocks protected progression during restore/recovery. |
| **Effect** | What the target reports actually happened: `confirmed_success`, `confirmed_no_effect`, `confirmed_failure`, `not_dispatched` or `unknown`. |
| **Uncertain outcome** | The effect may or may not have happened (e.g. response lost); never presented as success and never retried automatically. |
| **Reconciliation** | Establishing an uncertain outcome from the target's receipt for the same operation key. |
| **Quarantine** | Trust state for a tool revision whose upstream definition drifted; it cannot be listed or invoked. |
| **Tasks** | MCP extension for long-running work: a call returns a task handle that the client polls. |
| **MRTR** | Multi-round-trip request: the server answers `input_required` and the client repeats the call with the requested input (used here for requester clarification). |
| **Checkpoint** | An operator's Ed25519 signature over the head of an audit chain, kept outside the database. |
| **Evidence package** | The bounded output of a scenario or performance run: manifest, results and summary. |
| **Fail closed** | When a check cannot be completed, the protected action does not happen. |
