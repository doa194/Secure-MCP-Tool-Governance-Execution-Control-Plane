# Delegation scope check (ADR-06.03 #2-#3): a human may delegate to an agent only tool/environment pairs
# they are themselves entitled to, with a bounded maximum risk.
package securemcp.delegation

import data.securemcp.common
import rego.v1

default decision := {"contract_version": 1, "permitted": false}

decision := {"contract_version": 1, "permitted": true} if {
	input.contract_version == 1
	input.principal.principal_type == "human"
	common.valid_risk(input.requested.max_risk)
	count(input.requested.tools) > 0
	count(input.requested.environments) > 0
	every tool in input.requested.tools {
		every environment in input.requested.environments {
			common.role_grants(input.principal.roles, tool, environment)
		}
	}
}
