// Authoritative capability registry (ADR-07.04). Normal exposure and invocation require ALL of:
// enrolled server, trusted active revision, enabled tool and current contract applicability.
// Every trust or enablement change goes through the security gate so it is ordered against
// authority admission, and every change is written to the audit stream in the same transaction.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Modules.Registry;

public sealed record ResolvedCapability(RegisteredTool Tool, ToolRevision Revision, RegisteredServer Server);

public enum CapabilityStatus
{
    Available,
    Unknown,
    NotAvailable,
}

public sealed class RegistryService(GovernanceDbContext db, SecurityGateService gate, GovernanceAudit audit, TimeProvider time)
{
    public async Task<(CapabilityStatus Status, ResolvedCapability? Capability)> ResolveAsync(string exposedName, CancellationToken ct)
    {
        var tool = await db.Tools.AsNoTracking().SingleOrDefaultAsync(t => t.ExposedName == exposedName, ct);
        if (tool is null)
        {
            return (CapabilityStatus.Unknown, null);
        }
        var server = await db.Servers.AsNoTracking().SingleAsync(s => s.ServerId == tool.ServerId, ct);
        var revision = tool.ActiveRevision is { } rev
            ? await db.ToolRevisions.AsNoTracking().SingleOrDefaultAsync(r => r.ToolId == tool.ToolId && r.Revision == rev, ct)
            : null;
        if (!IsEligible(tool, revision, server))
        {
            // Disabled, quarantined, retired or unenrolled capabilities look the same to callers.
            return (CapabilityStatus.NotAvailable, null);
        }
        return (CapabilityStatus.Available, new ResolvedCapability(tool, revision!, server));
    }

    public static bool IsEligible(RegisteredTool tool, ToolRevision? revision, RegisteredServer server) =>
        tool.Enabled && revision is { TrustState: "trusted" } && server.EnrollmentState == "enrolled";

    public async Task<IReadOnlyList<ResolvedCapability>> ListEligibleAsync(CancellationToken ct)
    {
        var rows = await (from t in db.Tools.AsNoTracking()
                          join s in db.Servers.AsNoTracking() on t.ServerId equals s.ServerId
                          join r in db.ToolRevisions.AsNoTracking() on new { t.ToolId, Revision = t.ActiveRevision ?? -1 } equals new { r.ToolId, r.Revision }
                          select new { t, s, r }).ToListAsync(ct);
        return rows.Where(x => IsEligible(x.t, x.r, x.s)).Select(x => new ResolvedCapability(x.t, x.r, x.s)).OrderBy(x => x.Tool.ExposedName, StringComparer.Ordinal).ToList();
    }

    public Task<ProtectedResource?> GetResourceAsync(string resourceId, string kind, CancellationToken ct) =>
        db.Resources.AsNoTracking().SingleOrDefaultAsync(r => r.ResourceId == resourceId && r.ResourceKind == kind && r.Active, ct);

    public async Task<IReadOnlyList<ProtectedResource>> ListResourcesAsync(string kind, CancellationToken ct) =>
        await db.Resources.AsNoTracking().Where(r => r.ResourceKind == kind && r.Active).OrderBy(r => r.ResourceId).ToListAsync(ct);

    public Task<RegisteredClient?> GetClientAsync(string clientId, CancellationToken ct) =>
        db.Clients.AsNoTracking().SingleOrDefaultAsync(c => c.ClientId == clientId && c.Enabled, ct);

    public static ExposedTool ToExposed(ResolvedCapability c)
    {
        using var schema = System.Text.Json.JsonDocument.Parse(c.Revision.InputSchema.ToJsonString());
        System.Text.Json.JsonElement? output = null;
        if (c.Revision.OutputSchema is not null)
        {
            using var o = System.Text.Json.JsonDocument.Parse(c.Revision.OutputSchema.ToJsonString());
            output = o.RootElement.Clone();
        }
        return new ExposedTool(c.Tool.ExposedName, c.Revision.Title, c.Revision.Description, schema.RootElement.Clone(), output,
            c.Revision.EffectClass == "read", c.Revision.SupportsDeferred, c.Revision.Revision);
    }

