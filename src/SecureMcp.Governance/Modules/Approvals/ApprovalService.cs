// Durable human-review state machine (ADR-08.01). One independently authenticated, currently eligible
// human reviewer per request; self-approval is rejected by comparing issuer+subject (not usernames or
// roles); the reviewer's eligibility for the operation's environment and risk is decided by policy using
// CURRENT Keycloak role data. Transitions are conditional updates, so concurrent approve/reject calls can
// never both win. An approval only satisfies the review obligation: authority is issued separately after
// fresh revalidation, and expiry (review deadline and post-approval usability) uses trusted time.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Contracts.Intent;
using SecureMcp.Governance.Modules.Identity;
using SecureMcp.Governance.Modules.Policy;
using SecureMcp.Governance.Persistence;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Governance.Modules.Approvals;

public sealed class ApprovalOptions
{
    public const string SectionName = "Approval";
    public int ReviewDeadlineMinutes { get; init; } = 15;
    public int UsableMinutes { get; init; } = 5;
}

public sealed record ApprovalView(
    Guid ApprovalId,
    Guid InvocationId,
    string State,
    string Operation,
    string Target,
    string TargetEnvironment,
    string TargetCriticality,
    JsonObject Arguments,
    string EffectiveRisk,
    int ContractRevision,
    string IntentDigest,
    string RequesterSubject,
    string RequesterClient,
    DateTimeOffset ReviewDeadline,
    DateTimeOffset? UsableUntil);

public sealed class ApprovalException(string code) : Exception(code)
{
    public string Code { get; } = code;
}

