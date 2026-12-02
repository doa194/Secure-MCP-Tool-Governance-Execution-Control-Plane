// Context-aware governed discovery (ADR-04.03 #8, ADR-07.04 #12). Lists only trusted, enabled, enrolled
// capabilities that policy says THIS principal/client/delegation may see. Discovery is computed per
// request (no cross-principal cache) and never grants invocation authority: every call is re-governed.
using System.Text.Json.Nodes;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Modules.Delegation;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Modules.Operations;
using SecureMcp.Governance.Modules.Policy;
using SecureMcp.Governance.Modules.Registry;
using SecureMcp.Governance.Modules.Resources;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Governance.Modules.Discovery;

public enum DiscoveryStatus
{
    Ok,
    ClientNotEnrolled,
    Unavailable,
}

public sealed class DiscoveryService(RegistryService registry, DelegationService delegations, OpaPolicyClient opa, SecurityGateService gate, PlatformResources resources)
{
    public async Task<(DiscoveryStatus Status, DiscoveryResponse? Response)> DiscoverAsync(VerifiedPrincipal subject, DiscoveryRequest request, CancellationToken ct)
    {
        var client = await registry.GetClientAsync(request.Context.ClientId, ct);
        if (client is null)
        {
            return (DiscoveryStatus.ClientNotEnrolled, null);
        }
        var grant = client.Kind == "agent" ? await delegations.ResolveActiveAsync(subject.Issuer, subject.Subject, client.ClientId, request.Context.DelegationReference, ct) : null;
        var candidates = await registry.ListEligibleAsync(ct);
        var principal = new PolicyPrincipal(subject.Issuer, subject.Subject, subject.PrincipalType, subject.Roles, client.ClientId, client.Kind);

        var (status, result, revision) = await opa.QueryAsync("securemcp/discovery/visible", new JsonObject
        {
            ["contract_version"] = 1,
            ["principal"] = PolicyInputBuilder.Principal(principal),
            ["delegation"] = PolicyInputBuilder.Delegation(grant),
            ["tools"] = new JsonArray(candidates.Select(c => (JsonNode)PolicyInputBuilder.Tool(c)).ToArray()),
        }, ct);
        var snapshot = await gate.GetAsync(ct);
        if (status != PolicyStatus.Decided || !snapshot.IsOpen || revision != snapshot.RequiredPolicyRevision || result?["contract_version"]?.GetValue<int>() != 1)
        {
            // Without a current policy decision nothing is listed (deny by default).
            return (DiscoveryStatus.Unavailable, null);
        }
        var visible = (result!["visible"] as JsonArray)?.Select(n => n?.GetValue<string>()).Where(n => n is not null).ToHashSet(StringComparer.Ordinal) ?? [];
        var tools = candidates.Where(c => visible.Contains(c.Tool.ExposedName)).Select(RegistryService.ToExposed).ToList();
        if (subject.IsHuman)
        {
            tools.AddRange(PlatformTools.Definitions);
        }
        var docs = resources.ListFor(subject);
        return (DiscoveryStatus.Ok, new DiscoveryResponse(tools, docs, revision!));
    }
}
