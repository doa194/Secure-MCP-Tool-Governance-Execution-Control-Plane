# Identity and delegation

How users, services and the agent authenticate, which tokens exist, and how a user delegates limited
authority to the agent. Configuration lives in the realm template
[`deploy/config/keycloak/realm.template.json`](../deploy/config/keycloak/realm.template.json), rendered with
generated secrets into `deploy/.runtime/keycloak/` (never committed).

## Realm `secure-mcp`

The canonical issuer is `https://keycloak.localhost:8443/realms/secure-mcp`. Browsers resolve
`*.localhost` to the loopback address; containers reach Keycloak as `https://keycloak:8443` (Keycloak's
hostname v2 configuration keeps the issuer constant while back-channel URLs follow the request).

### Synthetic test users

| User | Realm roles | Purpose |
|---|---|---|
| `alice` | requester, operator, inventory-clerk | requester who may restart workloads and adjust stock in staging |
| `carol` | requester | requester without change rights |
| `bob` | approver | reviewer for High-risk operations |
| `dave` | governance-admin | registry administration (trust, enable/disable) |
| `erin` | platform-operator | policy activation, reconciliation, audit investigation, Grafana, Vault operator |
| `mallory` | — | authenticated but unentitled |

Passwords are random values in `deploy/secrets/test-users.json`. Every user has the attribute
`principal_type=human`; service accounts have `principal_type=workload`.

### Clients

| Client | Type | Used by | Token audience |
|---|---|---|---|
| `mcp-test-client` | public, Authorization Code + PKCE (and device grant) | direct MCP clients, scenario runner | `mcp-gateway` |
| `demo-agent` | confidential, device grant | demonstration agent | `mcp-gateway` |
| `governance-cli` | public, Authorization Code + PKCE (and device grant) | management API, operator tooling | `governance-api` (optional `vault` for operators) |
| `grafana` | confidential, Authorization Code + PKCE | Grafana sign-in | — |
| `mcp-gateway` | confidential, service account, token exchange | Gateway | `governance-service` |
| `governance-service` | confidential, service account | Governance | `execution-broker`, Keycloak admin API (read) |
| `execution-broker` | confidential, service account | Broker | `governance-service`, `vault`, Keycloak admin API (read) |

Audiences are added by dedicated client scopes (`aud-*`), so a token is only accepted by its intended
recipient. The resource-owner password grant is disabled everywhere.

## Token flow for a governed call

1. The client signs the user in (PKCE or device flow) and calls the Gateway with an access token for
   `mcp-gateway`.
2. The Gateway validates it and performs **standard token exchange** (Keycloak V2) with its own client
   credentials, requesting audience `governance-service` and the scope `aud-governance-service`. The result
   is *subject evidence*: same subject and roles, audience Governance, authorized party `mcp-gateway`.
3. The Gateway calls Governance with its own workload token (`Authorization`) plus the subject evidence
   (`X-Subject-Token`). Governance accepts subject evidence only from the Gateway and only for human
   principals.
4. For Medium and High risk, and again in the Broker before dispatch, the initiator's **current** state
   (exists, enabled, `principal_type=human`) is read from the Keycloak admin API with a narrow read-only
   service-account role (`view-users`, `query-users`) and the `kc-admin-api` audience scope.

## Delegation to the agent

An agent client (`client_kind: agent` in the registry) acts only under an explicit, time-bounded
delegation created by the user:

```http
POST https://localhost:9443/api/v1/delegations           (role requester)
{ "clientId": "demo-agent", "purpose": "...", "tools": ["operations.restart_workload"],
  "environments": ["staging"], "maxRisk": "medium", "durationMinutes": 15 }
```

* OPA (`securemcp/delegation/decision`) only permits tools and environments the user's own roles grant.
* Maximum duration is 30 minutes; grants can be listed and revoked (`/api/v1/delegations/{id}/revoke`).
* The agent passes the grant id in the `X-SecureMcp-Delegation` header; Governance resolves it and policy
  checks tool, environment and that the operation's effective risk does not exceed `maxRisk`.
* Revocation goes through the security gate, so an in-flight authority issued under the grant is
  invalidated before it can be admitted.

## Workload identities

Service accounts authenticate with client secrets delivered as Docker secrets
(`/run/secrets/*_client_secret`). The Broker's workload token (audience `vault`, `azp=execution-broker`,
`principal_type=workload`) is the only identity that can log in to Vault's `execution-broker` role.

## Operator access

Platform operators sign in through `governance-cli`. For Vault administration the operator tooling requests
the optional `aud-vault` scope and logs in to Vault's `platform-operator` JWT role (see
[credentials-and-vault.md](credentials-and-vault.md)). Grafana accepts only users with the
`platform-operator` role (strict role mapping).

## Changing the realm after first import

Keycloak imports the realm only when it does not exist. The import also ignores references to Keycloak's
built-in `kc-admin-api` scope, so `bootstrap` reconciles client-scope assignments right after Keycloak
starts. Client-scope changes made later to the template are applied the same way with
`python scripts/manage.py keycloak-sync`; other changes require the Keycloak admin console or a fresh
environment.
