# Management API reference

Human-facing API of the Governance Service on `https://localhost:9443` (host loopback only). Every request
needs an access token from the `governance-cli` client (audience `governance-api`, human principal) and the
role listed per group. Handlers apply further contextual checks (ownership, reviewer eligibility, current
identity). Roles are separate duties: an administrator is not a reviewer and neither can execute tools.

Getting a token for a test user with the operator tooling:

```powershell
python -c "import sys; sys.path.insert(0,'scripts'); from secmcp_ops import identity; print(identity.access_token('bob', 'governance-cli'))"
```

## Delegations — role `requester`

| Method | Path | Body / result |
|---|---|---|
| POST | `/api/v1/delegations` | `{clientId, purpose, tools[], environments[], maxRisk, durationMinutes}` → grant (max 30 minutes; scope limited by the caller's own roles) |
| GET | `/api/v1/delegations` | the caller's grants |
| POST | `/api/v1/delegations/{grantId}/revoke` | 204; ordered through the security gate |

## Approvals — role `approver`

| Method | Path | Body / result |
|---|---|---|
| GET | `/api/v1/approvals/pending` | requests the caller may decide (operation, target, environment, criticality, arguments, effective risk, contract revision, intent digest, deadlines) |
| GET | `/api/v1/approvals/{approvalId}` | one request |
| POST | `/api/v1/approvals/{approvalId}/approve` | `{reason}`; refused for self-approval, ineligible reviewers or a request already decided |
| POST | `/api/v1/approvals/{approvalId}/reject` | `{reason}` |

## Registry — role `governance-admin`

| Method | Path | Body / result |
|---|---|---|
| GET | `/api/v1/admin/registry` | tools with revisions, trust state, enabled flag |
| POST | `/api/v1/admin/registry/provision` | create missing candidates from `registry.json`; report differences |
| POST | `/api/v1/admin/registry/servers/{serverId}/reconcile` | Broker observation; matched / baselined / quarantined / unregistered |
| POST | `/api/v1/admin/registry/tools/{toolId}/enable` · `/disable` | `{reason}` |
| POST | `/api/v1/admin/registry/tools/{toolId}/trust/{action}` | `{revision, reason}`; action `approve`, `reject`, `quarantine`, `restore`, `retire` |

## Policy, evidence and recovery — role `platform-operator`

| Method | Path | Body / result |
|---|---|---|
| POST | `/api/v1/admin/policy/releases` | `{revision, artifactDigest, sourceReference}`; immutable |
| POST | `/api/v1/admin/policy/close-gate` | `{reason}` |
| POST | `/api/v1/admin/policy/activate` | `{revision}` → `{outcome: activated \| verification_failed, observedRevision, gateState}` |
| GET | `/api/v1/admin/gate` | `{state, generation, requiredPolicyRevision, isOpen}` |
| GET | `/api/v1/admin/audit/heads` | Governance and Broker chain heads |
| GET | `/api/v1/admin/audit/operations/{invocationId}` | full reconstruction of one operation (audited access) |
| POST | `/api/v1/admin/operations/{invocationId}/reconcile` | receipt-based reconciliation of an uncertain outcome |

## Errors

Refusals are RFC 9457 problem responses whose `title` is a stable code: 404 for unknown objects, 409 for a
review that is no longer pending, 503 when identity or policy cannot be checked (fail-closed), and 400/403
for other refusals (for example `RELEASE_CONTENT_CONFLICT`, `ILLEGAL_TRUST_TRANSITION`,
`UPSTREAM_NOT_OBSERVED`, self-approval or an ineligible reviewer). Unexpected errors return a generic
problem response without internal details.

## Health

`/health/live`, `/health/ready`, `/health/security` are available without authentication on the same port.
