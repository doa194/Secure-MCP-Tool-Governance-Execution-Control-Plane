# Invocation decision (ADR-07.01, 07.05). Evaluated by Governance at invocation and again before deferred
# dispatch, and independently by the Broker before every protected dispatch.
# Result contract v1: {contract_version, outcome: ALLOW|DENY|APPROVAL_REQUIRED, effective_risk, reason_codes, obligations}.
# Composition is restrictive: prohibitions first, then permission (role AND delegation AND argument bounds),
# then mandatory human review for High risk. Missing or malformed input falls through to the default DENY.
package securemcp.invocation

import data.securemcp.common
import rego.v1

default decision := {
	"contract_version": 1,
	"outcome": "DENY",
	"effective_risk": "low",
	"reason_codes": ["DEFAULT_DENY"],
	"obligations": [],
}

cfg := common.cfg

valid_input if {
	input.contract_version == 1
	input.principal.principal_type == "human"
	is_string(input.principal.subject)
	input.principal.client_kind in {"agent", "direct"}
	is_string(input.tool.exposed_name)
	common.valid_risk(input.tool.baseline_risk)
	is_string(input.resource.environment)
	is_string(input.resource.criticality)
	is_array(input.principal.roles)
}

# ---- Hard prohibitions (cannot be approved into eligibility) ----
prohibitions contains "AGENT_TARGETS_PROHIBITED_ENVIRONMENT" if {
	input.principal.client_kind == "agent"
	input.resource.environment in cfg.prohibited.agent_environments
}

# ---- Risk: monotonic escalation over the approved baseline ----
escalated contains "high" if input.resource.criticality == "critical"

escalated contains "high" if {
	input.tool.exposed_name == "inventory.adjust_stock"
	abs(object.get(input.arguments, "delta", 0)) > cfg.constraints.adjust_stock_high_risk_threshold
}

candidate_risks := escalated | {input.tool.baseline_risk}

effective_risk := r if {
	some r in candidate_risks
	every other in candidate_risks {
		common.risk_rank[r] >= common.risk_rank[other]
	}
}

# ---- Permission components ----
role_permits if common.role_grants(input.principal.roles, input.tool.exposed_name, input.resource.environment)

delegation_permits if input.principal.client_kind == "direct"

delegation_permits if {
	input.principal.client_kind == "agent"
	input.delegation.present == true
	input.delegation.active == true
	input.tool.exposed_name in input.delegation.allowed_tools
	input.resource.environment in input.delegation.allowed_environments
	common.risk_rank[effective_risk] <= common.risk_rank[input.delegation.max_risk]
}

argument_violations contains "RESTART_GRACE_BELOW_MINIMUM" if {
	input.tool.exposed_name == "operations.restart_workload"
	input.purpose != "preview"
	object.get(input.arguments, "gracePeriodSeconds", 0) < cfg.constraints.restart_min_grace_seconds
}

denial_reasons contains "ROLE_NOT_ENTITLED" if not role_permits

denial_reasons contains "DELEGATION_MISSING_OR_INACTIVE" if {
	input.principal.client_kind == "agent"
	not input.delegation.active == true
}

denial_reasons contains "DELEGATION_SCOPE_EXCEEDED" if {
	input.principal.client_kind == "agent"
	input.delegation.active == true
	not delegation_permits
}

denial_reasons contains v if some v in argument_violations

permitted if {
	role_permits
	delegation_permits
	count(argument_violations) == 0
}

# Medium-risk mutations require an authoritative current identity check before authority is issued.
allow_obligations := ["current_identity_revalidation"] if effective_risk == "medium"

allow_obligations := [] if effective_risk == "low"

decision := {
	"contract_version": 1,
	"outcome": "DENY",
	"effective_risk": "prohibited",
	"reason_codes": sort([p | some p in prohibitions]),
	"obligations": [],
} if {
	valid_input
	count(prohibitions) > 0
}

decision := {
	"contract_version": 1,
	"outcome": "APPROVAL_REQUIRED",
	"effective_risk": "high",
	"reason_codes": ["PERMISSION_SATISFIED", "HIGH_RISK_REQUIRES_HUMAN_REVIEW"],
	"obligations": ["human_approval", "current_identity_revalidation"],
} if {
	valid_input
	count(prohibitions) == 0
	permitted
	effective_risk == "high"
}

decision := {
	"contract_version": 1,
	"outcome": "ALLOW",
	"effective_risk": effective_risk,
	"reason_codes": ["PERMISSION_SATISFIED"],
	"obligations": allow_obligations,
} if {
	valid_input
	count(prohibitions) == 0
	permitted
	effective_risk != "high"
}

decision := {
	"contract_version": 1,
	"outcome": "DENY",
	"effective_risk": effective_risk,
	"reason_codes": sort([r | some r in denial_reasons]),
	"obligations": [],
} if {
	valid_input
	count(prohibitions) == 0
	not permitted
}
