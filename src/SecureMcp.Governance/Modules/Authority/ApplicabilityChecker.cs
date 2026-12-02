// Re-checks that a governed invocation is STILL applicable right now (ADR-07.05 #12, ADR-08.02 #11).
// Called while the security gate is locked during authority issuance, consumption and dispatch commitment,
// so a revocation, disablement, quarantine, expiry or cancellation that committed earlier always wins.
// Historical approvals or earlier eligibility never compensate for a current restriction.
using Microsoft.EntityFrameworkCore;
using SecureMcp.Governance.Modules.Registry;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Modules.Authority;

public sealed class ApplicabilityChecker(GovernanceDbContext db, TimeProvider time)
{
    // Returns null when applicable, otherwise a stable reason code.
    public async Task<string?> CheckAsync(Invocation invocation, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        if (invocation.CancellationRequested)
        {
            return "CANCELLED";
        }
        if (invocation.DelegationId is { } grantId)
        {
            var active = await db.Delegations.AsNoTracking().AnyAsync(g => g.GrantId == grantId && g.Status == "active" && g.ExpiresAt > now, ct);
            if (!active)
            {
                return "DELEGATION_NOT_ACTIVE";
            }
        }
        var tool = await db.Tools.AsNoTracking().SingleOrDefaultAsync(t => t.ToolId == invocation.ToolId, ct);
        var server = tool is null ? null : await db.Servers.AsNoTracking().SingleOrDefaultAsync(s => s.ServerId == tool.ServerId, ct);
        var revision = tool?.ActiveRevision is { } rev
            ? await db.ToolRevisions.AsNoTracking().SingleOrDefaultAsync(r => r.ToolId == tool.ToolId && r.Revision == rev, ct)
            : null;
        if (tool is null || server is null || !RegistryService.IsEligible(tool, revision, server))
        {
            return "CAPABILITY_NOT_AVAILABLE";
        }
        if (revision!.Revision != invocation.ContractRevision)
        {
            // The approved contract changed after the intent was bound; the old intent cannot proceed.
            return "CONTRACT_REVISION_CHANGED";
        }
        var approval = await db.Approvals.AsNoTracking().SingleOrDefaultAsync(a => a.InvocationId == invocation.InvocationId, ct);
        if (approval is not null)
        {
            if (approval.State != "approved")
            {
                return "APPROVAL_NOT_VALID";
            }
            if (approval.UsableUntil is null || approval.UsableUntil <= now)
            {
                return "APPROVAL_EXPIRED";
            }
            if (approval.IntentDigest != invocation.IntentDigest)
            {
                return "APPROVAL_INTENT_MISMATCH";
            }
        }
        return null;
    }
}
