// Separately authorized evidence paths (ADR-08.05 #11, ADR-07.04 #8):
//  * Reconciliation of an UNKNOWN outcome uses the target's qualified operation receipt, causally bound to
//    the original logical operation key. It can refine the recorded effect (keeping the original
//    observation in history) but never re-sends the protected operation.
//  * Metadata observation lists an enrolled server's tools with a dedicated metadata-only credential; it
//    cannot invoke tools and the destination must be the Broker's own enrolled endpoint.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Broker.Credentials;
using SecureMcp.Broker.Infrastructure;
using SecureMcp.Broker.Persistence;
using SecureMcp.Broker.Upstream;
using SecureMcp.Contracts.V1;

namespace SecureMcp.Broker.Execution;

public sealed class EvidenceServices(
    BrokerDbContext db,
    BrokerAudit audit,
    VaultCredentialProvider vault,
    ProtectedMcpInvoker invoker,
    BrokerSettings settings,
    TimeProvider time)
{
    public async Task<ExecutionStatus?> ReconcileAsync(Guid executionId, string receiptTool, string credentialProfileId, CancellationToken ct)
    {
        var exec = await db.Executions.SingleOrDefaultAsync(e => e.ExecutionId == executionId, ct);
        if (exec is null)
        {
            return null;
        }
        if (exec.Lifecycle != ExecutionLifecycle.OutcomeUnknown)
        {
            return ExecutionPipeline.ToStatus(exec);
        }
        var (status, credential) = await vault.AcquireAsync(credentialProfileId, exec.ServerId, ct);
        if (status != CredentialStatus.Acquired)
        {
            return ExecutionPipeline.ToStatus(exec);
        }
        var key = new JsonObject { ["operationKey"] = exec.InvocationId.ToString() };
        var observation = await invoker.CallToolAsync(exec.ServerId, receiptTool, key, credential!, ct);
        if (credential!.LeaseId is { } lease)
        {
            await vault.RevokeLeaseAsync(lease, ct);
        }
        var receipt = observation.Structured;
        string? refined = null;
        if (observation.Effect == EffectClassification.ConfirmedSuccess && receipt is not null)
        {
            var received = receipt["received"]?.GetValue<bool>();
            var applied = receipt["applied"]?.GetValue<bool>();
            refined = applied == true ? EffectClassification.ConfirmedSuccess
                : received == false ? EffectClassification.ConfirmedNoEffect
                : null;
        }
        if (refined is null)
        {
            return ExecutionPipeline.ToStatus(exec); // evidence insufficient: uncertainty is preserved
        }
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.Transitions.Add(new ExecutionTransition { TransitionId = Guid.NewGuid(), ExecutionId = exec.ExecutionId, FromState = exec.Lifecycle, ToState = ExecutionLifecycle.Completed, Reason = "RECONCILED:" + refined, At = time.GetUtcNow() });
        exec.Lifecycle = ExecutionLifecycle.Completed;
        exec.Effect = refined;
        exec.ResultDisposition = ResultDisposition.Withheld;
        exec.ReasonCode = "RECONCILED_FROM_RECEIPT";
        exec.UpdatedAt = time.GetUtcNow();
        exec.Version++;
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(new BrokerEvent("execution.reconciliation.completed", refined, exec.ExecutionId, exec.InvocationId)
        {
            ReasonCode = "RECEIPT", Details = new JsonObject { ["previousEffect"] = EffectClassification.Unknown },
        }, ct);
        await tx.CommitAsync(ct);
        return ExecutionPipeline.ToStatus(exec);
    }

    public async Task<MetadataObserveResponse> ObserveAsync(MetadataObserveRequest request, CancellationToken ct)
    {
        if (!settings.Upstreams.TryGetValue(request.ServerId, out var upstream) || upstream.Endpoint != request.Endpoint)
        {
            return new MetadataObserveResponse(request.ServerId, "destination_not_enrolled", [], time.GetUtcNow());
        }
        var (status, credential) = await vault.AcquireAsync(request.MetadataCredentialProfileId, request.ServerId, ct);
        if (status != CredentialStatus.Acquired)
        {
            return new MetadataObserveResponse(request.ServerId, status == CredentialStatus.ProfileRejected ? "profile_rejected" : "credential_unavailable", [], time.GetUtcNow());
        }
        try
        {
            var tools = await invoker.ListToolsAsync(request.ServerId, credential!, ct);
            return new MetadataObserveResponse(request.ServerId, "observed", tools.Select(t => new ObservedTool(
                t.Name,
                t.Description is { Length: > 2000 } d ? d[..2000] : t.Description,
                JsonNode.Parse(t.InputSchema.GetRawText())!.AsObject(),
                null)).ToList(), time.GetUtcNow());
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or ModelContextProtocol.McpException or IOException)
        {
            return new MetadataObserveResponse(request.ServerId, "unavailable", [], time.GetUtcNow());
        }
        finally
        {
            if (credential?.LeaseId is { } lease)
            {
                await vault.RevokeLeaseAsync(lease, CancellationToken.None);
            }
        }
    }
}
