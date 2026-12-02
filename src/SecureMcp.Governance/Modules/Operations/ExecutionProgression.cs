// Moves an eligible invocation from "allowed/approved" to protected execution, and folds Broker outcomes
// back into the authoritative invocation record. Shared by the immediate path and the durable worker so
// both apply identical security rules (ADR-03.04 V-03.04-13).
// Key rule: when the Broker cannot be reached we never guess. We invalidate any still-available authority
// through the security gate; if that wins, nothing can have been dispatched; if the Broker already
// consumed it, the work is in flight and its outcome is resolved later from the Broker's evidence.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Modules.Authority;
using SecureMcp.Governance.Modules.Execution;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Modules.Registry;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Modules.Operations;

public sealed class ExecutionProgression(
    GovernanceDbContext db,
    AuthorityService authorities,
    BrokerClient broker,
    SecurityGateService gate,
    GovernanceAudit audit,
    GovernanceMetrics metrics,
    TimeProvider time,
    ILogger<ExecutionProgression> logger)
{
    // Outcomes established by the execution boundary or by an explicit terminal decision. They are final.
    private static readonly string[] EstablishedTerminalStates = ["completed", "failed", "cancelled"];

    public async Task<Invocation> IssueAndDispatchAsync(Guid invocationId, string policyRevision, Guid decisionId, IReadOnlyList<string> obligations, bool waitForOutcome, CancellationToken ct)
    {
        var (authority, reason) = await authorities.IssueAsync(invocationId, policyRevision, decisionId, obligations, ct);
        if (authority is null)
        {
            var blocked = reason is "POLICY_GATE_BLOCKED" ? GovernedOutcome.Unavailable : GovernedOutcome.Rejected;
            await FinishAsync(invocationId, "failed", blocked, "not_dispatched", null, false,
                $"Execution was not started ({reason}). Nothing was executed.", reason!, ct);
            return await ReloadAsync(invocationId, ct);
        }

        var (status, execution) = await broker.SubmitAsync(new ExecutionSubmission(authority.AuthorityId, invocationId, waitForOutcome), ct);
        if (status == BrokerCallStatus.Ok && execution is not null)
        {
            await ApplyExecutionStatusAsync(invocationId, execution, ct);
        }
        else if (status == BrokerCallStatus.Rejected && execution is not null)
        {
            await ApplyExecutionStatusAsync(invocationId, execution, ct);
        }
        else
        {
            await ResolveUnreachableBrokerAsync(invocationId, authority.AuthorityId, ct);
        }
        return await ReloadAsync(invocationId, ct);
    }

    private async Task ResolveUnreachableBrokerAsync(Guid invocationId, Guid authorityId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await gate.LockAndAdvanceAsync(advance: false, "broker.unreachable", ct);
        await authorities.InvalidateAvailableAsync(invocationId, "BROKER_UNREACHABLE", ct);
        await tx.CommitAsync(ct);

        var state = await db.Authorities.AsNoTracking().Where(a => a.AuthorityId == authorityId).Select(a => a.State).SingleAsync(ct);
        if (state == "invalidated")
        {
            await FinishAsync(invocationId, "failed", GovernedOutcome.Unavailable, "not_dispatched", null, false,
                "The execution service was unavailable; the authority was withdrawn and nothing was executed.", "BROKER_UNAVAILABLE", ct);
        }
        else
        {
            // Consumed: the Broker admitted the work. Its outcome is not known yet and is never assumed.
            await db.Invocations.Where(i => i.InvocationId == invocationId)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.State, "dispatched").SetProperty(i => i.Outcome, GovernedOutcome.Accepted)
                    .SetProperty(i => i.StatusMessage, "Execution was admitted; its outcome has not been established yet.")
                    .SetProperty(i => i.UpdatedAt, time.GetUtcNow()).SetProperty(i => i.Version, i => i.Version + 1), ct);
        }
    }

    public async Task ApplyExecutionStatusAsync(Guid invocationId, ExecutionStatus execution, CancellationToken ct)
    {
        var invocation = await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == invocationId, ct);
        if (OperationProjector.IsTerminal(invocation) && invocation.State != "uncertain")
        {
            return;
        }
        if (!execution.Terminal)
        {
            await db.Invocations.Where(i => i.InvocationId == invocationId && i.State != "dispatched")
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.State, "dispatched").SetProperty(i => i.ExecutionId, execution.ExecutionId)
                    .SetProperty(i => i.Outcome, GovernedOutcome.Accepted).SetProperty(i => i.StatusMessage, "Execution in progress.")
                    .SetProperty(i => i.UpdatedAt, time.GetUtcNow()).SetProperty(i => i.Version, i => i.Version + 1), ct);
            return;
        }

        var revision = await db.ToolRevisions.AsNoTracking().SingleAsync(r => r.ToolId == invocation.ToolId && r.Revision == invocation.ContractRevision, ct);
        switch (execution.Effect)
        {
            case EffectClassification.ConfirmedSuccess:
                // Defensive re-projection: only allowlisted fields of the approved contract are retained.
                var projected = ToolContract.Project(revision.ResultProjection, execution.Result);
                var withheld = execution.ResultDisposition != ResultDisposition.Available;
                await FinishAsync(invocationId, "completed", GovernedOutcome.Completed, execution.Effect, withheld ? null : projected, false,
                    withheld ? "Executed and confirmed by the protected target; the result content was withheld." : "Executed and confirmed by the protected target.",
                    null, ct);
                break;
            case EffectClassification.ConfirmedFailure:
            case EffectClassification.ConfirmedNoEffect:
                await FinishAsync(invocationId, "failed", GovernedOutcome.Failed, execution.Effect, null, true,
                    $"The protected operation failed ({execution.ReasonCode ?? "UPSTREAM_ERROR"}).", execution.ReasonCode, ct);
                break;
            case EffectClassification.NotDispatched:
                var outcome = execution.ReasonCode switch
                {
                    { } r when r.StartsWith("DEPENDENCY_", StringComparison.Ordinal) => GovernedOutcome.Unavailable,
                    { } r when r.StartsWith("CANCEL", StringComparison.Ordinal) => GovernedOutcome.Cancelled,
                    _ => GovernedOutcome.Rejected,
                };
                await FinishAsync(invocationId, outcome == GovernedOutcome.Cancelled ? "cancelled" : "failed", outcome, execution.Effect, null, true,
                    $"The execution boundary did not dispatch the operation ({execution.ReasonCode}). Nothing was executed.", execution.ReasonCode, ct);
                break;
            default:
                await FinishAsync(invocationId, "uncertain", GovernedOutcome.Uncertain, EffectClassification.Unknown, null, true,
                    "The outcome could not be established: the operation may or may not have taken effect. It will not be retried automatically.",
                    execution.ReasonCode, ct);
                break;
        }
        if (invocation.ExecutionId is null)
        {
            await db.Invocations.Where(i => i.InvocationId == invocationId).ExecuteUpdateAsync(s => s.SetProperty(i => i.ExecutionId, execution.ExecutionId), ct);
        }
    }

    public async Task FinishAsync(Guid invocationId, string state, string outcome, string? effect, JsonObject? result, bool isError, string message, string? reason, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Only real transitions are written and audited: an unchanged state (e.g. an uncertain outcome that
        // is re-checked every worker tick) records nothing, and an established terminal outcome is never
        // overwritten. "uncertain" may still move to an established outcome after reconciliation.
        var updated = await db.Invocations.Where(i => i.InvocationId == invocationId && i.State != state && !EstablishedTerminalStates.Contains(i.State))
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.State, state).SetProperty(i => i.Outcome, outcome).SetProperty(i => i.Effect, effect)
                .SetProperty(i => i.Result, result).SetProperty(i => i.ResultIsError, isError).SetProperty(i => i.StatusMessage, message)
                .SetProperty(i => i.UpdatedAt, time.GetUtcNow()).SetProperty(i => i.Version, i => i.Version + 1), ct);
        if (updated == 1)
        {
            await audit.AppendAsync(new AuditEvent("invocation.outcome.recorded", outcome, new JsonObject { ["state"] = state, ["effect"] = effect })
            {
                ReasonCode = reason, InvocationId = invocationId, ActorType = "workload", ActorRef = "governance-service",
            }, ct);
        }
        await tx.CommitAsync(ct);
        metrics.Outcome(outcome);
        logger.LogInformation("Invocation outcome recorded {Outcome} {State}", outcome, state);
    }

    private Task<Invocation> ReloadAsync(Guid invocationId, CancellationToken ct) =>
        db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == invocationId, ct);
}
