# Operations runbook

> **In plain words:** this is the operator's handbook for a running platform: how to check that it is
> healthy, how to do routine work (approvals, policy changes, enabling tools, rotating secrets, backups) and
> what to do when an alert fires. Every command is a subcommand of `python scripts/manage.py` and acts only
> on the Compose project `secure-mcp-governance`.

Run `python scripts/manage.py -h` for the full command list. Commands assume the virtual environment is
active ([setup-guide.md](setup-guide.md)).

## 1. Health and status

```powershell
python scripts/manage.py status
```

Shows every container's state and health, Vault's seal state, the health endpoints of Governance and the
Gateway, and the recovery interlock.

| Endpoint | Answers 200 when | Typical 503 reason |
|---|---|---|
| `/health/live` | the process runs | — |
| `/health/ready` | operational dependencies are reachable (database for Governance; identity metadata for the Gateway) | database or Keycloak down |
| `/health/security` | security gate open with the required policy revision, lifecycle worker running, interlock `normal` | gate closed during maintenance or before policy activation; recovery mode |

Ports: Governance `https://localhost:9443/health/...`, Gateway `https://localhost:7443/health/...`.

### Daily check (two minutes)

| Check | How | Healthy |
|---|---|---|
| containers | `status` | all `running`, health `healthy` where defined |
| Vault | `status` | `sealed=False` |
| security readiness | `status` | both `/health/security` 200 |
| alerts | Grafana → Alerting | none firing |
| pending approvals | Grafana D02 "Pending approvals" | small and not growing |
| uncertain outcomes | Grafana D03 "Uncertain outcomes" | 0 |
| audit integrity | `python scripts/manage.py audit-verify` | `audit verification PASSED` |

## 2. Routine tasks

| Task | Who | Command or API |
|---|---|---|
| Unseal Vault after a restart | operator | `python scripts/manage.py vault-unseal` (or `up`) |
| Review approvals | `approver` | `GET /api/v1/approvals/pending`, `POST …/{id}/approve` or `/reject` |
| Create or revoke an agent delegation | the requester | `POST /api/v1/delegations`, `POST …/{grantId}/revoke` |
| Investigate one operation | `platform-operator` | `GET /api/v1/admin/audit/operations/{invocationId}` |
| Resolve an uncertain operation | `platform-operator` | `python scripts/manage.py reconcile <invocationId>` |
| Sign audit checkpoints | operator (signing key) | `python scripts/manage.py checkpoint` |
| Verify audit integrity | anyone with the repository | `python scripts/manage.py audit-verify` |
| Coordinated backup | operator | `python scripts/manage.py backup --reason "<why>"` |
| Test a backup without touching live state | operator | `python scripts/manage.py restore-drill <backup folder>` |
| Show recent logs of one service | operator | `python scripts/manage.py logs <service> --tail 200` |
| Validate dashboards against live metrics | operator | `python scripts/manage.py observability-validate` |

API details: [management-api.md](management-api.md).

### Suggested cadence

These are recommendations for this local deployment, not automated schedules:

| Activity | When |
|---|---|
| `checkpoint` | after important activity and before every backup, so every event is covered by a signature |
| `backup` + `restore-drill` | before risky changes (policy, registry, upgrades) and regularly |
| `audit-verify` | daily and after any incident |
| `scenarios run --suite smoke` | after every change and every restart |
| `scenarios run --suite security` | after policy, registry, network or image changes |

## 3. Changing policy

1. Edit the Rego rules or the data in [`policy/securemcp/config/data.json`](../policy/securemcp/config/data.json)
   (roles, entitlements, risk thresholds, argument limits).
2. Run the policy tests:

   ```powershell
   python scripts/manage.py policy-test
   ```

3. Activate:

   ```powershell
   python scripts/manage.py policy-activate --reason "what changed and why"
   ```

