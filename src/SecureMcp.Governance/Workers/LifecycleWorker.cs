// Governance's native hosted lifecycle processing (ADR-03.04). Each tick, in a fresh DI scope:
//   1. expires reviews, delegations, authorities and clarification interactions (admission paths also
//      check time, so a late tick never makes anything usable);
//   2. progresses approved reviews and accepted deferred work: re-evaluates CURRENT identity and policy,
//      then issues authority and submits to the Broker (never on historical eligibility alone);
//   3. refreshes in-flight executions from the Broker's authoritative records.
// Work is claimed with FOR UPDATE SKIP LOCKED in short transactions; the partial unique indexes on
// authorities make duplicate issuance structurally impossible even if two workers race.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Contracts.Intent;
using SecureMcp.Governance.Modules.Approvals;
using SecureMcp.Governance.Modules.Authority;
using SecureMcp.Governance.Modules.Delegation;
using SecureMcp.Governance.Modules.Execution;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Modules.Identity;
using SecureMcp.Governance.Modules.Operations;
using SecureMcp.Governance.Modules.Policy;
using SecureMcp.Governance.Modules.Registry;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Workers;

public sealed class LifecycleWorker(IServiceScopeFactory scopes, ILogger<LifecycleWorker> logger) : BackgroundService
{
    public static volatile bool Healthy;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await TickAsync(scope.ServiceProvider, stoppingToken);
                Healthy = true;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Failures are observable and retried on the next tick; nothing is assumed to have happened.
                Healthy = false;
                logger.LogWarning("Lifecycle tick failed: {ErrorType}", ex.GetType().Name);
            }
        }
    }

    private static async Task TickAsync(IServiceProvider sp, CancellationToken ct)
    {
        var db = sp.GetRequiredService<GovernanceDbContext>();
        await sp.GetRequiredService<ApprovalService>().ExpireDueAsync(ct);
        await sp.GetRequiredService<DelegationService>().ExpireDueAsync(ct);
        await sp.GetRequiredService<AuthorityService>().ExpireDueAsync(ct);
        await sp.GetRequiredService<ClarificationService>().ExpireDueAsync(ct);

        foreach (var invocationId in await ClaimProgressableAsync(db, ct))
        {
            await ProgressAsync(sp, invocationId, ct);
        }

        var broker = sp.GetRequiredService<BrokerClient>();
        var progression = sp.GetRequiredService<ExecutionProgression>();
        var inFlight = await db.Invocations.AsNoTracking().Where(i => (i.State == "dispatched" || i.State == "uncertain") && i.ExecutionId != null)
            .OrderBy(i => i.UpdatedAt).Take(20).Select(i => new { i.InvocationId, i.ExecutionId }).ToListAsync(ct);
        foreach (var item in inFlight)
        {
            var (status, execution) = await broker.GetAsync(item.ExecutionId!.Value, ct);
            if (status == BrokerCallStatus.Ok && execution is not null)
            {
                await progression.ApplyExecutionStatusAsync(item.InvocationId, execution, ct);
            }
        }

        var metrics = sp.GetRequiredService<GovernanceMetrics>();
        var pending = await db.Approvals.CountAsync(a => a.State == "pending", ct);
        var open = await db.Invocations.CountAsync(i => i.State == "dispatched", ct);
        metrics.SetDurableGauges(pending, open);
    }

    // Approved reviews and accepted deferred work that do not have an authority yet.
    private static async Task<List<Guid>> ClaimProgressableAsync(GovernanceDbContext db, CancellationToken ct)
    {
        return await db.Database.SqlQuery<Guid>($"""
            SELECT i.invocation_id AS "Value" FROM governance.invocations i
            LEFT JOIN approval.requests a ON a.invocation_id = i.invocation_id
            WHERE ((i.state = 'pending_approval' AND a.state = 'approved') OR i.state = 'accepted')
              AND i.cancellation_requested = false
              AND NOT EXISTS (SELECT 1 FROM governance.execution_authorities x WHERE x.invocation_id = i.invocation_id AND x.state IN ('available','consumed'))
            ORDER BY i.updated_at
            LIMIT 10
            FOR UPDATE OF i SKIP LOCKED
            """).ToListAsync(ct);
    }

    private static async Task ProgressAsync(IServiceProvider sp, Guid invocationId, CancellationToken ct)
    {
        var db = sp.GetRequiredService<GovernanceDbContext>();
        var progression = sp.GetRequiredService<ExecutionProgression>();
        var invocation = await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == invocationId, ct);
        var intent = OperationIntentV1.FromCanonicalNode(invocation.Intent);

        // Deferred dispatch requires authoritative CURRENT identity (ADR-06.04 #7): disabled users or
        // removed roles stop the work even though their earlier token was valid.
        var (idStatus, current) = await sp.GetRequiredService<CurrentIdentityClient>().GetAsync(invocation.InitiatorSubject, ct);
        if (idStatus != CurrentIdentityStatus.Established)
        {
            return; // dependency unavailable: retry later, nothing progresses meanwhile
        }
        if (current is not { Exists: true, Enabled: true })
        {
            await progression.FinishAsync(invocationId, "failed", Contracts.V1.GovernedOutcome.Rejected, "not_dispatched", null, true,
                "The requester's identity is no longer active; nothing was executed.", "REQUESTER_NOT_CURRENT", ct);
            return;
        }

        var registry = sp.GetRequiredService<RegistryService>();
        var (capStatus, capability) = await registry.ResolveAsync(invocation.ExposedName, ct);
        var resource = await registry.GetResourceAsync(intent.Target.ResourceId, capability?.Revision.ResourceKind ?? "", ct);
        if (capStatus != CapabilityStatus.Available || capability!.Revision.Revision != invocation.ContractRevision || resource is null)
        {
            await progression.FinishAsync(invocationId, "failed", Contracts.V1.GovernedOutcome.Rejected, "not_dispatched", null, true,
                "The capability is no longer available under the approved contract; nothing was executed.", "CAPABILITY_CHANGED", ct);
            return;
        }
        DelegationGrant? grant = null;
        if (invocation.DelegationId is { } grantId)
        {
            grant = await db.Delegations.AsNoTracking().SingleAsync(g => g.GrantId == grantId, ct);
        }
        var client = await registry.GetClientAsync(invocation.ClientId, ct);
        var principal = new PolicyPrincipal(invocation.InitiatorIssuer, invocation.InitiatorSubject, current.PrincipalType, current.Roles, invocation.ClientId, client?.Kind ?? "unknown");
        var decision = await sp.GetRequiredService<OpaPolicyClient>().EvaluateDecisionAsync("securemcp/invocation/decision",
            PolicyInputBuilder.Invocation("dispatch", principal, grant, capability, resource, intent.Arguments), ct);
        var snapshot = await sp.GetRequiredService<SecurityGateService>().GetAsync(ct);
        if (decision.Status != PolicyStatus.Decided || !snapshot.IsOpen || decision.ObservedRevision != snapshot.RequiredPolicyRevision)
        {
            return; // cannot establish current policy: hold, do not progress
        }
        var approvalPresent = await db.Approvals.AsNoTracking().AnyAsync(a => a.InvocationId == invocationId && a.State == "approved", ct);
        if (decision.IsDeny || (decision.IsApprovalRequired && !approvalPresent))
        {
            // Current rules forbid the operation (or now require a review that does not exist): historical
            // eligibility or approval cannot override that.
            await progression.FinishAsync(invocationId, "failed", Contracts.V1.GovernedOutcome.Denied, "not_dispatched", null, true,
                $"Current policy no longer permits this operation ({string.Join(",", decision.ReasonCodes.Take(3))}); nothing was executed.", "CURRENT_POLICY_DENIES", ct);
            return;
        }
        var record = new PolicyDecisionRecord
        {
            DecisionId = Guid.NewGuid(),
            InvocationId = invocationId,
            Purpose = "dispatch",
            Outcome = decision.Outcome,
            EffectiveRisk = decision.EffectiveRisk,
            PolicyRevision = decision.ObservedRevision,
            ReasonCodes = new JsonArray(decision.ReasonCodes.Select(r => (JsonNode)r!).ToArray()),
            Obligations = new JsonArray(decision.Obligations.Select(o => (JsonNode)o!).ToArray()),
            SubjectRef = invocation.InitiatorSubject,
            EvaluatedAt = sp.GetRequiredService<TimeProvider>().GetUtcNow(),
        };
        db.PolicyDecisions.Add(record);
        await db.SaveChangesAsync(ct);
        await progression.IssueAndDispatchAsync(invocationId, decision.ObservedRevision!, record.DecisionId, decision.Obligations, waitForOutcome: false, ct);
    }
}
