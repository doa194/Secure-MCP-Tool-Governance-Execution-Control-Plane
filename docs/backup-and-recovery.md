# Backup and recovery

Restoring an older database must never give old approvals, authorities or unfinished work executable
meaning again. The backup and restore workflow (`scripts/secmcp_ops/backup.py`) is built around that rule.

## Backup

```powershell
python scripts/manage.py backup --reason "before maintenance"
```

1. **Maintenance boundary** — the platform operator closes the security gate (no new admissions or
   dispatch commitments) and in-flight work is given time to settle. Unresolved work (available
   authorities, pending approvals, unfinished and uncertain executions) is counted into the manifest.
2. **Capture** — custom-format `pg_dump` of the platform database (Governance and Broker in one consistent
   snapshot) and of the Keycloak database, a dump of the synthetic inventory target, a Vault Raft snapshot
   (taken with a short-lived operator token) and the active policy bundle.
3. **Protect** — every artifact is encrypted with AES-256-GCM (key `deploy/.operator/backup.key`, created on
   first use; the artifact name is bound as associated data). Only ciphertext is kept. The manifest lists
   plaintext and ciphertext SHA-256 values, migration identities, gate and interlock state and is signed with
   the operator's Ed25519 key.
4. **Resume** — the policy is re-verified and the gate reopens.

Backups go to `backups/<UTC timestamp>/` (excluded from Git). The captures are taken inside one maintenance
boundary but are **not** one atomic snapshot across PostgreSQL, Keycloak and Vault.

## Restore drill (non-destructive)

```powershell
python scripts/manage.py restore-drill <backup folder name>
```

Verifies the manifest signature and every artifact, restores the platform dump into a **disposable,
network-less PostgreSQL container**, checks both migration histories, applies the recovery statements,
recomputes both audit chains and compares them with the live signed checkpoints (a backup older than the
latest checkpoint is reported as "chain is shorter than the signed checkpoint"). The container is removed
afterwards; live state is untouched.

## In-place restore

```powershell
python scripts/manage.py restore <backup folder name> --confirm secure-mcp-governance
```

```mermaid
flowchart TD
    A[verify manifest signature and checksums] --> B[interlock: recovery mode with a NEW epoch]
    B --> C[stop gateway, governance, broker]
    C --> D[pg_restore platform database]
    D --> E[neutralize executable state]
    E --> F[supersede non-matching checkpoints; append recovery audit event; new checkpoint]
    F --> G[restart services, still in recovery mode]
    G --> H[operator reconciles, then recovery-complete]
```

Neutralization (one transaction):

| Restored state | Treatment |
|---|---|
| available authority | `invalidated` |
| pending approval | `invalidated` |
| approved approval | usability ends now |
| unfinished invocation (`authorized`, `pending_approval`, `dispatched`, …) | `uncertain` — it may have run after the backup; never replayed |
| Broker execution `preparing` / `admitted` / `dispatching` | `outcome_unknown` (`RESTORED_UNRESOLVED`), never re-dispatched |
| established outcomes, consumed authorities, decisions | kept as historical evidence |

While the interlock says `recovery`, Governance and the Broker refuse new authority admission and dispatch.
After reconciling what matters (for example with `reconcile` and target receipts):

```powershell
python scripts/manage.py recovery-complete
```

sets the interlock back to `normal` under the new epoch and runs a full policy activation against the
current reviewed release before anything reopens (the restored gate state is historical).

Only the **platform database** is restored in place. Keycloak, Vault and the synthetic targets keep their
current state; their dumps/snapshots in the backup are for manual recovery (for example
`vault operator raft snapshot restore` with an operator token, followed by unsealing with the key shares
that belong to that snapshot).

## Verified behavior

Scenario RC-01 (suite `recovery`, never part of `all` because it replaces live state) creates a pending
High-risk request, takes a backup, approves and executes the request **after** the backup (a "lost
interval"), restores the backup and checks that:

* the interlock is in recovery mode and new protected work is refused;
* the restored approval cannot be used again;
* the lost-interval operation is not executed a second time;
* new operations work after `recovery-complete`;
* the current audit lineage verifies.

## Not covered

* Recovery-point and recovery-time objectives are not calibrated; backups run on demand only (no scheduler).
* Encryption keys and backups sit on the same host; host loss loses both.
* A restore cannot undo external effects that happened after the backup; such operations stay `uncertain`
  until reconciled from target evidence.