What activation does: builds an immutable bundle whose revision is derived from the source digest, registers
the release, **closes the security gate**, makes OPA load the bundle and reopens the gate **only** when OPA
reports exactly the new revision. If verification fails the gate stays closed (everything fails closed): fix
the bundle and activate again, or activate the previous revision — a rollback is just another activation.
Details: [authorization-and-policy.md](authorization-and-policy.md#9-controlled-policy-activation).

After activation, run the smoke and security suites.

## 4. Changing the tool registry

| Goal | Steps (as `dave`) |
|---|---|
| Temporarily stop a tool | `POST /api/v1/admin/registry/tools/{toolId}/disable` with a reason; it disappears from discovery and every call is refused at once (AZ-05) |
| Bring it back | `POST …/{toolId}/enable` |
| Check an upstream server for changes | `POST /api/v1/admin/registry/servers/{serverId}/reconcile` |
| Accept a verified upstream again after drift | `POST …/{toolId}/trust/restore` with `{revision, reason}` |
| Add a new tool or revision | add it to [`deploy/config/governance/registry.json`](../deploy/config/governance/registry.json), then `python scripts/manage.py enroll` (provision → Broker observation → trust approval → enable) |

Provisioning never overwrites existing records; a changed reviewed document is reported as a difference.
Details: [tool-registry-and-trust.md](tool-registry-and-trust.md).

## 5. Rotating secrets and certificates

| Item | Procedure |
|---|---|
| Downstream API keys (`operations_invoke_key`, metadata keys) | edit the file in `deploy/secrets/`, run `python scripts/manage.py vault-configure`, restart `operations-mcp` / `inventory-mcp` |
| Dynamic database credentials | nothing to do: created per execution and revoked after use; the database engine's root password was rotated by Vault at configuration time |
| Service certificates and the local CA | `python scripts/manage.py init --rotate-certificates`, then `stop`, `up`, and `vault-configure` (Vault stores the CA for JWT key retrieval) |
| Keycloak client scopes | edit `deploy/config/keycloak/realm.template.json`, run `init` (re-render), then `python scripts/manage.py keycloak-sync` |

Never paste secret values into tickets, logs or chat; scenario CR-01 checks that the platform itself never
writes them anywhere.

## 6. Maintenance windows

The security gate is the maintenance switch. `POST /api/v1/admin/policy/close-gate` (as `erin`) stops new
admissions and dispatch commitments; work already admitted finishes. `policy-activate` reopens the gate after
verification. `backup` closes and reopens the gate by itself around the copy.

## 7. Incident playbooks

### Alert "Vault sealed" (critical)

* **Effect:** no credentials can be issued; protected work returns `unavailable`. Nothing unsafe happens.
* **Do:** `python scripts/manage.py vault-unseal`, then `status`. If Vault keeps sealing, check
  `python scripts/manage.py logs vault`.

### Alert "Uncertain execution outcomes awaiting reconciliation"

* **Meaning:** an operation was sent to a target but the answer was lost. It **may have happened**.
* **Do not** re-run it by hand.
* **Do:** find it (Grafana D03, or the investigation endpoint), then
  `python scripts/manage.py reconcile <invocationId>`. The Broker reads the target's receipt and records
  `completed` or `failed`. If the target has no receipt, the operation stays `uncertain` and needs a human
  check on the target itself.

### Alert "Policy evaluation failing closed"

* **Meaning:** OPA is unreachable or returned something outside the decision contract. Every call is refused.
* **Do:** `status`; `python scripts/manage.py logs opa`; if OPA was restarted, check that it reports the
  active revision (`/health/security`). Re-activate the current policy if needed.

### Alert "Security dependency not scrapeable"

* **Do:** `status` to see which of OPA, Vault or Keycloak is down; `up` restarts stopped services in order.

### Alert "Dynamic credential cleanup pending"

* **Meaning:** a temporary database user could not be revoked yet. The Broker retries.
* **Do:** check that Vault is unsealed and reachable; the count must drop to 0 by itself afterwards.

### Alert "Approval backlog"

* **Do:** reviewers should decide or reject; requests expire on their own after 15 minutes.

### `audit-verify` reports a finding

* **Meaning:** an event body, a link or a checkpoint does not match — possible tampering, or a restore of
  older data that was not followed by recovery.
* **Do:** stop changes (close the gate), keep copies of the database and `deploy/.operator/checkpoints/`,
  and compare the finding with recent restores ([backup-and-recovery.md](backup-and-recovery.md)). Never
  "repair" the chain.

### A user must lose access immediately

Disable the user in Keycloak (or remove the role). New calls are refused at once; operations already
authorized are still stopped because the Broker re-checks the user's current state before dispatch. Revoke
their agent delegations as well.

## 8. Recovery

Restore, restore drills and the recovery interlock are described in
[backup-and-recovery.md](backup-and-recovery.md). Symptom-based help is in
[troubleshooting.md](troubleshooting.md).
