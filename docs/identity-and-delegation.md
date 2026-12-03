# Identity and delegation

> **In plain words:** every request carries a signed "ID card" (an access token) issued by Keycloak. Each
> service accepts only cards addressed to it. An AI agent never has an ID of its own power: a user lends it
> a small, time-limited part of their rights through a **delegation**.

Configuration lives in the realm template
[`deploy/config/keycloak/realm.template.json`](../deploy/config/keycloak/realm.template.json); `manage.py init`
renders it with generated secrets into `deploy/.runtime/keycloak/` (never committed).

## 1. Key terms

| Term | Meaning |
|---|---|
| **Identity provider** | The system users sign in to (here Keycloak). |
| **Realm** | A Keycloak tenant: users, roles and clients. This project uses the realm `secure-mcp`. |
| **Client** | A program registered in Keycloak that obtains tokens (the agent, the Gateway, Grafana …). |
| **Access token (JWT)** | A signed JSON document with claims such as `sub` (subject = user id), `aud` (audience = intended recipient), `azp` (authorized party = the client that obtained it), `exp` (expiry) and roles. |
| **Audience** | Which service may accept the token. A token for the Gateway is rejected by Governance and vice versa. |
| **Service account** | A non-human identity for a service (Gateway, Governance, Broker). |
| **Token exchange** | Swapping one token for another with a different audience, issued by Keycloak itself. |
| **Delegation** | A record created by a user that lets a specific agent client act for them, limited in tools, environments, risk and time. |

## 2. Realm `secure-mcp`

The canonical **issuer** is `https://keycloak.localhost:8443/realms/secure-mcp`. Browsers resolve
`*.localhost` names to the loopback address automatically; containers reach Keycloak as
`https://keycloak:8443`. Keycloak's hostname configuration (`KC_HOSTNAME` with dynamic back-channel URLs)
keeps the issuer identical for both, which is why every service can validate the same tokens.

### Synthetic users

| User | Realm roles | Purpose |
|---|---|---|
| `alice` | requester, operator, inventory-clerk | requester who may restart staging workloads and adjust stock |
| `carol` | requester | read-only requester |
| `bob` | approver | reviewer for high-risk operations |
| `dave` | governance-admin | registry administration |
| `erin` | platform-operator | policy activation, reconciliation, investigation, Grafana, Vault operator |
| `mallory` | — | authenticated, unentitled |

All users have `principal_type=human` and an email address in the reserved `example.test` domain; service
accounts have `principal_type=workload`. Passwords are random values in `deploy/secrets/test-users.json`.

### Clients

| Client | Type | Grants | Used by | Audience of its tokens |
|---|---|---|---|---|
| `mcp-test-client` | public | Authorization Code + PKCE, device | direct MCP clients, scenario runner | `mcp-gateway` |
| `demo-agent` | confidential | device | demonstration agent | `mcp-gateway` |
| `governance-cli` | public | Authorization Code + PKCE, device | management API, operator tooling | `governance-api` (+ optional `vault`) |
| `grafana` | confidential | Authorization Code + PKCE | Grafana sign-in | — |
| `mcp-gateway` | confidential | client credentials, token exchange | Gateway | `governance-service` |
| `governance-service` | confidential | client credentials | Governance | `execution-broker`, Keycloak admin API (read) |
| `execution-broker` | confidential | client credentials | Broker | `governance-service`, `vault`, Keycloak admin API (read) |

The resource-owner password grant (sending a password directly to the token endpoint) is disabled for every
client. The PKCE redirect URI for public clients is `http://127.0.0.1:8765/callback`.

### Client scopes

| Scope | Adds | Assigned to |
|---|---|---|
| `basic`, `profile`, `roles`, `email` | subject, names, realm roles, email | per client |
| `principal-type` | the `principal_type` claim from the user attribute | all clients that call services |
| `aud-mcp-gateway`, `aud-governance-service`, `aud-governance-api`, `aud-execution-broker`, `aud-vault` | one audience each | the clients that need to reach that recipient |
| `keycloak-user-read` | the realm-management `view-users`/`query-users` roles | Governance and Broker (optional) |
| `kc-admin-api` | Keycloak's built-in audience for its admin API | Governance and Broker (optional) |

`bootstrap` reconciles these assignments right after Keycloak starts, because the realm import does not
apply references to Keycloak's built-in `kc-admin-api` scope. Later template changes are applied with
`python scripts/manage.py keycloak-sync`.

## 3. Token validation rules

Every .NET service validates tokens the same way (`src/SecureMcp.ServiceDefaults/Security/JwtValidation.cs`):

