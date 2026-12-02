# Operations runbook

Routine operator tasks for a running deployment. Every command is a subcommand of
`python scripts/manage.py` (run `python scripts/manage.py -h` for the full list). Commands act only on the
Compose project `secure-mcp-governance`.

## Health and status

```powershell
python scripts/manage.py status
```

Shows container states, Vault's seal state, the Gateway and Governance health endpoints and the recovery
interlock. Health endpoints:

| Endpoint | Meaning |
|---|---|
| `/health/live` | the process is running |
| `/health/ready` | operational dependencies reachable (database for Governance, identity metadata for the Gateway) |
| `/health/security` | security readiness: security gate open, lifecycle worker running, interlock normal |

`/health/security` returning 503 with "security gate closed" is expected before a policy activation or
during maintenance.

## Daily tasks

| Task | Command / API |
|---|---|
| Unseal Vault after a restart | `python scripts/manage.py vault-unseal` (or `up`) |
| Review approvals (as `bob`) | `GET/POST https://localhost:9443/api/v1/approvals/...` |
| Create or revoke a delegation (as the requester) | `/api/v1/delegations` |
| Resolve an uncertain operation | `python scripts/manage.py reconcile <invocationId>` |
| Investigate one operation | `GET /api/v1/admin/audit/operations/{invocationId}` (as `erin`) |
| Sign audit checkpoints | `python scripts/manage.py checkpoint` |
| Verify audit integrity | `python scripts/manage.py audit-verify` |
| Coordinated backup | `python scripts/manage.py backup --reason "..."` |

The alert "Uncertain execution outcomes awaiting reconciliation" lists work that needs `reconcile`. Never
re-run an uncertain operation by hand: reconciliation checks the target's receipt first.

## Changing policy

1. Edit Rego or `policy/securemcp/config/data.json`.
2. `python scripts/manage.py policy-test`
3. `python scripts/manage.py policy-activate --reason "what changed"`

Activation closes the security gate, loads the new bundle and reopens only if OPA reports the new revision.
If verification fails, the gate stays closed: fix the bundle and activate again, or activate the previous
revision (rollback is an ordinary activation).

## Changing the registry

* Disable or enable a tool: `POST /api/v1/admin/registry/tools/{toolId}/disable|enable` (as `dave`).
* After upstream changes: `POST /api/v1/admin/registry/servers/{serverId}/reconcile`. Drift quarantines the
  revision; after verifying the upstream, `POST .../tools/{toolId}/trust/restore` with the revision number.
* New tools: add a revision to `deploy/config/governance/registry.json`, then `python scripts/manage.py enroll`.
  Existing records are never overwritten by provisioning.

## Rotating secrets and certificates

| Item | Procedure |
|---|---|
| Downstream API keys | edit the file in `deploy/secrets/`, run `vault-configure`, restart `operations-mcp` / `inventory-mcp` |
| Service certificates | `python scripts/manage.py init --rotate-certificates` (reissues the CA and all certificates), then restart all services (`stop`, `up`) and run `vault-configure` (Vault stores the CA for JWT key retrieval) |
| Realm client scopes | edit `realm.template.json`, run `init` (re-render) and `keycloak-sync` |

## Maintenance window

A restrictive maintenance boundary is the security gate: `POST /api/v1/admin/policy/close-gate` stops new
admissions and dispatch commitments; `policy-activate` reopens it after verification. `backup` does this
automatically.

## Recovery

See [backup-and-recovery.md](backup-and-recovery.md) for restore, drills and the recovery interlock.

## Where to look when something is wrong

[troubleshooting.md](troubleshooting.md) lists symptoms, causes and fixes for the common cases.
