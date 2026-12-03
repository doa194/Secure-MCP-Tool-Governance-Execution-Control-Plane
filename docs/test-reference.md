# Test reference: every automated test and what it protects

> **In plain words:** this page lists every automated test in the repository by name, says which security
> rule or behavior it protects, and explains why it lives at that test layer. Use it to answer "is this
> behavior tested, and how?" The overall approach is in [testing-strategy.md](testing-strategy.md); the
> live-platform scenarios are in [scenario-catalogue.md](scenario-catalogue.md); recorded results are in
> [verification-evidence.md](verification-evidence.md).

| Layer | Where | Tests | Needs |
|---|---|---|---|
| [OPA policy tests](#1-opa-policy-tests-18) | `policy/securemcp/invocation_test.rego` | 18 | Docker (runs in the pinned OPA image) |
| [.NET unit tests](#2-net-unit-tests-58) | `tests/SecureMcp.UnitTests/` | 58 | .NET SDK 10 |
| [.NET integration tests](#3-net-integration-tests-20) | `tests/SecureMcp.IntegrationTests/` | 20 | .NET SDK 10 and a running Docker engine |
| [Python tooling tests](#4-python-tooling-tests-13) | `tests/python/test_evidence_tooling.py` | 13 | the project virtual environment |
| [Live scenarios](scenario-catalogue.md) | `scripts/secmcp_ops/scenarios/catalogue.py` | 47 | the running platform |

Counts include each data-driven case (an xUnit `[InlineData]` row counts as one test).

---

## 1. OPA policy tests (18)

**File:** [`policy/securemcp/invocation_test.rego`](../policy/securemcp/invocation_test.rego).
**Run:** `python scripts/manage.py policy-test` (runs `opa test` inside the same pinned OPA image the
platform uses, so the tested engine is the deployed engine).

**Why this layer:** the policy is pure decision logic (input in, decision out). Testing it directly in OPA
is fast and exact; it does not need services, tokens or databases. Each test builds a policy input document
and asserts the decision object that the Governance service will later interpret.

| Test | Protects | Expected decision |
|---|---|---|
| `test_entitled_medium_restart_is_allowed_with_identity_obligation` | an operator may restart a normal staging workload | `ALLOW`, risk `medium`, obligation `current_identity_revalidation` (Governance re-checks the user in Keycloak before issuing the authority) |
| `test_critical_target_escalates_to_mandatory_review` | a critical target raises the risk to `high` | `APPROVAL_REQUIRED` with `human_approval` obligation |
| `test_large_stock_adjustment_requires_review` | a large stock change (delta 250) needs a human | `APPROVAL_REQUIRED` |
| `test_caller_cannot_lower_baseline_risk` | an extra `risk: "low"` hint in the input cannot lower the tool's baseline risk | risk stays `medium` |
| `test_schema_valid_but_policy_forbidden_argument_is_denied` | the policy has its own argument rules beyond the JSON schema (grace period 1 s is schema-valid but below the policy minimum of 5 s) | `DENY`, reason `RESTART_GRACE_BELOW_MINIMUM` |
| `test_production_target_outside_entitlement_is_denied` | an operator with only staging entitlement cannot touch production | `DENY` |
| `test_unentitled_principal_is_denied_not_offered_approval` | a user without the role is denied outright instead of being sent to an approver | `DENY` (not `APPROVAL_REQUIRED`) |
| `test_missing_principal_type_defaults_to_deny` | an input without `principal_type` is not trusted | `DENY`, reason `DEFAULT_DENY` only |
| `test_agent_without_delegation_is_denied` | an AI agent acting with no delegation from a human has no rights | `DENY` |
| `test_agent_within_delegation_is_allowed` | an agent may do what the delegation and the human's rights both allow | `ALLOW` |
| `test_delegation_cannot_exceed_own_entitlement` | a delegation cannot give the agent more than the delegating human has | `DENY` |
| `test_delegation_within_entitlement_is_permitted` | an operator may delegate `restart_workload` in staging up to `medium` risk | `permitted: true` |
| `test_agent_delegation_risk_ceiling_blocks_high_risk` | a delegation's `maxRisk` caps what the agent may request | `DENY` for higher risk |
| `test_agent_production_target_is_hard_prohibited` | agents may never act on production, whatever the delegation says | `DENY`, risk `prohibited` |
| `test_discovery_for_agent_is_limited_to_delegation` | an agent's `tools/list` shows only tools inside its delegation | of three tools only `operations.restart_workload` is visible |
| `test_reviewer_with_approver_role_is_eligible` | a user with the approver role for the environment may review | eligible |
| `test_reviewer_outside_environment_is_not_eligible` | the approver role does not cover production operations | not eligible |
| `test_self_review_is_never_eligible` | the requester can never approve their own request, even with the approver role | not eligible |

Recorded result: `PASS: 18/18`.

---

## 2. .NET unit tests (58)

**Project:** [`tests/SecureMcp.UnitTests`](../tests/SecureMcp.UnitTests) (xUnit v3 on Microsoft Testing
Platform).
**Run:** `dotnet test --project tests/SecureMcp.UnitTests/SecureMcp.UnitTests.csproj`

**Why this layer:** these behaviors are pure logic — encoding, hashing, validation, interpretation and
decision control. Unit tests prove them exhaustively and fast (the whole project runs in about 2 seconds)
without infrastructure.

### 2.1 Canonical encoding and audit hashing — `Contracts/CanonicalEncodingTests.cs` (11)

Canonical JSON (RFC 8785 style) is the byte form that intent digests and audit hashes are computed over.
Governance, the Broker and the Python checkpoint tool must agree byte for byte, otherwise approvals and
audit verification break. **The expected values were computed with the independent Python implementation**
(`scripts/secmcp_ops/checkpoints.py`), not with the code under test.

| Test | Cases | Protects |
|---|---|---|
| `Canonical_form_and_digest_match_the_independent_implementation` | 3 | key ordering (including Unicode keys such as `é`), nested objects and arrays, string escaping and large negative integers produce exactly the same bytes and SHA-256 digest as the Python tool |
| `Ambiguous_or_unsupported_input_is_rejected` | 5 | duplicate keys (`{"a":1,"a":2}`), trailing data, decimal numbers (`1.5`), exponent numbers (`1e3`) and integers beyond 64 bits are refused instead of being encoded in a possibly different way |
| `Nesting_beyond_the_supported_depth_is_rejected` | 1 | deeply nested input cannot exhaust resources or produce unbounded encodings |
| `The_same_event_hashes_differently_in_another_stream_or_position` | 1 | an audit event cannot be moved to another stream or another sequence position without changing its hash |
| `Audit_chain_hashes_match_the_independent_checkpoint_tool` | 1 | a chain of audit events computed in C# has the same hashes as the Python verifier computes |

### 2.2 Operation intent digest — `Contracts/OperationIntentTests.cs` (3)

The intent digest is the fingerprint of "who wants to do exactly what to which target under which contract".
A reviewer approves this digest and the Broker verifies it again before dispatch.

| Test | Protects |
|---|---|
| `Any_security_relevant_change_produces_a_different_digest` | changing the tool, route, target, any argument, contract revision or initiator changes the digest, so an approval for one intent cannot be used for another |
| `Argument_property_order_does_not_change_the_digest` | the same request written with properties in a different order is the same intent |
| `Digest_is_stable_and_round_trips_through_the_canonical_form` | the digest is deterministic and survives serialization and parsing |

### 2.3 Fail-closed policy interpretation — `Governance/PolicyInterpretationTests.cs` (12)

OPA returns JSON. The Governance service checks that this JSON follows decision contract v1 exactly before it
treats it as a decision.

| Test | Cases | Protects |
|---|---|---|
| `Valid_allow_is_decided_with_its_obligations` | 1 | a well-formed `ALLOW` is accepted together with its obligations |
| `Denial_is_a_valid_decision_not_a_failure` | 1 | a `DENY` is a normal decision (recorded as such), not an outage |
| `Approval_required_with_human_approval_obligation_is_decided` | 1 | `APPROVAL_REQUIRED` is valid only together with the `human_approval` obligation |
| `Contract_violations_are_technical_failures_not_decisions` | 9 | each of these is treated as a technical failure (nothing executes), never as `ALLOW`: result not an object; wrong contract version; unknown outcome; wrongly typed outcome; unknown risk; unknown obligation; approval without `human_approval` obligation; high risk allowed without review; prohibited risk not returned as a denial |

### 2.4 Tool contracts — `Governance/ToolContractTests.cs` (16)

A tool contract is the reviewed description of a tool: the argument schema, how exposed argument names map to
the upstream server's names, and which result fields may be returned. These tests use a small fixture
contract (`workloadId`, `graceSeconds`).

| Test | Cases | Protects |
|---|---|---|
| `Approved_profile_schema_is_accepted` | 1 | a schema inside the conservative profile can be approved |
| `Schemas_outside_the_profile_cannot_be_approved` | 5 | an open object (no `additionalProperties: false`), a nested object property, a `$ref`, a `$defs` block and a top-level array are refused at approval time |
| `Arguments_must_match_the_approved_schema_exactly` | 6 | only the exactly valid argument set passes; an extra `force: true`, the string `"10"` where a number is required (no type conversion), a value violating the pattern (`../etc/passwd`), a value below the minimum and a missing required property are all refused |
| `Mapping_renames_exposed_arguments_without_changing_values` | 1 | exposed names are translated to the upstream names without altering values |
| `Projection_keeps_only_allowlisted_scalar_fields` | 1 | only reviewed result fields leave the Broker (for example `internalEndpoint` is dropped) |
| `Projection_drops_allowlisted_fields_that_are_not_scalars` | 1 | an allowlisted field that suddenly contains an object or array is dropped, so nested content cannot be smuggled through |
| `Observation_digest_changes_when_upstream_description_drifts` | 1 | a changed upstream tool description changes the observed digest, which is what triggers quarantine |

### 2.5 Recovery interlock — `ServiceDefaults/RecoveryInterlockTests.cs` (7)

The interlock is a small operator-owned file that says whether the platform is in `normal` or `recovery`
mode. Services may only make protected progress in a well-formed `normal` state.

| Test | Cases | Protects |
|---|---|---|
| `Only_a_wellformed_normal_state_allows_progression` | 5 | `{"mode":"normal","epoch":"epoch-1"}` allows; `recovery` mode, a missing epoch, an empty epoch and non-JSON content all block |
| `Missing_file_blocks_progression` | 1 | a missing interlock file (for example after a careless restore) blocks instead of allowing |
| `A_switch_to_recovery_mode_is_observed_after_the_short_cache_window` | 1 | a switch to recovery mode takes effect within the short cache window, so a restore stops work quickly |

### 2.6 Agent controller — `Agent/AgentControllerTests.cs` (9)

The agent controller is deterministic code around the AI model. It decides which model proposals are even
sent to the Gateway. These tests drive the **real** controller with scripted (fake) model responses, so the
model's unpredictability does not make the tests unreliable. The real model is exercised separately by the
`agent` scenarios.

| Test | Protects |
|---|---|
| `Unknown_function_is_rejected_locally_and_never_submitted` | a function that is not in the governed catalog (e.g. `delete_workload`) is never sent |
| `Malformed_arguments_are_rejected_before_submission` | arguments that do not match the tool schema are corrected or refused locally |
| `Repeated_invalid_proposals_exhaust_the_correction_budget` | the model cannot loop forever producing invalid proposals |
| `Only_the_first_of_several_parallel_proposals_is_considered` | one user request causes at most one governed submission |
| `After_a_denial_tools_are_withdrawn_and_nothing_else_is_submitted` | after a denial the model cannot try other tools to get around it |
| `Repeated_proposal_after_an_uncertain_outcome_is_not_resubmitted` | an operation whose result is uncertain is never retried automatically (it might have happened already) |
| `Success_prose_that_contradicts_the_authoritative_outcome_is_suppressed` | if the model claims success but the platform reported something else, the false claim is replaced |
| `Confirmed_execution_keeps_the_model_explanation` | a real, confirmed success keeps the model's wording |
| `Projected_tool_results_are_labelled_as_data_and_bounded` | tool output returned to the model is size-bounded and labelled as data, not instructions |

Recorded result: 58 passed, 0 failed, about 2.4 seconds.

---

## 3. .NET integration tests (20)

**Project:** [`tests/SecureMcp.IntegrationTests`](../tests/SecureMcp.IntegrationTests).
**Run:** `dotnet test --project tests/SecureMcp.IntegrationTests/SecureMcp.IntegrationTests.csproj`
(Docker must be running).

**Why this layer:** these behaviors depend on what PostgreSQL itself does — row locks, unique constraints,
`SECURITY DEFINER` functions, role grants and transactions. A mock database could not prove them.

**How the database is prepared** ([`PostgresFixture.cs`](../tests/SecureMcp.IntegrationTests/PostgresFixture.cs)):

1. Testcontainers starts the **same pinned PostgreSQL 19 image** the platform uses
   (`postgres:19.0@sha256:4ea94de5…`), with random passwords generated for this run.
2. The container is initialized by the **deployment's own role script**
   (`deploy/config/postgres/init/00-roles.sh`), so roles and grants are the real ones.
3. Both services' migrations run exactly as in the deployment: as the migrator login acting through its
   owner role.
4. Tests connect as the **least-privileged runtime roles** (`governance_runtime`, `broker_runtime`), so a grant
   mistake fails here instead of in the running system.
5. Governance seed data uses the reviewed registry document (`deploy/config/governance/registry.json`).

### 3.1 Single-use authority — `AuthorityConsumptionTests.cs` (8)

| Test | Protects |
|---|---|
| `Concurrent_consumption_admits_exactly_one_execution` | many parallel attempts to consume the same authority produce exactly one admission |
| `Repeating_the_same_admission_is_idempotent_not_a_second_admission` | the same Broker retrying its own admission gets the same answer, not a second execution |
| `A_different_intent_digest_is_never_admitted` | an authority issued for one intent cannot be used for a different one |
| `An_expired_authority_cannot_be_consumed` | an authority past its 60-second lifetime is refused |
| `Disabling_the_capability_after_issuance_invalidates_the_authority` | disabling a tool after the authority was issued still stops the execution |
| `Recovery_mode_blocks_admission` | nothing is admitted while the platform is in recovery mode |
| `A_caller_other_than_the_broker_is_refused` | only the Broker identity may consume an authority |
| `An_admission_waits_for_an_in_flight_restriction_and_then_honours_it` | if a restriction (gate close, disable) is being committed at the same moment, the admission waits for it and then obeys it — restrictions win races |

### 3.2 Audit evidence — `AuditEvidenceTests.cs` (7)

| Test | Cases | Protects |
|---|---|---|
| `Runtime_roles_cannot_modify_or_delete_audit_records` | 3 | `governance_runtime` on `governance.audit_events` and `governance.audit_heads`, and `broker_runtime` on `execution.audit_events`, cannot update, delete or truncate evidence |
| `Appended_events_form_a_chain_that_recomputes_independently` | 1 | events appended through the database function recompute to the same chain outside the database |
| `Append_function_refuses_an_event_that_does_not_link_to_the_head` | 1 | an event whose previous-hash does not match the current head is refused (`audit chain linkage violated`) |
| `Rolling_back_a_transition_also_discards_its_evidence` | 1 | evidence and the state change commit or roll back together, so there is never evidence of something that did not happen (or the reverse) |
| `A_tampered_event_body_no_longer_matches_its_recorded_hash` | 1 | editing an event body directly (as a superuser would) is detected by recomputation |

### 3.3 Broker persistence — `BrokerPersistenceTests.cs` (2)

| Test | Protects |
|---|---|
| `A_second_execution_for_the_same_authority_is_refused_by_the_database` | even if the admission logic failed, a unique constraint refuses a second execution row for the same authority (defense in depth) |
| `Broker_runtime_role_cannot_read_governance_owned_tables` | the Broker can learn Governance state only through the HTTP contract, never by reading Governance's tables |

### 3.4 Outcome recording — `OutcomeRecordingTests.cs` (3)

| Test | Protects |
|---|---|
| `Repeating_the_same_outcome_records_no_additional_evidence` | a background worker re-reporting the same state does not flood the audit chain |
| `An_established_outcome_is_never_overwritten` | once an outcome such as `completed` or `failed` is recorded it cannot be changed |
| `An_uncertain_outcome_can_be_established_by_reconciliation` | `uncertain` is the one state that may later become a definite outcome through receipt reconciliation |

Recorded result: 20 passed, 0 failed, about 21 seconds (including the container start).

---

## 4. Python tooling tests (13)

**File:** [`tests/python/test_evidence_tooling.py`](../tests/python/test_evidence_tooling.py).
**Run:** `python -m unittest discover -s tests/python -v` (inside the activated virtual environment).

**Why this layer:** the operator tools check the platform's evidence. If the checker itself were wrong, a
tampered chain or a modified backup could look fine. These tests use in-memory data and temporary files;
they need no platform.

| Group | Test | Protects |
|---|---|---|
| `ChainVerificationTests` | `test_intact_chain_verifies` | a correct chain is reported valid |
| | `test_edited_body_is_detected` | a changed event body is found |
| | `test_removed_event_is_detected` | a deleted event is found |
| | `test_head_that_does_not_match_the_last_event_is_detected` | a head record that does not match the last event is found |
| | `test_vectors_match_the_dotnet_implementation` | Python and C# compute identical canonical bytes and hashes |
| `CheckpointTests` | `test_unchanged_chain_matches_signed_checkpoint` | an untouched chain matches its Ed25519-signed checkpoint |
| | `test_consistently_recomputed_history_is_caught_by_the_checkpoint` | rewriting history and recomputing every later hash consistently is still caught by the signed checkpoint |
| | `test_truncation_or_rollback_is_caught_by_the_checkpoint` | a chain shorter than a checkpoint (truncation or restoring an old backup) is found |
| | `test_forged_checkpoint_signature_is_rejected` | a checkpoint with an invalid signature is refused |
| `BackupEncryptionTests` | `test_round_trip_restores_identical_bytes` | an encrypted backup artifact decrypts to exactly the original bytes |
| | `test_modified_ciphertext_is_refused` | a single changed byte in an encrypted artifact is detected (authenticated encryption) |
| | `test_artifact_cannot_be_swapped_under_another_name` | an encrypted artifact cannot be presented as another artifact (the name is bound into the encryption as associated data) |
| `StatisticsTests` | `test_percentiles_interpolate` | the latency percentiles reported by `measure` are computed correctly |

The backup tests print `backup encryption key created in deploy/.operator…` because they create a key for a
temporary test directory; this is expected output, not a change to the real operator key.

Recorded result: 13 passed, 0 failed.

---

## 5. What is deliberately not a unit or integration test

These behaviors are verified by [live scenarios](scenario-catalogue.md) instead, because only the running
deployment can prove them:

| Behavior | Why it needs the real platform | Scenario |
|---|---|---|
| tokens, audiences and the authorization challenge | real Keycloak signatures and the real Gateway middleware | ID-01 … ID-05 |
| network isolation | real Docker networks and the real egress filter | NET-01, NET-02 |
| container hardening | real container runtime settings | NET-03 |
| secrets never leak | real logs, traces and audit data | CR-01 |
| outage behavior | stopping real OPA, Vault and Broker containers | FT-03 … FT-05 |
| replay-safe restore | real backup and restore of all stores | RC-01 |
| real model behavior | the real local model | AI-01 … AI-04 |

No test exists only to raise coverage; there are no tests for generated code, simple data classes or
configuration files whose behavior the running platform checks more reliably.