    // ---- Authorized administration (actor already authorized by the management endpoint) ----

    public async Task<string> SetEnabledAsync(string toolId, bool enabled, string actor, string? reason, CancellationToken ct)
    {
        return await TransitionAsync(toolId, actor, reason, enabled ? "enable" : "disable", async (tool, revision) =>
        {
            if (tool.Enabled == enabled)
            {
                return ("unchanged", tool.Enabled ? "enabled" : "disabled", tool.Enabled ? "enabled" : "disabled");
            }
            var from = tool.Enabled ? "enabled" : "disabled";
            tool.Enabled = enabled;
            tool.UpdatedAt = time.GetUtcNow();
            tool.Version++;
            await Task.CompletedTask;
            return ("changed", from, enabled ? "enabled" : "disabled");
        }, restrictive: !enabled, ct);
    }

    public async Task<string> SetTrustAsync(string toolId, int revisionNumber, string action, string actor, string? reason, CancellationToken ct)
    {
        return await TransitionAsync(toolId, actor, reason, action, async (tool, _) =>
        {
            var revision = await db.ToolRevisions.SingleOrDefaultAsync(r => r.ToolId == toolId && r.Revision == revisionNumber, ct)
                ?? throw new RegistryException("REVISION_NOT_FOUND");
            var from = revision.TrustState;
            var to = (action, from) switch
            {
                ("approve", "candidate") => "trusted",
                ("reject", "candidate") => "rejected",
                ("quarantine", "trusted") => "quarantined",
                ("restore", "quarantined") => "trusted",
                ("retire", _) when from != "retired" => "retired",
                _ => throw new RegistryException("ILLEGAL_TRUST_TRANSITION"),
            };
            if (to == "trusted" && revision.ExpectedUpstreamDigest is null)
            {
                // Trust can only be granted after the Broker has observed the actual upstream definition.
                throw new RegistryException("UPSTREAM_NOT_OBSERVED");
            }
            revision.TrustState = to;
            if (to == "trusted")
            {
                revision.ApprovedBy = actor;
                revision.ApprovedAt = time.GetUtcNow();
                tool.ActiveRevision = revision.Revision;
            }
            tool.UpdatedAt = time.GetUtcNow();
            tool.Version++;
            return ("changed", from, to);
        }, restrictive: action is "quarantine" or "retire" or "reject", ct);
    }

    private async Task<string> TransitionAsync(string toolId, string actor, string? reason, string action,
        Func<RegisteredTool, ToolRevision?, Task<(string Result, string From, string To)>> apply, bool restrictive, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Restrictive changes take the security gate so they are ordered against authority admission:
        // once committed, no later admission can rely on the previous (more permissive) state.
        var generation = await gate.LockAndAdvanceAsync(restrictive, $"registry.{action}", ct);
        var tool = await db.Tools.SingleOrDefaultAsync(t => t.ToolId == toolId, ct) ?? throw new RegistryException("TOOL_NOT_FOUND");
        var (result, from, to) = await apply(tool, null);
        if (result == "changed")
        {
            db.TrustTransitions.Add(new TrustTransition
            {
                TransitionId = Guid.NewGuid(), ToolId = toolId, Action = action, FromState = from, ToState = to,
                Actor = actor, Reason = reason, At = time.GetUtcNow(),
            });
            await db.SaveChangesAsync(ct);
            await audit.AppendAsync(new AuditEvent("registry.capability." + action, "changed", new JsonObject
            {
                ["toolId"] = toolId, ["from"] = from, ["to"] = to, ["securityGeneration"] = generation,
            }) { ActorType = "human", ActorRef = actor }, ct);
        }
        await tx.CommitAsync(ct);
        return result;
    }
}

public sealed class RegistryException(string code) : Exception(code)
{
    public string Code { get; } = code;
}
