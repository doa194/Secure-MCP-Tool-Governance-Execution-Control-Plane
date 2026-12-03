# Authorization and policy

> **In plain words:** the rules about "who may do what, where, and how risky it is" are written in a
> small rule language (Rego) and evaluated by OPA. The application asks OPA a question with verified facts
> and gets back one of three answers: allow, deny, or "a human must approve". Anything unexpected counts
> as "no".

## 1. Where policy lives

[`policy/securemcp`](../policy/securemcp) is a versioned policy bundle:

| File | Package | Answers |
|---|---|---|
| `invocation.rego` | `securemcp.invocation` | may this call happen, at what risk, with which obligations? |
| `lifecycle.rego` | `securemcp.discovery` | which tools may this caller see? |
| `review.rego` | `securemcp.review` | may this reviewer decide this approval? |
| `delegation.rego` | `securemcp.delegation` | may this user delegate this scope to an agent? |
| `meta.rego` | `securemcp.meta` | readiness document used to read the loaded revision |
| `authz.rego` | `system.authz` | who may call OPA's own API |
| `common.rego` | `securemcp.common` | shared helpers (risk ranks, role grants) |
| `config/data.json` | data | role grants, reviewer limits, prohibitions, constraints |
| `invocation_test.rego` | tests | 18 policy unit tests |
| `../.manifest` | bundle manifest | roots `securemcp` and `system` |

## 2. Policy data

```json
{
  "roles": {
    "requester":       { "tools": ["operations.get_workload_status", "inventory.get_stock"], "environments": ["staging"] },
    "operator":        { "tools": ["operations.get_workload_status", "operations.restart_workload"], "environments": ["staging"] },
    "inventory-clerk": { "tools": ["inventory.get_stock", "inventory.adjust_stock"], "environments": ["staging"] }
  },
  "reviewers":   { "environments": ["staging"], "max_risk": "high" },
  "prohibited":  { "agent_environments": ["production"] },
  "constraints": { "restart_min_grace_seconds": 5, "adjust_stock_high_risk_threshold": 100 }
}
```

No role grants anything in production, so production targets are always denied; for agents it is
additionally a hard **prohibition** that no approval can override.

## 3. The question Governance asks

Governance builds the input only from trusted sources: the validated token, the stored delegation, the
registry's approved contract, the registry's resource record and the schema-validated arguments. Labels in
the caller's request (such as an `environment` argument) are never used as facts.

```json
{
  "contract_version": 1,
  "purpose": "invocation",
  "principal": { "issuer": "https://keycloak.localhost:8443/realms/secure-mcp", "subject": "…",
                 "principal_type": "human", "roles": ["inventory-clerk", "operator", "requester"],
                 "client_id": "mcp-test-client", "client_kind": "direct" },
  "delegation": { "present": false, "active": false, "allowed_tools": [], "allowed_environments": [], "max_risk": "none" },
  "tool": { "tool_id": "tool-ops-restart", "exposed_name": "operations.restart_workload",
            "baseline_risk": "medium", "effect_class": "mutation", "contract_revision": 1 },
  "resource": { "id": "staging-ledger", "kind": "workload", "environment": "staging", "criticality": "critical" },
  "arguments": { "workloadId": "staging-ledger", "gracePeriodSeconds": 5 }
}
```

`purpose` is `invocation` for Governance's decision, `dispatch` for the Broker's re-evaluation just before
execution, and `preview` when Governance computes which targets to offer in a requester clarification
(argument constraints are not applied to a preview, because no arguments exist yet).

## 4. The answer: decision contract v1

```json
{ "contract_version": 1, "outcome": "APPROVAL_REQUIRED", "effective_risk": "high",
  "reason_codes": ["PERMISSION_SATISFIED", "HIGH_RISK_REQUIRES_HUMAN_REVIEW"],
  "obligations": ["human_approval", "current_identity_revalidation"] }
```

| Field | Values |
|---|---|
| `outcome` | `ALLOW`, `DENY`, `APPROVAL_REQUIRED` |
| `effective_risk` | `low`, `medium`, `high`, `prohibited` |
| `reason_codes` | e.g. `PERMISSION_SATISFIED`, `ROLE_NOT_ENTITLED`, `DELEGATION_MISSING_OR_INACTIVE`, `DELEGATION_SCOPE_EXCEEDED`, `RESTART_GRACE_BELOW_MINIMUM`, `AGENT_TARGETS_PROHIBITED_ENVIRONMENT`, `HIGH_RISK_REQUIRES_HUMAN_REVIEW`, `DEFAULT_DENY` |
| `obligations` | `human_approval`, `current_identity_revalidation` |

## 5. How the invocation rules work

```mermaid
flowchart TD
    I[valid input?] -->|no| D0[DENY DEFAULT_DENY]
    I -->|yes| P{hard prohibition?<br/>agent → production}
    P -->|yes| D1[DENY, risk prohibited]
    P -->|no| R[effective risk = max of baseline,<br/>critical target → high,<br/>delta above 100 → high]
    R --> Q{permitted?<br/>role grants tool in environment<br/>AND agent delegation covers it<br/>AND argument constraints hold}
    Q -->|no| D2[DENY with reasons]
    Q -->|yes| H{risk high?}
    H -->|yes| A[APPROVAL_REQUIRED<br/>human_approval + identity re-check]
    H -->|no, medium| M[ALLOW + identity re-check]
    H -->|no, low| L[ALLOW]
```

1. **Input validity.** Contract version 1, a human principal, a known client kind, a valid baseline risk.
   Anything else falls through to the default `DENY` (`DEFAULT_DENY`).
