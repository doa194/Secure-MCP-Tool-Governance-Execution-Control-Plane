# Credentials and Vault

Protected downstream credentials live only in HashiCorp Vault 2.2 and are handed to the Broker just in time
for an approved execution. This page covers Vault's deployment, bootstrap, policies, credential types,
operator access and custody material. The implementation is `scripts/secmcp_ops/vault.py`.

## Deployment

* Single node, integrated Raft storage on the `vault-data` volume, TLS with the project CA
  ([`deploy/config/vault/vault.hcl`](../deploy/config/vault/vault.hcl)), no development mode, UI disabled.
* `disable_mlock = true`: recommended with integrated storage; the container gets no `IPC_LOCK` capability.
* Native **file audit device** at `/vault/logs/audit.log` (`vault-audit` volume); secret values are HMAC-ed.
* Reachable only on `vault_net` (Broker), plus its own connections to Keycloak (JWT keys) and `inventory-db`
  (dynamic credentials) and a scrape network for Prometheus.
* The container runs the server binary directly (`vault server -config=…`); the image's development-oriented
  entrypoint is bypassed so the configuration is loaded exactly once.

## Bootstrap and custody

| Step | Command | Result |
|---|---|---|
| Initialize | `python scripts/manage.py vault-init` | 3 Shamir key shares, threshold 2, stored with the initial root token in `deploy/.operator/vault-init.json` (operator custody, never mounted into containers) |
| Unseal | `python scripts/manage.py vault-unseal` | shares are sent as a JSON body on stdin to `sys/unseal` (never on a command line) |
| Configure | `python scripts/manage.py vault-configure` | first run uses the initial root token **once**, then revokes it and any other root token |

After the first configuration, administration uses a **Keycloak-authenticated operator role**: the tooling
signs in as `erin` (`governance-cli`, scope `aud-vault`) and logs in to Vault's `platform-operator` JWT role,
which yields a 15 minute token with the `vault-operator` policy. No long-lived root token exists.

In a real deployment the three key shares would be held by different custodians; here they sit in one file
for a single-operator local setup (see [production-considerations.md](production-considerations.md)).

## Credential types

| Profile | Vault source | Delivered to | Lifetime |
|---|---|---|---|
| `operations-invoke` | KV v2 `mcp-secrets/data/operations/invoke` (field `api_key`) | operations-mcp as `Authorization: Bearer` | static, read per execution |
| `operations-metadata` | KV v2 `mcp-secrets/data/operations/metadata` | operations-mcp (tool listing only) | static |
| `inventory-read` | database role `inventory-read` → `IN ROLE inventory_reader` | inventory-mcp as `X-Target-Credential` | 5 min (max 10), revoked after use |
| `inventory-write` | database role `inventory-write` → `IN ROLE inventory_writer` | inventory-mcp as `X-Target-Credential` | 5 min (max 10), revoked after use |
| `inventory-metadata` | KV v2 `mcp-secrets/data/inventory/metadata` | inventory-mcp (tool listing only) | static |

The database secrets engine connects to `inventory-db` as `vault_admin` over TLS (`sslmode=verify-full`) and
immediately **rotates** that password, so only Vault knows it afterwards. Dynamic roles get a
`VALID UNTIL` expiry and are dropped on revocation.

## Policies

`broker-downstream` (attached to the Broker's JWT role):

```hcl
path "mcp-secrets/data/operations/invoke"   { capabilities = ["read"] }
path "mcp-secrets/data/operations/metadata" { capabilities = ["read"] }
path "mcp-secrets/data/inventory/metadata"  { capabilities = ["read"] }
path "database/creds/inventory-read"        { capabilities = ["read"] }
path "database/creds/inventory-write"       { capabilities = ["read"] }
path "sys/leases/revoke/database/creds/inventory-*" { capabilities = ["update"] }
```

`vault-operator` (attached to the `platform-operator` JWT role) can maintain audit devices, mounts, auth
methods, policies, the database and JWT configuration, take Raft snapshots and run root generation, and can
**write** protected secrets (rotation) but **cannot read** them back (verified: a read of
`mcp-secrets/operations/invoke` with an operator token is denied).

## JWT authentication roles

| Role | Bound audience | Bound claims | Policy | TTL |
|---|---|---|---|---|
| `execution-broker` | `vault` | `azp=execution-broker`, `principal_type=workload` | `broker-downstream` | 5 min (max 10) |
| `platform-operator` | `vault` | `azp=governance-cli`, `principal_type=human`, realm role `platform-operator` | `vault-operator` | 15 min (max 30) |

Vault validates tokens against Keycloak's JWKS (`https://keycloak:8443/...`, trusting the project CA) and
requires the canonical issuer.

## Rotation

* Static keys: change the value in `deploy/secrets/` and run `vault-configure` (KV writes are idempotent),
  then restart the protected server that reads the same secret file.
* Database admin password: already rotated by Vault; `database/rotate-root/inventory` can be repeated.
* Dynamic credentials need no rotation; they expire and are revoked after each execution.

## Root token generation (break-glass)

Vault 2.x requires an authenticated caller for `sys/generate-root`. The `vault-operator` policy grants
`sudo` on `sys/generate-root/*`, so an operator token plus two key shares can generate a new root token.
This path is implemented (`vault.generate_root`) but is not wired to a CLI command and has not been
exercised end to end with an operator token; treat it as a documented emergency procedure.