public sealed class ApprovalService(
    GovernanceDbContext db,
    GovernanceAudit audit,
    OpaPolicyClient opa,
    CurrentIdentityClient identity,
    ApprovalOptions options,
    TimeProvider time)
{
    public ApprovalRequest CreatePending(Invocation invocation, Guid decisionId)
    {
        var now = time.GetUtcNow();
        var approval = new ApprovalRequest
        {
            ApprovalId = Guid.NewGuid(),
            InvocationId = invocation.InvocationId,
            IntentDigest = invocation.IntentDigest,
            DecisionId = decisionId,
            State = "pending",
            RequesterIssuer = invocation.InitiatorIssuer,
            RequesterSubject = invocation.InitiatorSubject,
            EffectiveRisk = invocation.EffectiveRisk,
            ReviewDeadline = now.AddMinutes(options.ReviewDeadlineMinutes),
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.Approvals.Add(approval);
        return approval;
    }

    public async Task<IReadOnlyList<ApprovalView>> ListPendingAsync(VerifiedPrincipal reviewer, CancellationToken ct)
    {
        var current = await RequireCurrentReviewerAsync(reviewer, ct);
        var now = time.GetUtcNow();
        var pending = await db.Approvals.AsNoTracking().Where(a => a.State == "pending" && a.ReviewDeadline > now).OrderBy(a => a.CreatedAt).Take(50).ToListAsync(ct);
        var result = new List<ApprovalView>();
        foreach (var approval in pending)
        {
            var invocation = await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == approval.InvocationId, ct);
            if (await IsEligibleAsync(reviewer, current, approval, invocation, ct) is null)
            {
                result.Add(ToView(approval, invocation));
            }
        }
        return result;
    }

    public async Task<ApprovalView> GetAsync(Guid approvalId, VerifiedPrincipal reviewer, CancellationToken ct)
    {
        var current = await RequireCurrentReviewerAsync(reviewer, ct);
        var approval = await db.Approvals.AsNoTracking().SingleOrDefaultAsync(a => a.ApprovalId == approvalId, ct) ?? throw new ApprovalException("NOT_FOUND");
        var invocation = await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == approval.InvocationId, ct);
        // Ineligible reviewers learn nothing about the request (V-08.01-11).
        if (await IsEligibleAsync(reviewer, current, approval, invocation, ct) is not null)
        {
            throw new ApprovalException("NOT_FOUND");
        }
        return ToView(approval, invocation);
    }

    public async Task<ApprovalView> DecideAsync(Guid approvalId, VerifiedPrincipal reviewer, bool approve, string? reason, CancellationToken ct)
    {
        var current = await RequireCurrentReviewerAsync(reviewer, ct);
        var approval = await db.Approvals.AsNoTracking().SingleOrDefaultAsync(a => a.ApprovalId == approvalId, ct) ?? throw new ApprovalException("NOT_FOUND");
        var invocation = await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == approval.InvocationId, ct);
        if (await IsEligibleAsync(reviewer, current, approval, invocation, ct) is { } ineligible)
        {
            await audit.AppendStandaloneAsync(new AuditEvent("approval.review.rejected", "denied", new JsonObject())
            {
                ReasonCode = ineligible, ApprovalId = approvalId, InvocationId = approval.InvocationId, ActorType = "human", ActorRef = reviewer.Subject,
            }, ct);
            throw new ApprovalException(ineligible == "SELF_APPROVAL" ? "SELF_APPROVAL_FORBIDDEN" : "NOT_FOUND");
        }

        var now = time.GetUtcNow();
        var newState = approve ? "approved" : "rejected";
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Conditional transition: only a still-pending, non-expired review can be resolved, exactly once.
        var updated = await db.Approvals
            .Where(a => a.ApprovalId == approvalId && a.State == "pending" && a.ReviewDeadline > now && a.Version == approval.Version)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.State, newState)
                .SetProperty(a => a.UsableUntil, approve ? now.AddMinutes(options.UsableMinutes) : null)
                .SetProperty(a => a.UpdatedAt, now)
                .SetProperty(a => a.Version, a => a.Version + 1), ct);
        if (updated != 1)
        {
            await tx.RollbackAsync(ct);
            throw new ApprovalException("REVIEW_NOT_PENDING");
        }
        db.ApprovalDecisions.Add(new ApprovalDecision
        {
            DecisionRecordId = Guid.NewGuid(),
            ApprovalId = approvalId,
            ReviewerIssuer = reviewer.Issuer,
            ReviewerSubject = reviewer.Subject,
            Decision = approve ? "approve" : "reject",
            ReviewedDigest = approval.IntentDigest,
            Reason = reason is { Length: > 200 } ? reason[..200] : reason,
            EligibilityDecisionId = Guid.NewGuid(),
            DecidedAt = now,
        });
        if (!approve)
        {
            await db.Invocations.Where(i => i.InvocationId == approval.InvocationId && i.State == "pending_approval")
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.State, "rejected").SetProperty(i => i.Outcome, "rejected")
                    .SetProperty(i => i.StatusMessage, "Human review rejected the request; nothing was executed.")
                    .SetProperty(i => i.Effect, "not_dispatched").SetProperty(i => i.UpdatedAt, now).SetProperty(i => i.Version, i => i.Version + 1), ct);
        }
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(new AuditEvent(approve ? "approval.granted" : "approval.rejected", newState, new JsonObject { ["risk"] = approval.EffectiveRisk })
        {
            ApprovalId = approvalId, InvocationId = approval.InvocationId, IntentDigest = approval.IntentDigest, ActorType = "human", ActorRef = reviewer.Subject,
        }, ct);
        await tx.CommitAsync(ct);
        var refreshed = await db.Approvals.AsNoTracking().SingleAsync(a => a.ApprovalId == approvalId, ct);
        return ToView(refreshed, invocation);
    }

    // Marks overdue pending reviews and stale approvals as expired (the admission path also checks time,
    // so a delayed run of this worker can never make an expired review usable).
    public async Task<int> ExpireDueAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var expiredPending = await db.Approvals.Where(a => a.State == "pending" && a.ReviewDeadline <= now).Select(a => a.InvocationId).ToListAsync(ct);
        var count = await db.Approvals.Where(a => (a.State == "pending" && a.ReviewDeadline <= now) || (a.State == "approved" && a.UsableUntil <= now))
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.State, "expired").SetProperty(a => a.UpdatedAt, now).SetProperty(a => a.Version, a => a.Version + 1), ct);
        if (expiredPending.Count > 0)
        {
            await db.Invocations.Where(i => expiredPending.Contains(i.InvocationId) && i.State == "pending_approval")
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.State, "expired").SetProperty(i => i.Outcome, "expired")
                    .SetProperty(i => i.StatusMessage, "The review deadline passed; nothing was executed.").SetProperty(i => i.Effect, "not_dispatched")
                    .SetProperty(i => i.UpdatedAt, now).SetProperty(i => i.Version, i => i.Version + 1), ct);
        }
        return count;
    }

    private async Task<CurrentIdentity> RequireCurrentReviewerAsync(VerifiedPrincipal reviewer, CancellationToken ct)
    {
        if (!reviewer.IsHuman)
        {
            throw new ApprovalException("HUMAN_REVIEWER_REQUIRED");
        }
        // Authoritative current identity: a disabled account or removed approver role is seen immediately.
        var (status, current) = await identity.GetAsync(reviewer.Subject, ct);
        if (status != CurrentIdentityStatus.Established)
        {
            throw new ApprovalException("IDENTITY_UNAVAILABLE");
        }
        if (current is not { Exists: true, Enabled: true, PrincipalType: "human" })
        {
            throw new ApprovalException("REVIEWER_NOT_CURRENT");
        }
        return current;
    }

    private async Task<string?> IsEligibleAsync(VerifiedPrincipal reviewer, CurrentIdentity current, ApprovalRequest approval, Invocation invocation, CancellationToken ct)
    {
        if (reviewer.Issuer == approval.RequesterIssuer && reviewer.Subject == approval.RequesterSubject)
        {
            return "SELF_APPROVAL";
        }
        var intent = OperationIntentV1.FromCanonicalNode(invocation.Intent);
        var (status, result, _) = await opa.QueryAsync("securemcp/review/decision", new JsonObject
        {
            ["contract_version"] = 1,
            ["reviewer"] = new JsonObject
            {
                ["subject"] = reviewer.Subject,
                ["roles"] = new JsonArray(current.Roles.Select(r => (JsonNode)r!).ToArray()),
            },
            ["requester"] = new JsonObject { ["subject"] = approval.RequesterSubject },
            ["operation"] = new JsonObject
            {
                ["exposed_name"] = invocation.ExposedName,
                ["risk"] = approval.EffectiveRisk,
                ["environment"] = intent.Target.Environment,
            },
        }, ct);
        if (status != PolicyStatus.Decided || result?["contract_version"]?.GetValue<int>() != 1)
        {
            throw new ApprovalException("POLICY_UNAVAILABLE");
        }
        // Only an explicit boolean true is eligibility; anything else (missing, malformed) is not.
        return result?["eligible"] is JsonValue v && v.GetValueKind() == System.Text.Json.JsonValueKind.True ? null : "REVIEWER_NOT_ELIGIBLE";
    }

    private static ApprovalView ToView(ApprovalRequest a, Invocation i)
    {
        var intent = OperationIntentV1.FromCanonicalNode(i.Intent);
        return new ApprovalView(a.ApprovalId, a.InvocationId, a.State, i.ExposedName, intent.Target.ResourceId, intent.Target.Environment, intent.Target.Criticality,
            intent.Arguments, a.EffectiveRisk, i.ContractRevision, a.IntentDigest, a.RequesterSubject, i.ClientId, a.ReviewDeadline, a.UsableUntil);
    }
}
