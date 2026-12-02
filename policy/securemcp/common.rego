# Shared helpers for the Secure MCP policies.
# The static role/permission data lives in config/data.json (versioned with the bundle); dynamic state such
# as delegation grants and tool trust arrives in the typed input built by the application from authoritative
# records. Nothing here trusts caller-supplied labels.
package securemcp.common

import rego.v1

cfg := data.securemcp.config

risk_rank := {"low": 1, "medium": 2, "high": 3}

valid_risk(r) if risk_rank[r]

# A role grants a tool for an environment when both appear in its static entitlement.
role_grants(roles, tool, environment) if {
	some r in roles
	grant := cfg.roles[r]
	tool in grant.tools
	environment in grant.environments
}

# Discovery has no target yet: any role that grants the tool in some environment makes it visible.
role_grants_tool(roles, tool) if {
	some r in roles
	tool in cfg.roles[r].tools
}
