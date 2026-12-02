# Authorization and policy

Authorization decisions are made by Open Policy Agent (OPA) from a versioned Rego bundle in
[`policy/securemcp`](../policy/securemcp). Governance and the Broker call OPA over TLS with their own
evaluation tokens and interpret the answer fail-closed.

## Bundle contents

| File | Package | Decision |
|---|---|---|
| `invocation.rego` | `securemcp.invocation` | per-call decision (contract v1) |
| `lifecycle.rego` | `securemcp.discovery` | which tools a caller may see |
| `review.rego` | `securemcp.review` | whether a reviewer is eligible for an approval |
| `delegation.rego` | `securemcp.delegation` | whether a user may delegate the requested scope |
| `meta.rego` | `securemcp.meta` | readiness document used to read bundle provenance |
| `authz.rego` | `system.authz` | OPA's own API authorization (token hashes from environment) |
| `common.rego`, `config/data.json` | shared helpers and policy data (roles, reviewers, constraints) |
| `invocation_test.rego` | policy unit tests (`opa test`) |

### Role grants (`config/data.json`)

| Role | Tools | Environments |
|---|---|---|
| requester | `operations.get_workload_status`, `inventory.get_stock` | staging |
| operator | `operations.get_workload_status`, `operations.restart_workload` | staging |
| inventory-clerk | `inventory.get_stock`, `inventory.adjust_stock` | staging |

Reviewers may approve staging operations up to High risk. Agents are prohibited from targeting production.
Constraints: restart grace period ≥ 5 seconds; a stock delta above 100 raises risk to High.

## Decision contract v1

```json
{ "contract_version": 1, "outcome": "ALLOW | DENY | APPROVAL_REQUIRED",
  "effective_risk": "low | medium | high | prohibited",
  "reason_codes": ["..."], "obligations": ["human_approval", "current_identity_revalidation"] }
```

Rules in `invocation.rego`:

1. **Prohibitions** (cannot be approved): agent client targeting a prohibited environment.
2. **Risk** only escalates from the approved baseline: critical target → high; `|delta| > 100` → high.
3. **Permission** requires a role grant for tool × environment, and for agents an active delegation that
   covers the tool, the environment and the effective risk; argument constraints must hold.
4. **High** risk → `APPROVAL_REQUIRED` with `human_approval` and `current_identity_revalidation`.
   **Medium** → `ALLOW` with `current_identity_revalidation`. **Low** → `ALLOW`.
5. Anything else falls through to the default `DENY`.

Governance additionally refuses ("contract invalid", fail-closed) when OPA returns an unknown outcome or
risk, an unsupported obligation, `ALLOW` for High risk, a non-DENY for `prohibited`, or
`APPROVAL_REQUIRED` without `human_approval`. These checks are unit tested
(`tests/SecureMcp.UnitTests/Governance/PolicyInterpretationTests.cs`).

The Broker evaluates the same policy again before dispatch with current identity data, so a policy or role
change between approval and execution is honored.

## OPA hardening

* `--authentication=token --authorization=basic`: only the Governance and Broker evaluation tokens may query
  `/v1/data/securemcp/...`; the Prometheus token may read `/metrics`; nothing can write policies or data.
  Token values never enter the bundle — `authz.rego` compares SHA-256 hashes supplied through
  `deploy/.runtime/opa.env`.
* The bundle is loaded from a local file under the stable name `securemcp`
  ([`deploy/config/opa/opa.yaml`](../deploy/config/opa/opa.yaml)); there is no remote bundle server or
  decision-log upload.

## Controlled policy activation

```mermaid
flowchart LR
    S[policy source] -->|opa build, revision r-<digest>| R[immutable release]
    R -->|register revision + artifact digest| GV[Governance]
    GV -->|close security gate| X[no new admissions]
    X -->|install bundle, restart OPA| O[OPA]
    O -->|decision provenance reports revision| GV
    GV -->|match: open gate with required revision| OK[protected work resumes]
```

`python scripts/manage.py policy-activate` performs these steps as the platform operator `erin`:

1. build the bundle with revision `r-<first 12 hex of the source digest>` (tests excluded);
2. register the release (revision + SHA-256 of the artifact) — re-registering a revision with different
   content is refused;
3. close the security gate (new admissions and dispatch commitments stop);
4. atomically replace `deploy/.runtime/opa/active/securemcp.tar.gz` and restart OPA;
5. ask Governance to verify: it queries OPA's decision provenance and opens the gate **only** if OPA reports
   exactly the registered revision. Otherwise the gate stays closed.

Every authority records the policy revision it was issued under and must equal the gate's required revision.

## Testing policy

```powershell
python scripts/manage.py policy-test
```

runs the 18 Rego unit tests inside the pinned OPA image (no network).
