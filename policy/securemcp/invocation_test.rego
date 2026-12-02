# Native OPA tests for the policy rules (run with `opa test` through scripts/manage.py policy-test).
# They cover permission composition, delegation, prohibitions, risk escalation, mandatory review,
# reviewer eligibility and default deny. Application-side enforcement is tested separately in xUnit.
package securemcp.invocation_test

import data.securemcp.delegation
import data.securemcp.discovery
import data.securemcp.invocation
import data.securemcp.review
import rego.v1

base := {
	"contract_version": 1,
	"purpose": "invocation",
	"principal": {"issuer": "iss", "subject": "alice", "principal_type": "human", "roles": ["requester", "operator"], "client_id": "mcp-test-client", "client_kind": "direct"},
	"delegation": {"present": false, "active": false, "allowed_tools": [], "allowed_environments": [], "max_risk": "none"},
	"tool": {"tool_id": "t", "exposed_name": "operations.restart_workload", "baseline_risk": "medium", "effect_class": "mutation", "contract_revision": 1},
	"resource": {"id": "staging-payments", "kind": "workload", "environment": "staging", "criticality": "standard"},
	"arguments": {"workloadId": "staging-payments", "gracePeriodSeconds": 10},
}

agent_input := object.union(base, {
	"principal": object.union(base.principal, {"client_id": "demo-agent", "client_kind": "agent"}),
	"delegation": {"present": true, "active": true, "allowed_tools": ["operations.restart_workload"], "allowed_environments": ["staging"], "max_risk": "medium"},
})

test_entitled_medium_restart_is_allowed_with_identity_obligation if {
	d := invocation.decision with input as base
	d.outcome == "ALLOW"
	d.effective_risk == "medium"
	"current_identity_revalidation" in d.obligations
}

test_critical_target_escalates_to_mandatory_review if {
	d := invocation.decision with input as object.union(base, {"resource": object.union(base.resource, {"criticality": "critical"})})
	d.outcome == "APPROVAL_REQUIRED"
	d.effective_risk == "high"
	"human_approval" in d.obligations
}

test_unentitled_principal_is_denied_not_offered_approval if {
	d := invocation.decision with input as object.union(base, {"principal": object.union(base.principal, {"roles": ["requester"]}), "resource": object.union(base.resource, {"criticality": "critical"})})
	d.outcome == "DENY"
	"ROLE_NOT_ENTITLED" in d.reason_codes
}

test_production_target_outside_entitlement_is_denied if {
	d := invocation.decision with input as object.union(base, {"resource": object.union(base.resource, {"environment": "production"})})
	d.outcome == "DENY"
}

test_agent_production_target_is_hard_prohibited if {
	d := invocation.decision with input as object.union(agent_input, {"resource": object.union(base.resource, {"environment": "production"})})
	d.outcome == "DENY"
	d.effective_risk == "prohibited"
}

test_agent_without_delegation_is_denied if {
	d := invocation.decision with input as object.union(agent_input, {"delegation": base.delegation})
	d.outcome == "DENY"
	"DELEGATION_MISSING_OR_INACTIVE" in d.reason_codes
}

test_agent_within_delegation_is_allowed if {
	d := invocation.decision with input as agent_input
	d.outcome == "ALLOW"
}

test_agent_delegation_risk_ceiling_blocks_high_risk if {
	d := invocation.decision with input as object.union(agent_input, {"resource": object.union(base.resource, {"criticality": "critical"})})
	d.outcome == "DENY"
	"DELEGATION_SCOPE_EXCEEDED" in d.reason_codes
}

test_schema_valid_but_policy_forbidden_argument_is_denied if {
	d := invocation.decision with input as object.union(base, {"arguments": {"workloadId": "staging-payments", "gracePeriodSeconds": 1}})
	d.outcome == "DENY"
	"RESTART_GRACE_BELOW_MINIMUM" in d.reason_codes
}

test_large_stock_adjustment_requires_review if {
	d := invocation.decision with input as object.union(base, {
		"principal": object.union(base.principal, {"roles": ["inventory-clerk"]}),
		"tool": object.union(base.tool, {"exposed_name": "inventory.adjust_stock"}),
		"resource": {"id": "SKU-1001", "kind": "inventory_item", "environment": "staging", "criticality": "standard"},
		"arguments": {"item": "SKU-1001", "delta": 250},
	})
	d.outcome == "APPROVAL_REQUIRED"
}

test_caller_cannot_lower_baseline_risk if {
	d := invocation.decision with input as object.union(base, {"arguments": {"workloadId": "staging-payments", "gracePeriodSeconds": 10, "risk": "low"}})
	d.effective_risk == "medium"
}

test_missing_principal_type_defaults_to_deny if {
	d := invocation.decision with input as json.remove(base, ["principal/principal_type"])
	d.outcome == "DENY"
	d.reason_codes == ["DEFAULT_DENY"]
}

test_reviewer_with_approver_role_is_eligible if {
	d := review.decision with input as {"contract_version": 1, "reviewer": {"subject": "bob", "roles": ["approver"]}, "requester": {"subject": "alice"}, "operation": {"exposed_name": "x", "risk": "high", "environment": "staging"}}
	d.eligible == true
}

test_self_review_is_never_eligible if {
	d := review.decision with input as {"contract_version": 1, "reviewer": {"subject": "alice", "roles": ["approver"]}, "requester": {"subject": "alice"}, "operation": {"exposed_name": "x", "risk": "high", "environment": "staging"}}
	d.eligible == false
}

test_reviewer_outside_environment_is_not_eligible if {
	d := review.decision with input as {"contract_version": 1, "reviewer": {"subject": "bob", "roles": ["approver"]}, "requester": {"subject": "alice"}, "operation": {"exposed_name": "x", "risk": "high", "environment": "production"}}
	d.eligible == false
}

test_delegation_cannot_exceed_own_entitlement if {
	d := delegation.decision with input as {"contract_version": 1, "principal": {"roles": ["requester"], "principal_type": "human"}, "requested": {"tools": ["operations.restart_workload"], "environments": ["staging"], "max_risk": "medium"}}
	d.permitted == false
}

test_delegation_within_entitlement_is_permitted if {
	d := delegation.decision with input as {"contract_version": 1, "principal": {"roles": ["operator"], "principal_type": "human"}, "requested": {"tools": ["operations.restart_workload"], "environments": ["staging"], "max_risk": "medium"}}
	d.permitted == true
}

test_discovery_for_agent_is_limited_to_delegation if {
	d := discovery.visible with input as {
		"contract_version": 1,
		"principal": agent_input.principal,
		"delegation": agent_input.delegation,
		"tools": [{"exposed_name": "operations.restart_workload"}, {"exposed_name": "operations.get_workload_status"}, {"exposed_name": "inventory.adjust_stock"}],
	}
	d.visible == ["operations.restart_workload"]
}
