# Credentials and Vault

> **In plain words:** the passwords and API keys of the protected systems live in a locked safe (Vault).
> The safe opens only with two of three key pieces. Only the Broker can borrow a key, only for one job, and
> database keys are created fresh for each job and destroyed afterwards. Nobody keeps a master key.

Implementation: `scripts/secmcp_ops/vault.py` (operator side) and
`src/SecureMcp.Broker/Credentials/VaultCredentialProvider.cs` (Broker side).

## 1. Deployment

| Setting | Value | Why |
|---|---|---|
| Version | HashiCorp Vault 2.2.2, digest-pinned image | |
| Storage | integrated Raft on the `vault-data` volume | persistent single node |
| Listener | TLS with the project CA, minimum TLS 1.2 | |
| UI | disabled | smaller attack surface |
| `disable_mlock` | `true` | recommended with integrated storage; the container gets no `IPC_LOCK` capability |
| Audit | native file device at `/vault/logs/audit.log` (`vault-audit` volume), secret values HMAC-ed | every request is recorded |
| Telemetry | Prometheus format on `/v1/sys/metrics` | dashboard D04 and the "Vault sealed" alert |
| Networks | `vault_net` (Broker), `vault_identity_net` (Keycloak JWKS), `vault_target_net` (inventory-db), `scrape_vault_net` (Prometheus) | |
| Process | `vault server -config=/vault/config/vault.hcl` (the image's development-oriented entrypoint is bypassed) | configuration loaded exactly once |

## 2. Bootstrap and custody

| Step | Command | What happens |
|---|---|---|
| Initialize | `python scripts/manage.py vault-init` | Vault creates 3 Shamir key shares (threshold 2) and an initial root token, stored in `deploy/.operator/vault-init.json` — never mounted into a container |
| Unseal | `python scripts/manage.py vault-unseal` | two shares are sent as a JSON body on stdin to `sys/unseal` inside the Vault container (never on a command line) |
| Configure | `python scripts/manage.py vault-configure` | the first run uses the initial root token once, configures everything below, then revokes it and any other root token |

```mermaid
flowchart LR
    I[vault-init] --> U[unseal with 2 of 3 shares]
    U --> C1[configure with initial root token]
    C1 --> X[revoke every root token]
    X --> L[later: operator signs in through Keycloak<br/>15-minute vault-operator token]
```

After the first configuration, administration uses a **Keycloak-authenticated operator role**: the tooling
signs in as `erin` through `governance-cli` with the `aud-vault` scope and logs in to Vault's
`platform-operator` JWT role, receiving a 15-minute token with the `vault-operator` policy. The token is
revoked at the end of each tooling command. No long-lived root token exists.

Tokens are passed to `docker compose exec` through the environment (`-e VAULT_TOKEN` without a value), so
they never appear in process argument lists.

## 3. Secrets engines

### KV v2 at `mcp-secrets/`

| Path | Field | Used for |
|---|---|---|
| `mcp-secrets/operations/invoke` | `api_key` | calling operations-mcp tools |
| `mcp-secrets/operations/metadata` | `api_key` | listing operations-mcp tools (registry observation) |
| `mcp-secrets/inventory/metadata` | `api_key` | listing inventory-mcp tools |

Values come from `deploy/secrets/` and are written through stdin JSON.

### Database secrets engine (`database/`)

* Connection `inventory`: PostgreSQL plugin to `inventory-db` as `vault_admin` over TLS
  (`sslmode=verify-full`, CA verified), SCRAM password authentication.
* Immediately after configuration Vault **rotates** the `vault_admin` password, so only Vault knows it.

| Role | Creates | Default / max TTL | Revocation |
|---|---|---|---|
| `inventory-read` | `CREATE ROLE "{{name}}" WITH LOGIN PASSWORD … VALID UNTIL … IN ROLE inventory_reader` | 5 min / 10 min | `DROP ROLE IF EXISTS` |
| `inventory-write` | the same with `IN ROLE inventory_writer` | 5 min / 10 min | `DROP ROLE IF EXISTS` |

`inventory_reader` may `SELECT`; `inventory_writer` may `SELECT`, `INSERT`, `UPDATE` on `items` and
`adjustments`. Neither may do anything else.

## 4. Credential profiles (Broker configuration)

| Profile | Source | Delivered to | Delivery |
|---|---|---|---|
| `operations-invoke` | KV `operations/invoke` | operations-mcp | `Authorization: Bearer` |
| `operations-metadata` | KV `operations/metadata` | operations-mcp | `Authorization: Bearer` |
| `inventory-read` | database role `inventory-read` | inventory-mcp | `X-Target-Credential: user:password` |
| `inventory-write` | database role `inventory-write` | inventory-mcp | `X-Target-Credential` |
| `inventory-metadata` | KV `inventory/metadata` | inventory-mcp | `Authorization: Bearer` |

The profile comes from the approved tool contract, never from the request. Credential objects print as
redacted text, so they cannot leak through logs.

## 5. Policies

`broker-downstream` — attached to the Broker's JWT role:

```hcl
path "mcp-secrets/data/operations/invoke"   { capabilities = ["read"] }
path "mcp-secrets/data/operations/metadata" { capabilities = ["read"] }
path "mcp-secrets/data/inventory/metadata"  { capabilities = ["read"] }
path "database/creds/inventory-read"        { capabilities = ["read"] }
path "database/creds/inventory-write"       { capabilities = ["read"] }
path "sys/leases/revoke/database/creds/inventory-*" { capabilities = ["update"] }
```

`vault-operator` — attached to the `platform-operator` JWT role. It can maintain audit devices, mounts, auth
methods, policies, the database and JWT configuration, take Raft snapshots, list and revoke token
accessors and run root-token generation. It can **write** protected secrets (rotation) but **cannot read**
them: a read of `mcp-secrets/operations/invoke` with an operator token is denied (shown in
[verification-evidence.md](verification-evidence.md)).

## 6. JWT authentication roles

| Role | Bound audience | Bound claims | Policy | Token TTL |
|---|---|---|---|---|
| `execution-broker` | `vault` | `azp=execution-broker`, `principal_type=workload` | `broker-downstream` (no default policy) | 5 min (max 10) |
| `platform-operator` | `vault` | `azp=governance-cli`, `principal_type=human`, realm role `platform-operator` | `vault-operator` | 15 min (max 30) |

Vault fetches Keycloak's signing keys from `https://keycloak:8443/realms/secure-mcp/protocol/openid-connect/certs`
(trusting the project CA) and requires the canonical issuer.

## 7. One credential's life

```mermaid
sequenceDiagram
    participant B as Broker
    participant K as Keycloak
    participant V as Vault
    participant D as inventory-db
    participant I as inventory-mcp
    B->>K: client credentials (scope aud-vault)
    K-->>B: workload JWT (aud vault)
    B->>V: auth/jwt/login role=execution-broker
    V-->>B: Vault token (broker-downstream, 5 min)
    B->>V: read database/creds/inventory-read
    V->>D: CREATE ROLE v-… VALID UNTIL …
    V-->>B: username, password, lease id
    B->>B: record cleanup obligation (pending)
    B->>I: tools/call get_stock + X-Target-Credential
    I->>D: connect as v-… (TLS) and query
    I-->>B: result
    B->>V: revoke lease
    V->>D: DROP ROLE v-…
    B->>B: cleanup obligation → revoked
```

## 8. Rotation

| Secret | Procedure |
|---|---|
| Downstream API keys | edit the file in `deploy/secrets/`, run `python scripts/manage.py vault-configure`, restart the protected server that reads the same secret file |
| Database admin password | already Vault-only; `database/rotate-root/inventory` may be repeated with an operator token |
| Dynamic database logins | no rotation needed: they expire and are dropped after each execution |

## 9. Root token generation (break-glass)

Vault 2.x requires an authenticated caller for `sys/generate-root`. The `vault-operator` policy grants
`sudo` on `sys/generate-root/*`, so an operator token plus two key shares can generate a new root token
(`vault.generate_root` in the tooling). This emergency path is implemented but not exercised end to end and
has no CLI command.

## 10. How it is verified

| Behavior | Evidence |
|---|---|
| Broker obtains a dynamic login and revokes it | FN-02 (`cleanupStatus: completed`) |
| Sealed Vault blocks execution | FT-04 |
| No secret value or token anywhere in logs, traces, audit or the Vault audit log | CR-01 |
| Operator cannot read protected secrets | operator read check in [verification-evidence.md](verification-evidence.md) |
| Bootstrap from empty state initializes, unseals, configures and revokes root | clean-slate run in [verification-evidence.md](verification-evidence.md) |