2. **Prohibitions.** An agent client targeting a prohibited environment is denied with risk `prohibited`.
3. **Risk escalation.** Risk only goes up: the maximum of the tool's baseline, `high` for a critical target,
   and `high` for a stock delta whose absolute value exceeds 100.
4. **Permission.** A role must grant the tool in the target's environment. For agents, the delegation must be
   active and cover the tool, the environment and the effective risk. Argument constraints must hold
   (restart grace period ≥ 5 seconds).
5. **Outcome.** High → `APPROVAL_REQUIRED`; medium → `ALLOW` with `current_identity_revalidation`; low → `ALLOW`.

### Worked examples (from the policy tests and scenarios)

| Caller | Request | Decision |
|---|---|---|
| alice (direct) | status of `staging-payments` | ALLOW, low |
| alice (direct) | restart `staging-inventory`, grace 10 | ALLOW, medium, identity re-check |
| alice (direct) | restart `staging-ledger` (critical) | APPROVAL_REQUIRED, high |
| alice (direct) | adjust `SKU-1002` by 150 | APPROVAL_REQUIRED, high |
| alice (direct) | restart `prod-payments` | DENY (`ROLE_NOT_ENTITLED`) |
| demo-agent for alice | restart `prod-payments` | DENY, prohibited (`AGENT_TARGETS_PROHIBITED_ENVIRONMENT`) |
| demo-agent, no delegation | anything | DENY (`DELEGATION_MISSING_OR_INACTIVE`) |
| demo-agent, delegation max `medium` | restart `staging-ledger` (high) | DENY (`DELEGATION_SCOPE_EXCEEDED`) |
| carol | restart `staging-payments` | DENY (`ROLE_NOT_ENTITLED`) |
| alice | restart with grace 1 | DENY (`RESTART_GRACE_BELOW_MINIMUM`) |

## 6. Fail-closed interpretation in the application

`OpaPolicyClient.Interpret` (Governance) accepts a result only if it matches contract v1 exactly. These are
**technical failures**, never allows:

| Situation | Result |
|---|---|
| OPA unreachable, timeout (2 s), HTTP error | `unavailable` |
| no result (undefined decision) | contract invalid |
| contract version ≠ 1, unknown outcome or risk | contract invalid |
| an obligation the application cannot enforce | contract invalid |
| `ALLOW` with risk `high` | contract invalid |
| `prohibited` risk with anything but `DENY` | contract invalid |
| `APPROVAL_REQUIRED` without `human_approval` | contract invalid |

The Broker evaluates the policy again before dispatch with the initiator's **current** roles, so a role or
policy change between approval and execution is honored.

## 7. Discovery, reviewer and delegation policies

| Policy | Rule |
|---|---|
| Discovery | a tool is visible if a role grants it (any environment); for agents only if the active delegation lists it. Listing is never permission. |
| Reviewer eligibility | `approver` role, not the requester, staging environment, risk up to high, using current roles from Keycloak |
| Delegation | every requested tool × environment must be granted by the delegating user's roles; non-empty lists; valid max risk |

## 8. Protecting OPA itself

OPA runs with `--authentication=token --authorization=basic`. `authz.rego` allows:

* `POST /v1/data/securemcp/...` only for the Governance and Broker evaluation tokens;
* `GET /metrics` only for the Prometheus token;
* `GET /health` for health checks;
* nothing else — no policy or data can be written through the API.

Token values never enter the bundle: `authz.rego` compares the SHA-256 of the presented token with hashes
supplied in OPA's environment (`deploy/.runtime/opa.env`). The bundle is loaded from a local file under the
stable name `securemcp` ([`deploy/config/opa/opa.yaml`](../deploy/config/opa/opa.yaml)); there is no remote
bundle server and no decision-log upload.

## 9. Controlled policy activation

```mermaid
flowchart LR
    S[policy source] -->|opa build, revision r-digest| R[immutable bundle]
    R -->|register revision + artifact digest| GV[Governance]
    GV -->|close security gate| X[new admissions stop]
    X -->|replace active bundle, restart OPA| O[OPA]
    O -->|decision provenance reports revision| GV
    GV -->|match: open gate with required revision| OK[protected work resumes]
    GV -->|mismatch| NO[gate stays closed]
```

`python scripts/manage.py policy-activate --reason "..."` runs as the platform operator `erin`:

1. build the bundle with revision `r-<first 12 hex digits of the source digest>` (test files excluded);
2. register the release (revision + SHA-256 of the artifact); re-registering a revision with different
   content is refused (`RELEASE_CONTENT_CONFLICT`);
3. close the security gate;
4. atomically replace `deploy/.runtime/opa/active/securemcp.tar.gz` and restart OPA;
5. ask Governance to verify: it queries `securemcp/meta/ready` with provenance and opens the gate only when
   OPA reports exactly the registered revision for the bundle `securemcp`.

Every authority records the policy revision it was issued under, which must equal the gate's required
revision. Rollback is an ordinary activation of an earlier revision.

## 10. How it is verified

| Layer | Coverage |
|---|---|
| `python scripts/manage.py policy-test` | 18 Rego tests covering entitlement, delegation scope and ceiling, prohibitions, risk escalation, argument constraints, reviewer eligibility, self-review and discovery |
| .NET unit tests | `PolicyInterpretationTests`: 12 fail-closed and valid-decision cases |
| Scenarios | AZ-01…AZ-03, ID-05, FT-03 (OPA down → nothing executes) |
| Runtime | `/health/security` shows the verified revision (`policy r-888b5907eeb6` in the recorded evidence) |
