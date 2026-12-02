# Discovery, reviewer eligibility, delegation scope and readiness documents.
package securemcp.discovery

import data.securemcp.common
import rego.v1

# Contextual discovery: a tool is listed when a role grants it and, for agent clients, an active delegation
# covers it. Listing is never invocation permission (every call is evaluated again with its target).
visible := {"contract_version": 1, "visible": sort([t.exposed_name | some t in input.tools; tool_visible(t)])} if {
	input.contract_version == 1
	input.principal.principal_type == "human"
}

tool_visible(t) if {
	common.role_grants_tool(input.principal.roles, t.exposed_name)
	input.principal.client_kind == "direct"
}

tool_visible(t) if {
	common.role_grants_tool(input.principal.roles, t.exposed_name)
	input.principal.client_kind == "agent"
	input.delegation.active == true
	t.exposed_name in input.delegation.allowed_tools
}
