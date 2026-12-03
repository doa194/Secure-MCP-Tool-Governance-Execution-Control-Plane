# Backup and recovery

> **In plain words:** a backup is a copy of the platform's data from the past. Restoring it is dangerous for
> a governance platform: the old copy may contain an approval that was already used, or a change that
> already happened after the copy was taken. If the platform simply trusted the old data, it could do the
> same risky thing twice. So a restore here puts the platform into **recovery mode**, disarms everything
> in the old copy that could still execute, and waits for an operator to confirm before any new work runs.

Implementation: [`scripts/secmcp_ops/backup.py`](../scripts/secmcp_ops/backup.py). The rule it protects —
restoring older state never replays work — is part of invariants INV-06 (request-bound approval) and INV-10
(explicit uncertain outcomes) in [security-model.md](security-model.md).

## 1. What a backup contains

```powershell
python scripts/manage.py backup --reason "before maintenance"
```

| Artifact | Source | Restored in place? |
|---|---|---|
| `platform.dump` | `pg_dump` of the platform database (Governance and Broker schemas in one consistent snapshot) | **yes** |
| `keycloak.dump` | `pg_dump` of the Keycloak database | no — for manual recovery |
| `inventory-target.dump` | dump of the synthetic inventory target database | no — for manual recovery |
| `vault-raft.snap` | Vault Raft snapshot, taken with a short-lived operator token | no — for manual recovery |
| `policy-bundle.tar.gz` | the active policy bundle | reference |

Sizes of the newest backup on the reference host: platform 173,748 bytes, Keycloak 264,413, inventory 4,456,
Vault 36,704, policy 3,697.

## 2. How a backup is taken

```mermaid
flowchart LR
    A["close the security gate<br/>(maintenance boundary)"] --> B["let in-flight work settle;<br/>count unresolved work"]
    B --> C["capture 5 artifacts"]
    C --> D["encrypt each with AES-256-GCM<br/>(artifact name bound as associated data)"]
    D --> E["write manifest; sign with Ed25519"]
    E --> F["re-verify policy; reopen the gate"]
```

1. **Maintenance boundary.** The security gate is closed so that no new authority is admitted and no new
   dispatch is committed while the copy is made. Unresolved work (available authorities, pending approvals,
   unfinished and uncertain executions) is counted into the manifest.
2. **Capture.** The five artifacts above.
3. **Protect.** Each artifact is encrypted with AES-256-GCM using `deploy/.operator/backup.key` (created on
   first use). The artifact name is bound into the encryption, so one encrypted file cannot be presented as
   another (Python test `test_artifact_cannot_be_swapped_under_another_name`). Only ciphertext is kept.
4. **Sign.** The manifest lists sizes and SHA-256 of plaintext and ciphertext, migration identities, the gate
   and interlock state and the unresolved-work counts, and is signed with the operator's Ed25519 key.
5. **Resume.** The policy is re-verified and the gate reopens.

Backups are written to `backups/<UTC time>/` (excluded from Git). A real manifest (hashes shortened):

```json
{ "manifest": {
    "version": 1, "createdAt": "2026-12-02T20:27:34.736920+00:00", "reason": "RC-01 pre-restore backup",
    "artifacts": [
      { "name": "platform.dump", "file": "platform.dump.enc", "bytes": 173748,
        "plaintextSha256": "sha256:9cb3af015372d11ea…", "ciphertextSha256": "sha256:23b4a5e9d424d1fbe…" },
      "… keycloak.dump, inventory-target.dump, vault-raft.snap, policy-bundle.tar.gz …" ],
    "migrations": { "governance": "20261202101521_InitialGo…", "broker": "20261202102354_InitialBr…" },
    "policyGateBefore": { "state": "open", "generation": 12, "requiredPolicyRevision": "r-888b5907eeb6", "isOpen": true },
    "interlock": { "mode": "normal", "epoch": "recovery-20261202T160454Z-5b6240fd" },
    "unresolvedAtCapture": { "availableAuthorities": 0, "pendingApprovals": 1, "unfinishedExecutions": 0, "uncertainExecutions": 0 },
    "notAtomic": "Platform, Keycloak, Vaul…" },
  "signature": "979fc9d05886203fff52c127…", "algorithm": "Ed25519" }
```

The captures happen inside one maintenance boundary but are **not** one atomic snapshot across PostgreSQL,
Keycloak and Vault; the manifest says so itself (`notAtomic`).

> Keep `deploy/.operator/backup.key` and the signing key somewhere other than this computer. Without the
> backup key the backups cannot be decrypted; with the backups and the key on the same disk, losing the disk
> loses both.

## 3. Restore drill — test a backup without touching anything

```powershell
python scripts/manage.py restore-drill <backup folder name>
```

The drill:

1. verifies the manifest signature and decrypts and checks every artifact;
2. restores the platform dump into a **disposable PostgreSQL container without any network**;
3. checks both migration histories;
4. applies the same neutralization a real restore would apply, and reports the counts before and after;
5. recomputes both audit chains and compares them with the **live** signed checkpoints;
6. removes the container. Live state is never touched.