| Check | Rule |
|---|---|
| Signature | RS256, ES256 or PS256 with keys from the issuer's JWKS, trusted over TLS with the project CA |
| Issuer | exactly `https://keycloak.localhost:8443/realms/secure-mcp` |
| Audience | the receiving service's own audience |
| Lifetime | not expired, not before; small clock skew allowed |
| Token type | the payload `typ` must be `Bearer` (ID tokens and refresh tokens are refused) |
| Principal | the Gateway and subject evidence require `principal_type=human`; internal APIs require the expected service account (`azp`) |

## 4. Token flow of one governed call

```mermaid
sequenceDiagram
    participant C as Client (alice)
    participant K as Keycloak
    participant G as Gateway
    participant GV as Governance
    C->>K: sign in (PKCE or device flow)
    K-->>C: access token (aud mcp-gateway, sub alice)
    C->>G: tools/call + Bearer token
    G->>G: validate token, require human
    G->>K: token exchange (mcp-gateway credentials,<br/>audience governance-service, scope aud-governance-service)
    K-->>G: subject evidence (aud governance-service, sub alice, azp mcp-gateway)
    G->>K: client credentials (scope aud-governance-service)
    K-->>G: Gateway workload token
    G->>GV: request + Authorization: workload token<br/>+ X-Subject-Token: subject evidence
    GV->>GV: accept evidence only from azp mcp-gateway,<br/>only for human principals
```

The subject-evidence token keeps the **same subject and roles** as the user's token but is addressed to
Governance and names the Gateway as the authorized party. Governance never reads identity from the request
body. Exchanged tokens are cached briefly by the Gateway (keyed by a hash of the user token).

### Live identity re-check

For medium- and high-risk operations, and again in the Broker before every dispatch, the initiator's
**current** state is read from Keycloak's admin API: the user must still exist, be enabled and be human.
Reviewers' current roles are read the same way when they decide. This makes disabling a user effective
immediately, even if they still hold a valid token. Governance and the Broker use read-only service-account
roles (`view-users`, `query-users`) and request the `kc-admin-api` audience for these calls.

## 5. Delegation to the agent

An agent client (registered with `clientKind: agent` in the registry) sees and calls tools only under an
active delegation.

### Creating a delegation

```http
POST https://localhost:9443/api/v1/delegations
Authorization: Bearer <alice's governance-cli token>
Content-Type: application/json

{ "clientId": "demo-agent", "purpose": "restart staging inventory",
  "tools": ["operations.get_workload_status", "operations.restart_workload"],
  "environments": ["staging"], "maxRisk": "medium", "durationMinutes": 15 }
```

| Rule | Enforced by |
|---|---|
| The caller needs the `requester` role | management API authorization |
| Every tool × environment must be granted to the caller's own roles | OPA `securemcp/delegation/decision` |
| Maximum duration 30 minutes | Governance |
| `maxRisk` is one of `low`, `medium`, `high` | policy and Governance |
| Revocation (`POST /api/v1/delegations/{grantId}/revoke`) is a restrictive change ordered through the security gate | Governance |

### Using a delegation

The agent sends the grant id in the HTTP header `X-SecureMcp-Delegation`. Governance loads the grant and
passes it to policy. A call is permitted only if the grant is active and covers the tool, the target's
environment and the operation's **effective** risk. Discovery for an agent lists only tools covered by the
grant. Without a delegation, the agent sees no protected tools at all.

## 6. Workload identities

Service accounts authenticate with client secrets delivered as Docker secrets
(`/run/secrets/<name>_client_secret`). Tokens are requested per recipient scope and cached until shortly
before expiry. The Broker's token with audience `vault` (and `azp=execution-broker`,
`principal_type=workload`) is the only identity that can log in to Vault's `execution-broker` role.

## 7. Operator access

Operators sign in through `governance-cli`. For Vault administration the operator tooling requests the
optional `aud-vault` scope and logs in to Vault's `platform-operator` role (see
[credentials-and-vault.md](credentials-and-vault.md)). Grafana accepts only users with the
`platform-operator` realm role.

### Signing in from scripts

The Python tooling signs in test users with the real Authorization Code + PKCE flow by submitting
Keycloak's own login form (`scripts/secmcp_ops/identity.py`); for the agent's device flow it approves the
device code the same way. Tokens stay in memory and are never written to disk.

## 8. How it is verified

| Behavior | Evidence |
|---|---|
| Missing, tampered, wrong-audience and workload tokens are refused at the Gateway | scenarios ID-01…ID-04 |
| An authenticated user without roles cannot act | ID-05 |
| Only reviewers can see or decide approvals | AP-01 |
| Only platform operators can sign in to Grafana | OBS-02 |
| Agents need a delegation; delegation cannot exceed the user's rights or risk ceiling | policy tests `test_agent_without_delegation_is_denied`, `test_delegation_cannot_exceed_own_entitlement`, `test_agent_delegation_risk_ceiling_blocks_high_risk` |
