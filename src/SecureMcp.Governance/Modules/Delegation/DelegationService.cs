// Governance-owned bounded delegation (ADR-06.03). A human explicitly grants an enrolled agent client a
// time-limited, purpose-bound scope (tools, environments, maximum risk). The grant is never broader than
// the human's own entitlement (checked by policy) and is re-validated on every use. Revocation goes
// through the security gate, so no authority can be admitted under a grant after its revocation commits.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Modules.Policy;
using SecureMcp.Governance.Persistence;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Governance.Modules.Delegation;

public sealed record CreateDelegationRequest(string ClientId, string Purpose, IReadOnlyList<string> Tools, IReadOnlyList<string> Environments, string MaxRisk, int DurationMinutes);

public sealed record DelegationView(Guid GrantId, string ClientId, string Purpose, IReadOnlyList<string> Tools, IReadOnlyList<string> Environments, string MaxRisk, string Status, DateTimeOffset IssuedAt, DateTimeOffset ExpiresAt);

public sealed class DelegationException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

public sealed class DelegationService(GovernanceDbContext db, SecurityGateService gate, GovernanceAudit audit, OpaPolicyClient opa, TimeProvider time)
{
    public const int MaxDurationMinutes = 30;
    private static readonly HashSet<string> Risks = ["low", "medium", "high"];

    public async Task<DelegationView> CreateAsync(VerifiedPrincipal human, CreateDelegationRequest request, CancellationToken ct)
    {
        if (request.DurationMinutes is < 1 or > MaxDurationMinutes || !Risks.Contains(request.MaxRisk) || request.Tools.Count is 0 or > 10
            || request.Environments.Count is 0 or > 5 || string.IsNullOrWhiteSpace(request.Purpose) || request.Purpose.Length > 120)
        {
            throw new DelegationException("INVALID_DELEGATION_REQUEST");
        }
        var client = await db.Clients.AsNoTracking().SingleOrDefaultAsync(c => c.ClientId == request.ClientId && c.Enabled, ct);
        if (client is null || client.Kind != "agent")
        {
            throw new DelegationException("CLIENT_NOT_ELIGIBLE_FOR_DELEGATION");
        }

        // Policy decides whether the human may delegate this scope: a grant can never exceed the
        // human's own coarse entitlements (V-06.03-03).
        var (status, result, _) = await opa.QueryAsync("securemcp/delegation/decision", new JsonObject
        {
            ["contract_version"] = 1,
            ["principal"] = new JsonObject { ["roles"] = new JsonArray(human.Roles.Select(r => (JsonNode)r!).ToArray()), ["principal_type"] = human.PrincipalType },
            ["requested"] = new JsonObject
            {
                ["tools"] = new JsonArray(request.Tools.Select(t => (JsonNode)t!).ToArray()),
                ["environments"] = new JsonArray(request.Environments.Select(e => (JsonNode)e!).ToArray()),
                ["max_risk"] = request.MaxRisk,
            },
        }, ct);
        if (status != PolicyStatus.Decided)
        {
            throw new DelegationException("POLICY_UNAVAILABLE");
        }
        if (result?["permitted"]?.GetValue<bool>() != true || result?["contract_version"]?.GetValue<int>() != 1)
        {
            throw new DelegationException("DELEGATION_EXCEEDS_ENTITLEMENT");
        }

        var now = time.GetUtcNow();
        var grant = new DelegationGrant
        {
            GrantId = Guid.NewGuid(),
            Issuer = human.Issuer,
            Subject = human.Subject,
            ClientId = request.ClientId,
            Purpose = request.Purpose,
            AllowedTools = new JsonArray(request.Tools.Distinct().Select(t => (JsonNode)t!).ToArray()),
            AllowedEnvironments = new JsonArray(request.Environments.Distinct().Select(e => (JsonNode)e!).ToArray()),
            MaxRisk = request.MaxRisk,
            Status = "active",
            IssuedAt = now,
            ExpiresAt = now.AddMinutes(request.DurationMinutes),
        };
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.Delegations.Add(grant);
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(new AuditEvent("delegation.created", "active", new JsonObject
        {
            ["grantId"] = grant.GrantId.ToString(), ["clientId"] = grant.ClientId, ["maxRisk"] = grant.MaxRisk,
            ["tools"] = grant.AllowedTools.DeepClone(), ["environments"] = grant.AllowedEnvironments.DeepClone(), ["expiresAt"] = grant.ExpiresAt.ToString("O"),
        }) { ActorType = "human", ActorRef = human.Subject }, ct);
        await tx.CommitAsync(ct);
        return ToView(grant);
    }

    // Finds the applicable active grant for this subject and agent client. The optional reference is
    // only a locator: it must belong to the same subject and client to be used (V-06.03-05).
    public async Task<DelegationGrant?> ResolveActiveAsync(string issuer, string subject, string clientId, string? reference, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var query = db.Delegations.AsNoTracking().Where(g => g.Issuer == issuer && g.Subject == subject && g.ClientId == clientId && g.Status == "active" && g.ExpiresAt > now);
        if (reference is not null)
        {
            if (!Guid.TryParse(reference, out var id))
            {
                return null;
            }
            query = query.Where(g => g.GrantId == id);
        }
        return await query.OrderByDescending(g => g.IssuedAt).FirstOrDefaultAsync(ct);
    }

    public async Task<bool> IsActiveAsync(Guid grantId, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        return await db.Delegations.AsNoTracking().AnyAsync(g => g.GrantId == grantId && g.Status == "active" && g.ExpiresAt > now, ct);
    }

    public async Task<IReadOnlyList<DelegationView>> ListAsync(VerifiedPrincipal human, CancellationToken ct) =>
        (await db.Delegations.AsNoTracking().Where(g => g.Issuer == human.Issuer && g.Subject == human.Subject).OrderByDescending(g => g.IssuedAt).Take(50).ToListAsync(ct))
        .Select(ToView).ToList();

    public async Task RevokeAsync(Guid grantId, VerifiedPrincipal actor, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var generation = await gate.LockAndAdvanceAsync(advance: true, "delegation.revoke", ct);
        var grant = await db.Delegations.SingleOrDefaultAsync(g => g.GrantId == grantId, ct);
        // Only the delegating human may revoke; unknown and foreign grants look identical.
        if (grant is null || grant.Issuer != actor.Issuer || grant.Subject != actor.Subject)
        {
            throw new DelegationException("NOT_FOUND");
        }
        if (grant.Status != "active")
        {
            await tx.RollbackAsync(ct);
            return;
        }
        grant.Status = "revoked";
        grant.RevokedAt = time.GetUtcNow();
        grant.RevokedBy = actor.Subject;
        grant.Version++;
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(new AuditEvent("delegation.revoked", "revoked", new JsonObject
        {
            ["grantId"] = grantId.ToString(), ["securityGeneration"] = generation,
        }) { ActorType = "human", ActorRef = actor.Subject }, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<int> ExpireDueAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        return await db.Delegations.Where(g => g.Status == "active" && g.ExpiresAt <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(g => g.Status, "expired").SetProperty(g => g.Version, g => g.Version + 1), ct);
    }

    private static DelegationView ToView(DelegationGrant g) => new(g.GrantId, g.ClientId, g.Purpose,
        g.AllowedTools.Select(n => n!.GetValue<string>()).ToList(), g.AllowedEnvironments.Select(n => n!.GetValue<string>()).ToList(),
        g.MaxRisk, g.Status, g.IssuedAt, g.ExpiresAt);
}