Recorded drill of backup `20261202T202721Z`:

```json
{ "backup": "20261202T202721Z", "manifestSignature": "valid",
  "artifactsVerified": ["platform.dump", "keycloak.dump", "inventory-target.dump", "vault-raft.snap", "policy-bundle.tar.gz"],
  "migrations": { "governance": "2", "broker": "2" },
  "beforeRecovery": { "availableAuthorities": 0, "pendingApprovals": 1, "unfinishedExecutions": 0, "uncertainExecutions": 0 },
  "afterRecovery":  { "availableAuthorities": 0, "pendingApprovals": 0, "unfinishedExecutions": 0, "uncertainExecutions": 0 },
  "neutralized": true,
  "restoredChains": { "governance-audit": { "events": 260, "valid": true }, "broker-audit": { "events": 134, "valid": true } },
  "checkpointFindingsAgainstLive": [
    "broker-audit-00000470-…: chain is shorter than the signed checkpoint (truncation or rollback)",
    "governance-audit-00000261-…: chain is shorter than the signed checkpoint (truncation or rollback)",
    "governance-audit-00000684-…: chain is shorter than the signed checkpoint (truncation or rollback)" ] }
```

How to read it: the backup is authentic and complete, its chains are internally valid, the one pending approval
inside it would be disarmed, and — correctly — the restored chains are **shorter** than checkpoints signed
later on the live system. That last finding is exactly how a rollback is detected; in a drill it is expected.

## 4. In-place restore

> ⚠ This replaces the live platform database. Run a drill first.

```powershell
python scripts/manage.py restore <backup folder name> --confirm secure-mcp-governance
```

```mermaid
flowchart TD
    A["verify manifest signature and checksums"] --> B["interlock → recovery mode with a NEW epoch"]
    B --> C["stop gateway, governance, broker"]
    C --> D["pg_restore the platform database"]
    D --> E["neutralize executable state (one transaction)"]
    E --> F["move non-matching checkpoints to checkpoints/superseded/&lt;recoveryId&gt;/;<br/>append recovery.restore.applied; sign a new checkpoint"]
    F --> G["restart services — still in recovery mode"]
    G --> H["operator reconciles what matters,<br/>then recovery-complete"]
```

### Neutralization

| Restored state | Becomes | Why |
|---|---|---|
| available execution authority | `invalidated` | could otherwise be consumed again |
| pending approval | `invalidated` | the request may already have been decided and executed after the backup |
| approved approval | its usability ends now | same reason |
| unfinished invocation (`authorized`, `pending_approval`, `dispatched`, …) | `uncertain` | it may have run after the backup; it is never replayed |
| Broker execution `preparing` / `admitted` / `dispatching` | `outcome_unknown` (`RESTORED_UNRESOLVED`) | never re-dispatched |
| established outcomes, consumed authorities, decisions | kept | historical evidence |

### Recovery mode

While the interlock file says `recovery`, Governance and the Broker refuse to issue, admit or dispatch any
protected work (unit tests `RecoveryInterlockTests`, integration test `Recovery_mode_blocks_admission`,
scenario FT-06). The new epoch makes sure that a copy of the interlock from before the restore cannot switch
the platform back to normal.

When the operator has reconciled what matters (for example with `reconcile` and target receipts):

```powershell
python scripts/manage.py recovery-complete
```

This sets the interlock back to `normal` under the new epoch and runs a full policy activation against the
current reviewed release before anything reopens. The gate state inside the backup is never trusted.

### What is not restored in place

Only the platform database is restored. Keycloak, Vault and the synthetic targets keep their current
state. Their copies in the backup are for manual recovery — for example
`vault operator raft snapshot restore` with an operator token, followed by unsealing with the key shares that
belong to that snapshot.

## 5. Proof: scenario RC-01

RC-01 (suite `recovery`, run only on request) creates the most dangerous case — a "lost interval":

1. alice requests a high-risk restart of `staging-ledger` (pending approval);
2. a backup is taken (it contains the pending approval);
3. bob approves and the restart happens (counter +1) — **after** the backup;
4. the backup is restored in place.

Recorded result (80 seconds, `recoveryId recovery-20261202T202740Z-cc3b3d34`, neutralized
`pendingApprovals: 1`):

| Check | Result |
|---|---|
| lost-interval effect happened once | ✔ |
| interlock is in recovery mode | ✔ |
| new protected work blocked in recovery mode | ✔ |
| the restored approval cannot be used again | ✔ |
| no second effect after restore | ✔ |
| new operations work after `recovery-complete` | ✔ |
| the current audit lineage verifies | ✔ |

## 6. Limits

* Recovery-point and recovery-time objectives are not defined; backups run on demand (no scheduler).
* Backups and their keys are on the same host by default; copying them elsewhere is the operator's job.
* A restore cannot undo effects that happened in external systems after the backup; such operations stay
  `uncertain` until reconciled from target evidence.
* Only the platform database is restored automatically. A full disaster recovery of Keycloak and Vault is a
  manual procedure.

What a production deployment would need instead is in [production-considerations.md](production-considerations.md).
