// Builds the typed OPA input (contract version 1) from TRUSTED sources only: the validated principal,
// the authoritative delegation grant, the registry's approved capability, the resolved resource record
// and the already schema-validated arguments. Caller-supplied labels (for example an "environment"
// argument) are never used as resource attributes.
using System.Text.Json.Nodes;
using SecureMcp.Governance.Modules.Registry;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Modules.Policy;

public sealed record PolicyPrincipal(string Issuer, string Subject, string PrincipalType, IReadOnlySet<string> Roles, string ClientId, string ClientKind);

public static class PolicyInputBuilder
{
    public static JsonObject Principal(PolicyPrincipal p) => new()
    {
        ["issuer"] = p.Issuer,
        ["subject"] = p.Subject,
        ["principal_type"] = p.PrincipalType,
        ["roles"] = new JsonArray(p.Roles.OrderBy(r => r, StringComparer.Ordinal).Select(r => (JsonNode)r!).ToArray()),
        ["client_id"] = p.ClientId,
        ["client_kind"] = p.ClientKind,
    };

    public static JsonObject Delegation(DelegationGrant? grant) => grant is null
        ? new JsonObject { ["present"] = false, ["active"] = false, ["allowed_tools"] = new JsonArray(), ["allowed_environments"] = new JsonArray(), ["max_risk"] = "none" }
        : new JsonObject
        {
            ["present"] = true,
            ["active"] = grant.Status == "active",
            ["allowed_tools"] = grant.AllowedTools.DeepClone(),
            ["allowed_environments"] = grant.AllowedEnvironments.DeepClone(),
            ["max_risk"] = grant.MaxRisk,
        };

    public static JsonObject Tool(ResolvedCapability c) => new()
    {
        ["tool_id"] = c.Tool.ToolId,
        ["exposed_name"] = c.Tool.ExposedName,
        ["baseline_risk"] = c.Revision.BaselineRisk,
        ["effect_class"] = c.Revision.EffectClass,
        ["contract_revision"] = c.Revision.Revision,
    };

    public static JsonObject Resource(ProtectedResource r) => new()
    {
        ["id"] = r.ResourceId,
        ["kind"] = r.ResourceKind,
        ["environment"] = r.Environment,
        ["criticality"] = r.Criticality,
    };

    public static JsonObject Invocation(string purpose, PolicyPrincipal principal, DelegationGrant? grant, ResolvedCapability capability, ProtectedResource resource, JsonObject arguments) => new()
    {
        ["contract_version"] = 1,
        ["purpose"] = purpose,
        ["principal"] = Principal(principal),
        ["delegation"] = Delegation(grant),
        ["tool"] = Tool(capability),
        ["resource"] = Resource(resource),
        ["arguments"] = arguments.DeepClone(),
    };
}
