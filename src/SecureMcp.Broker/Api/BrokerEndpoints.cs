// Broker owner contracts (internal listener only). Only the Governance workload may call them; the
// submission contains references, and every protected attempt goes through the common pipeline.
using Microsoft.EntityFrameworkCore;
using SecureMcp.Broker.Execution;
using SecureMcp.Broker.Infrastructure;
using SecureMcp.Broker.Persistence;
using SecureMcp.Contracts.V1;

namespace SecureMcp.Broker.Api;

public static class BrokerEndpoints
{
    public const string GovernancePolicy = "governance-workload";

    public static void MapBrokerEndpoints(this WebApplication app)
    {
        var api = app.MapGroup("").RequireAuthorization(GovernancePolicy);

        api.MapPost(ContractRoutes.BrokerExecutions, async (ExecutionSubmission submission, ExecutionPipeline pipeline, CancellationToken ct) =>
        {
            var status = await pipeline.SubmitAsync(submission, ct);
            return status.ExecutionId == Guid.Empty ? Results.Json(status, statusCode: 503) : Results.Ok(status);
        });

        api.MapGet(ContractRoutes.BrokerExecutions + "/{executionId:guid}", async (Guid executionId, BrokerDbContext db, CancellationToken ct) =>
        {
            var exec = await db.Executions.AsNoTracking().SingleOrDefaultAsync(e => e.ExecutionId == executionId, ct);
            return exec is null ? Results.NotFound() : Results.Ok(ExecutionPipeline.ToStatus(exec));
        });

        api.MapGet(ContractRoutes.BrokerExecutions + "/by-authority/{authorityId:guid}", async (Guid authorityId, BrokerDbContext db, CancellationToken ct) =>
        {
            var exec = await db.Executions.AsNoTracking().SingleOrDefaultAsync(e => e.AuthorityId == authorityId, ct);
            return exec is null ? Results.NotFound() : Results.Ok(ExecutionPipeline.ToStatus(exec));
        });

        api.MapPost(ContractRoutes.BrokerExecutions + "/{executionId:guid}/cancel", async (Guid executionId, ExecutionPipeline pipeline, CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await pipeline.CancelAsync(executionId, ct));
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
        });

        api.MapPost(ContractRoutes.BrokerExecutions + "/{executionId:guid}/reconcile", async (Guid executionId, BrokerDbContext db, EvidenceServices evidence, BrokerSettings settings, CancellationToken ct) =>
        {
            var exec = await db.Executions.AsNoTracking().SingleOrDefaultAsync(e => e.ExecutionId == executionId, ct);
            if (exec is null || !settings.Upstreams.TryGetValue(exec.ServerId, out var upstream) || upstream.ReceiptTool is null || upstream.ReceiptCredentialProfile is null)
            {
                return Results.NotFound();
            }
            return Results.Ok(await evidence.ReconcileAsync(executionId, upstream.ReceiptTool, upstream.ReceiptCredentialProfile, ct));
        });

        api.MapPost(ContractRoutes.BrokerMetadataObserve, async (MetadataObserveRequest request, EvidenceServices evidence, CancellationToken ct) =>
            Results.Ok(await evidence.ObserveAsync(request, ct)));

        api.MapGet(ContractRoutes.BrokerAuditHead, async (BrokerDbContext db, CancellationToken ct) =>
        {
            var head = await db.AuditHeads.AsNoTracking().SingleAsync(h => h.StreamId == BrokerAudit.StreamId, ct);
            return Results.Ok(new AuditHead(head.StreamId, head.Sequence, head.HeadHash));
        });
    }
}
