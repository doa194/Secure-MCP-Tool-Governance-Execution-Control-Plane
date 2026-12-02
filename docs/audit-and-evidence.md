# Audit and evidence

Security evidence is kept by the owners of the state it describes, in two tamper-evident hash chains, and is
independently verified and signed by operator tooling. Telemetry (logs, traces, metrics) is diagnostic
only and is never treated as evidence.

## What is recorded

Governance (`governance-audit` stream) records, among others: policy releases, activations and gate changes;
registry provisioning, reconciliation and trust/enable transitions; delegation creation and revocation;
policy decisions; approval creation and decisions; authority issuance, consumption, expiry and
invalidation; dispatch commitments; invocation outcomes; gateway ingress observations (rejected versions,
failed authentication); access to the audit investigation endpoint; restores.

The Broker (`broker-audit` stream) records execution preparation, admission, dispatch commitment, effect
classification, verification rejections, cancellation requests and reconciliation.

Each event body carries schema version, event id, type, outcome, reason code, actor, producer, timestamps,
correlation ids (invocation, approval, authority, execution, intent digest, policy revision) and a small
`details` object. It contains **no tokens, secrets, raw prompts or tool payloads**.

## Hash chain

```
H(i) = SHA-256( "secure-mcp-audit-v1" 0x00 stream 0x00 sequence 0x00 H(i-1) 0x00 canonical(body) )
H(0) = "sha256:" + 64 zeros
```

`canonical(body)` is RFC 8785 JSON canonicalization for the supported data model (objects, arrays, strings,
booleans, null, 64-bit integers). Binding the stream and sequence prevents moving or reordering events.
The C# implementation (`src/SecureMcp.Contracts/Audit/AuditChain.cs`) and the independent Python
implementation (`scripts/secmcp_ops/checkpoints.py`) are tested against the same vectors.

Appends go through `governance.append_audit_event` / `execution.append_audit_event`, `SECURITY DEFINER`
functions that lock the stream head, check the linkage and insert the event. The runtime roles have **no**
`INSERT`, `UPDATE`, `DELETE` or `TRUNCATE` on audit tables (scenario CR-02, integration tests).

## Signed checkpoints

```powershell
python scripts/manage.py checkpoint      # verify both chains, then sign their heads
python scripts/manage.py audit-verify    # recompute both chains and check every signed checkpoint
```

Checkpoints are Ed25519 signatures (key in `deploy/.operator/checkpoint-signing.key`, outside the database)
over `{stream, sequence, headHash, createdAt}`, stored in `deploy/.operator/checkpoints/`.

| Attack | Detected by |
|---|---|
| Edit one event body | hash mismatch at that sequence |
| Delete or reorder events | broken linkage / sequence gap |
| Rewrite history and recompute every later hash consistently | signed checkpoint no longer matches |
| Truncate or roll back the chain (e.g. restore an older backup) | chain shorter than a signed checkpoint |
| Forge a checkpoint | signature invalid |

Events appended after the latest checkpoint are only protected by the chain itself (weaker assurance) until
the next checkpoint. Anyone holding both database superuser access **and** the signing key could rewrite
everything; key custody is therefore an operator responsibility. After a restore, checkpoints that no
longer match are moved (not deleted) to `checkpoints/superseded/<recoveryId>/` and a new checkpoint
anchors the restored lineage.

## Investigation

A platform operator can reconstruct one operation from authoritative records:

```http
GET https://localhost:9443/api/v1/admin/audit/operations/{invocationId}    (role platform-operator)
```

It returns the invocation, approval and reviewer, authorities, the Broker's execution status and the
correlated audit events (sequence, type, outcome, reason, hash). Each access is itself audited
(`audit.access.granted`). `GET /api/v1/admin/audit/heads` returns both stream heads.

## Vault audit

Vault's native file audit device records every Vault request with HMAC-ed secret values
(`/vault/logs/audit.log`). The disclosure scan (scenario CR-01) checks that no known secret value appears in
it in clear text.

## Evidence packages

Scenario and performance runs write bounded packages to `evidence/runs/<timestamp>-<suite>/`
(`manifest.json`, `results.json`, `summary.md`). They contain minimized observations and counts, never raw
logs, tokens or secret values, and are excluded from version control. See
[testing-strategy.md](testing-strategy.md).
