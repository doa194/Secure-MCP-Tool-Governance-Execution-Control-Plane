# Reviewer eligibility (ADR-07.05 #9, ADR-08.01). Uses the reviewer's CURRENT roles (read from Keycloak by
# Governance). Self-review is refused here as well as in application code (defense in depth).
package securemcp.review

import data.securemcp.common
import rego.v1

default decision := {"contract_version": 1, "eligible": false, "reason_codes": ["REVIEWER_NOT_ELIGIBLE"]}

decision := {"contract_version": 1, "eligible": true, "reason_codes": ["REVIEWER_ENTITLED"]} if {
	input.contract_version == 1
	"approver" in input.reviewer.roles
	is_string(input.reviewer.subject)
	input.reviewer.subject != input.requester.subject
	input.operation.environment in common.cfg.reviewers.environments
	common.valid_risk(input.operation.risk)
	common.risk_rank[input.operation.risk] <= common.risk_rank[common.cfg.reviewers.max_risk]
}
