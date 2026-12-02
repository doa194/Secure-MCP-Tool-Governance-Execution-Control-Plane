// Lifecycle access for governed operations: status/result retrieval and business cancellation, used by
// platform lifecycle tools and by the Gateway's MCP Tasks adapter. Every call checks that the caller is
// the initiating subject using the same client; anyone else gets the same "not found" answer, so an
// operation id or task id is never a bearer capability (ADR-02.04 #7, V-04.07-06).
// Cancellation is ordered through the security gate: if it wins before dispatch commitment the work can
// no longer start; after commitment it is only a request and possible effects are still reported.
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Modules.Authority;
using SecureMcp.Governance.Modules.Execution;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Persistence;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Governance.Modules.Operations;

public sealed class OperationService(
    GovernanceDbContext db,
    SecurityGateService gate,
    AuthorityService authorities,
    BrokerClient broker,
    ExecutionProgression progression,
    GovernanceAudit audit,
    TimeProvider time)
{
    public async Task<Invocation?> FindOwnedAsync(VerifiedPrincipal subject, string clientId, Guid? operationId, string? taskId, CancellationToken ct)
    {
        var query = db.Invocations.AsNoTracking().Where(i => i.InitiatorIssuer == subject.Issuer && i.InitiatorSubject == subject.Subject && i.ClientId == clientId);
        if (operationId is { } op)
        {
            query = query.Where(i => i.InvocationId == op);
        }
        else if (!string.IsNullOrEmpty(taskId))
        {
            query = query.Where(i => i.TaskId == taskId);
        }
        else
        {
            return null;
        }
        return await query.SingleOrDefaultAsync(ct);
    }

    public async Task<OperationStatusResponse?> StatusAsync(VerifiedPrincipal subject, OperationStatusRequest request, CancellationToken ct)
    {
        var invocation = await FindOwnedAsync(subject, request.Context.ClientId, request.OperationId, request.TaskId, ct);
        if (invocation is null)
        {
            return null;
        }
        if (invocation.State == "dispatched" && invocation.ExecutionId is { } executionId)
        {
            // Read-only refresh from the Broker's authoritative execution record; never re-executes.
            var (status, execution) = await broker.GetAsync(executionId, ct);
            if (status == BrokerCallStatus.Ok && execution is not null)
            {
                await progression.ApplyExecutionStatusAsync(invocation.InvocationId, execution, ct);
                invocation = await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == invocation.InvocationId, ct);
            }
        }
        return OperationProjector.Status(invocation);
    }

    public async Task<OperationCancelResponse?> CancelAsync(VerifiedPrincipal subject, OperationCancelRequest request, CancellationToken ct)
    {
        var invocation = await FindOwnedAsync(subject, request.Context.ClientId, request.OperationId, request.TaskId, ct);
        if (invocation is null)
        {
            return null;
        }
        if (OperationProjector.IsTerminal(invocation))
        {
            return new OperationCancelResponse(invocation.InvocationId, invocation.Outcome, "The operation already reached a terminal state; nothing changed.");
        }

        Guid? forwardExecution = null;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var generation = await gate.LockAndAdvanceAsync(advance: true, "operation.cancel", ct);
            var current = await db.Invocations.SingleAsync(i => i.InvocationId == invocation.InvocationId, ct);
            current.CancellationRequested = true;
            current.UpdatedAt = time.GetUtcNow();
            current.Version++;
            if (current.State is "pending_approval" or "accepted" or "allowed" or "authorized")
            {
                // Cancellation wins before admission: invalidate review/authority so nothing can start.
                await db.Approvals.Where(a => a.InvocationId == current.InvocationId && (a.State == "pending" || a.State == "approved"))
                    .ExecuteUpdateAsync(s => s.SetProperty(a => a.State, "invalidated").SetProperty(a => a.Version, a => a.Version + 1), ct);
                await authorities.InvalidateAvailableAsync(current.InvocationId, "CANCELLED", ct);
                var consumed = await db.Authorities.AnyAsync(a => a.InvocationId == current.InvocationId && a.State == "consumed", ct);
                if (!consumed)
                {
                    current.State = "cancelled";
                    current.Outcome = GovernedOutcome.Cancelled;
                    current.Effect = "not_dispatched";
                    current.StatusMessage = "Cancelled before execution; nothing was executed.";
                }
                else
                {
                    forwardExecution = current.ExecutionId;
                }
            }
            else
            {
                forwardExecution = current.ExecutionId;
                current.StatusMessage = "Cancellation requested; the operation may already have taken effect.";
            }
            await db.SaveChangesAsync(ct);
            await audit.AppendAsync(new AuditEvent("operation.cancellation.requested", current.State, new JsonObject { ["securityGeneration"] = generation })
            {
                InvocationId = current.InvocationId, ActorType = "human", ActorRef = subject.Subject,
            }, ct);
            await tx.CommitAsync(ct);
        }
        if (forwardExecution is { } executionId)
        {
            await broker.CancelAsync(executionId, "requested-by-initiator", ct);
        }
        var final = await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == invocation.InvocationId, ct);
        return new OperationCancelResponse(final.InvocationId, final.Outcome, final.StatusMessage);
    }

    public async Task<InvocationResponse> HandlePlatformToolAsync(VerifiedPrincipal subject, InvocationRequest request, CancellationToken ct)
    {
        var raw = request.Arguments?["operationId"];
        if (raw is not JsonValue v || v.GetValueKind() != JsonValueKind.String || !Guid.TryParse(v.GetValue<string>(), out var operationId) || request.Arguments!.Count != 1)
        {
            return new InvocationResponse(GovernedOutcome.ValidationFailed, null, "ARGUMENTS_INVALID", "Provide exactly one operationId (UUID).", null, null, null);
        }
        if (request.ToolName == PlatformTools.GetStatus)
        {
            var status = await StatusAsync(subject, new OperationStatusRequest(request.Context, operationId, null), ct);
            if (status is null)
            {
                return new InvocationResponse(GovernedOutcome.ValidationFailed, null, "OPERATION_NOT_FOUND", "No such operation for this caller.", null, null, null);
            }
            var structured = new JsonObject
            {
                ["operationId"] = status.OperationId.ToString(),
                ["outcome"] = status.Outcome,
                ["state"] = status.LifecycleState,
                ["effect"] = status.EffectClassification,
                ["terminal"] = status.Terminal,
                ["executionConfirmed"] = status.EffectClassification == "confirmed_success",
            };
            if (status.Result?.StructuredContent?["result"] is { } result)
            {
                structured["result"] = result.DeepClone();
            }
            return new InvocationResponse(GovernedOutcome.Completed, status.OperationId, null, status.StatusMessage,
                new ToolResultPayload(structured, status.StatusMessage, false), null, null);
        }
        var cancel = await CancelAsync(subject, new OperationCancelRequest(request.Context, operationId, null), ct);
        if (cancel is null)
        {
            return new InvocationResponse(GovernedOutcome.ValidationFailed, null, "OPERATION_NOT_FOUND", "No such operation for this caller.", null, null, null);
        }
        return new InvocationResponse(GovernedOutcome.Completed, cancel.OperationId, null, cancel.Message,
            new ToolResultPayload(new JsonObject { ["operationId"] = cancel.OperationId.ToString(), ["outcome"] = cancel.Outcome }, cancel.Message, false), null, null);
    }
}
