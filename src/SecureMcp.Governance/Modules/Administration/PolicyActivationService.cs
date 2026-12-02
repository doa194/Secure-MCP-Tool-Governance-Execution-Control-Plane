// Controlled policy activation (ADR-07.03 #7-#9, ADR-10.03 §3). The operator registers an immutable
// bundle release, closes the security gate (blocking new admissions), loads the bundle into OPA, and
// then asks Governance to verify the revision OPA ACTUALLY reports in its decision provenance. Only a
// verified match reopens the gate with that revision required; a mismatch keeps protected progression
// blocked. Rollback is just another explicit activation.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Modules.Policy;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Modules.Administration;

public sealed record RegisterReleaseRequest(string Revision, string ArtifactDigest, string SourceReference);

public sealed record ActivationResult(string Outcome, string? ObservedRevision, string GateState);

public sealed class PolicyActivationService(GovernanceDbContext db, SecurityGateService gate, OpaPolicyClient opa, GovernanceAudit audit, TimeProvider time)
{
    public async Task RegisterReleaseAsync(RegisterReleaseRequest request, string actor, CancellationToken ct)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(request.Revision, "^[A-Za-z0-9._-]{1,64}$") || !request.ArtifactDigest.StartsWith("sha256:", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("INVALID_RELEASE");
        }
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var existing = await db.PolicyReleases.SingleOrDefaultAsync(r => r.Revision == request.Revision, ct);
        if (existing is not null)
        {
            // Releases are immutable: re-registering the same revision with different content is refused.
            if (existing.ArtifactDigest != request.ArtifactDigest)
            {
                throw new InvalidOperationException("RELEASE_CONTENT_CONFLICT");
            }
            return;
        }
        db.PolicyReleases.Add(new PolicyRelease { Revision = request.Revision, ArtifactDigest = request.ArtifactDigest, SourceReference = request.SourceReference, CreatedAt = time.GetUtcNow() });
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(new AuditEvent("policy.release.registered", "registered", new JsonObject { ["artifactDigest"] = request.ArtifactDigest })
        {
            PolicyRevision = request.Revision, ActorType = "human", ActorRef = actor,
        }, ct);
        await tx.CommitAsync(ct);
    }

    public async Task CloseGateAsync(string actor, string reason, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await gate.SetStateAsync("closed", null, "maintenance:" + reason, ct);
        await audit.AppendAsync(new AuditEvent("policy.gate.closed", "closed", new JsonObject { ["reason"] = reason }) { ActorType = "human", ActorRef = actor }, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<ActivationResult> ActivateAsync(string revision, string actor, CancellationToken ct)
    {
        var release = await db.PolicyReleases.AsNoTracking().SingleOrDefaultAsync(r => r.Revision == revision, ct)
            ?? throw new InvalidOperationException("RELEASE_NOT_REGISTERED");
        // Probe OPA outside any transaction; the provenance tells us which bundle revision is really loaded.
        var (status, _, observed) = await opa.QueryAsync("securemcp/meta/ready", new JsonObject { ["contract_version"] = 1 }, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        string outcome;
        if (status == PolicyStatus.Decided && observed == release.Revision)
        {
            await gate.SetStateAsync("open", release.Revision, "policy.activate", ct);
            outcome = "activated";
        }
        else
        {
            await gate.SetStateAsync("closed", null, "policy.verification_failed", ct);
            outcome = "verification_failed";
        }
        db.PolicyActivations.Add(new PolicyActivation { ActivationId = Guid.NewGuid(), Revision = revision, Action = outcome, Actor = actor, ObservedRevision = observed, At = time.GetUtcNow() });
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(new AuditEvent(outcome == "activated" ? "policy.release.activated" : "policy.release.verification_failed", outcome, new JsonObject
        {
            ["observedRevision"] = observed, ["artifactDigest"] = release.ArtifactDigest,
        }) { PolicyRevision = revision, ActorType = "human", ActorRef = actor }, ct);
        await tx.CommitAsync(ct);
        return new ActivationResult(outcome, observed, outcome == "activated" ? "open" : "closed");
    }
}
