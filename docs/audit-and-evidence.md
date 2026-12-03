# Audit and evidence

> **In plain words:** every important decision is written into a ledger where each entry contains the
> fingerprint of the entry before it. Changing or removing an old entry breaks the chain. An operator
> regularly signs the end of the chain with a private key kept outside the database, so even a complete,
> careful rewrite is detected.

Telemetry (logs, traces, metrics) is diagnostic only and is never used as evidence.

## 1. Two evidence streams

| Stream | Owner | Tables | Records |
|---|---|---|---|
| `governance-audit` | Governance | `governance.audit_events`, `governance.audit_heads` | policy releases and activations, gate changes, registry provisioning, reconciliation and trust transitions, delegations, policy decisions, approvals, authorities, commitments, invocation outcomes, Gateway ingress observations, audit access, reconciliation requests, restores |
| `broker-audit` | Broker | `execution.audit_events`, `execution.audit_heads` | execution preparation, admission, dispatch commitment, effect classification, verification rejections, cancellation, reconciliation |

Examples of Governance event types: `policy.release.registered`, `policy.release.activated`,
`policy.gate.closed`, `registry.capability.approve`, `registry.reconciliation.completed`,
`delegation.created`, `policy.evaluation.decided`, `policy.evaluation.unavailable`, `approval.created`,
`approval.granted`, `approval.rejected`, `authority.issued`, `authority.consumed`, `authority.invalidated`,
`execution.dispatch.committed`, `invocation.outcome.recorded`, `invocation.rejected`,
`identity.authentication.failed`, `mcp.version.rejected`, `audit.access.granted`,
`invocation.reconciliation.requested`, `recovery.restore.applied`.

## 2. What an event contains

```json
{
  "schemaVersion": 1,
  "eventId": "47f6c89a-…",
  "eventType": "invocation.outcome.recorded",
  "outcome": "completed",
  "reasonCode": null,
  "occurredAtUtc": "2026-12-02T15:16:47.5378593Z",
  "producer": "governance-service",
  "actor": { "type": "workload", "ref": "governance-service" },
  "correlation": { "traceId": null },
  "operation": { "invocationId": "605b67c9-…", "approvalId": null, "authorityId": null,
                 "executionId": null, "intentDigest": null, "policyRevision": null },
  "details": { "state": "completed", "effect": "confirmed_success" }
}
```

Events contain **no tokens, secrets, raw prompts or tool payloads**. Users appear only as Keycloak subject
ids. This is checked on the running platform by scenario CR-01.

## 3. The hash chain

```text
H(i) = SHA-256( "secure-mcp-audit-v1" 0x00 stream 0x00 sequence 0x00 H(i-1) 0x00 canonical(body) )
H(0) = "sha256:" followed by 64 zeros
```

* `canonical(body)` is RFC 8785 JSON canonicalization for the supported data model (objects, arrays,
  strings, booleans, null, 64-bit integers). The same event always produces the same bytes.
* Binding the stream name and sequence number prevents moving events between streams or reordering them.
* The C# implementation (`src/SecureMcp.Contracts/Audit/AuditChain.cs`) and an independent Python
  implementation (`scripts/secmcp_ops/checkpoints.py`) are tested against the same reference values.

```mermaid
flowchart LR
    G0["H(0) genesis"] --> E1["event 1<br/>prev = H(0)<br/>hash = H(1)"]
    E1 --> E2["event 2<br/>prev = H(1)<br/>hash = H(2)"]
    E2 --> E3["event 3<br/>prev = H(2)<br/>hash = H(3)"]
    E3 --> HD["stream head<br/>sequence 3, H(3)"]
    HD -. signed by operator .-> CP["checkpoint<br/>Ed25519 signature"]
```

### How events are appended

1. The service opens the transaction for its state change.
2. `lock_audit_head(stream)` locks the stream head row and returns the current sequence and hash.
3. The service builds the event body, computes the next hash and calls
   `append_audit_event(stream, sequence, id, type, time, body, previous_hash, hash)`.
4. The `SECURITY DEFINER` function verifies the linkage (`audit chain linkage violated` otherwise), inserts
   the event and advances the head.
5. The transaction commits — or rolls back together with the state change.

Runtime roles have no `INSERT`, `UPDATE`, `DELETE` or `TRUNCATE` privilege on audit tables; the only way in
is the function.

## 4. Signed checkpoints

```powershell
python scripts/manage.py checkpoint
```

```powershell
python scripts/manage.py audit-verify
```

`checkpoint` recomputes both chains and signs `{stream, sequence, headHash, createdAt}` with the Ed25519 key
in `deploy/.operator/checkpoint-signing.key`, writing one file per stream to `deploy/.operator/checkpoints/`.
`audit-verify` recomputes every hash of both chains with the independent Python implementation and checks
every signed checkpoint.

| Attack | Detected because |
|---|---|
| edit one event body | recomputed hash differs at that sequence |
| delete or reorder events | linkage breaks or a sequence is missing |
| rewrite history and recompute all later hashes consistently | a signed checkpoint no longer matches |
| truncate or roll back the chain (e.g. restore an old backup) | the chain is shorter than a signed checkpoint |
| forge a checkpoint | the Ed25519 signature is invalid |

A recorded verification of the running platform is in [verification-evidence.md](verification-evidence.md).

### Limits

* Events after the latest checkpoint are protected by the chain alone until the next `checkpoint` run.
* Someone holding database superuser access **and** the signing key could rewrite everything; protecting
  the key is an operator responsibility.
* After a restore, checkpoints that no longer match are moved (never deleted) to
  `checkpoints/superseded/<recoveryId>/`, a `recovery.restore.applied` event is appended and a new checkpoint
  anchors the restored lineage. After `reset`, old checkpoints are moved to `checkpoints/retired/`.

## 5. Investigating one operation

```http
GET https://localhost:9443/api/v1/admin/audit/operations/{invocationId}     (role platform-operator)
```

Returns the invocation (tool, state, outcome, effect, risk, intent digest, initiator subject, client,
delegation, target, times), the approval and its reviewer, all authorities, the Broker's execution status and
every correlated audit event (sequence, type, outcome, reason, hash). Each access is itself audited
(`audit.access.granted`). `GET /api/v1/admin/audit/heads` returns both chain heads.

## 6. Vault's own audit log

Vault's file audit device records every Vault request and response with secret values replaced by HMACs
(`/vault/logs/audit.log` in the `vault-audit` volume). The disclosure scan (CR-01) confirms that no known
secret appears there in clear text.

## 7. Evidence packages

Scenario and performance runs write bounded packages to `evidence/runs/<UTC time>-<suite>/`:

| File | Content |
|---|---|
| `manifest.json` | git commit, configuration and policy source digests, image ids, policy gate, model and digest, host facts, interlock |
| `results.json` | per scenario: id, revision, threat, requirements, expected outcome, status, checks, minimized observations, duration |
| `summary.md` | status counts and a one-line table per scenario |

Packages contain minimized observations and counts only — never raw logs, tokens or secret values — and
are excluded from version control.

## 8. How it is verified

| Behavior | Evidence |
|---|---|
| Runtime roles cannot modify evidence | CR-02; `Runtime_roles_cannot_modify_or_delete_audit_records` (3 cases) |
| Chain recomputes independently | `Appended_events_form_a_chain_that_recomputes_independently`; EV-01 |
| Broken linkage refused | `Append_function_refuses_an_event_that_does_not_link_to_the_head` |
| Evidence rolls back with its transition | `Rolling_back_a_transition_also_discards_its_evidence` |
| Tampering detected | `A_tampered_event_body_no_longer_matches_its_recorded_hash`; Python checkpoint tests |
| C# and Python agree | `Audit_chain_hashes_match_the_independent_checkpoint_tool`; `test_vectors_match_the_dotnet_implementation` |
