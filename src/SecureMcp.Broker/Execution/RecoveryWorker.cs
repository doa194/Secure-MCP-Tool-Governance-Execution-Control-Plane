// Broker's native hosted recovery (ADR-08.04 #14, ADR-10.03 §5). Each tick it claims unowned or
// lease-expired work with FOR UPDATE SKIP LOCKED inside a short transaction, increments the work
// generation (so any stale worker's later writes fail), and resumes the SAME lifecycle through the common
// pipeline. Work that may already have been transmitted ("dispatching") is classified as uncertain, never
// re-sent. It also retries pending credential-lease cleanup, independently of execution outcomes.
using Microsoft.EntityFrameworkCore;
using SecureMcp.Broker.Credentials;
using SecureMcp.Broker.Infrastructure;
using SecureMcp.Broker.Persistence;

namespace SecureMcp.Broker.Execution;

public sealed class RecoveryWorker(IServiceScopeFactory scopes, BrokerSettings settings, ILogger<RecoveryWorker> logger) : BackgroundService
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
                Healthy = false;
                logger.LogWarning("Recovery tick failed: {ErrorType}", ex.GetType().Name);
            }
        }
    }

    private async Task TickAsync(IServiceProvider sp, CancellationToken ct)
    {
        var db = sp.GetRequiredService<BrokerDbContext>();
        var time = sp.GetRequiredService<TimeProvider>();
        var capacity = sp.GetRequiredService<ExecutionCapacity>();

        List<(Guid Id, long Generation)> claimed;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var now = time.GetUtcNow();
            var rows = await db.Database.SqlQuery<ClaimRow>($"""
                WITH candidate AS (
                    SELECT execution_id FROM execution.executions
                    WHERE lifecycle IN ('preparing','admitted','dispatching')
                      AND (worker_id IS NULL OR lease_expires_at < {now})
                    ORDER BY created_at
                    FOR UPDATE SKIP LOCKED
                    LIMIT 4)
                UPDATE execution.executions e
                   SET worker_id = {ExecutionPipeline.WorkerId}, work_generation = e.work_generation + 1,
                       lease_expires_at = {now.AddSeconds(settings.LeaseSeconds)}, version = e.version + 1
                  FROM candidate c WHERE e.execution_id = c.execution_id
                RETURNING e.execution_id AS "Id", e.work_generation AS "Generation"
                """).ToListAsync(ct);
            await tx.CommitAsync(ct);
            claimed = rows.Select(r => (r.Id, r.Generation)).ToList();
        }

        foreach (var (id, generation) in claimed)
        {
            if (!capacity.TryEnter())
            {
                break; // bounded: remaining work is picked up later when its lease expires
            }
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ExecutionPipeline>().ProcessAsync(id, generation, ct);
            }
            finally
            {
                capacity.Exit();
            }
        }

        // Independent credential cleanup: pending/failed lease revocations are retried (bounded).
        var vault = sp.GetRequiredService<VaultCredentialProvider>();
        var leases = await db.Leases.Where(l => (l.CleanupStatus == "pending" || l.CleanupStatus == "failed") && l.CleanupAttempts < 10)
            .OrderBy(l => l.IssuedAt).Take(10).ToListAsync(ct);
        foreach (var lease in leases)
        {
            var executionDone = await db.Executions.AnyAsync(e => e.ExecutionId == lease.ExecutionId && (e.Lifecycle == "completed" || e.Lifecycle == "not_executed" || e.Lifecycle == "outcome_unknown"), ct);
            if (!executionDone && lease.ExpiresAt > time.GetUtcNow())
            {
                continue;
            }
            var revoked = await vault.RevokeLeaseAsync(lease.LeaseId, ct);
            lease.CleanupStatus = revoked ? "revoked" : "failed";
            lease.CleanupAttempts++;
            lease.LastAttemptAt = time.GetUtcNow();
            await db.SaveChangesAsync(ct);
            if (revoked)
            {
                await db.Executions.Where(e => e.ExecutionId == lease.ExecutionId).ExecuteUpdateAsync(s => s.SetProperty(e => e.CleanupStatus, "completed"), ct);
            }
        }

        var metrics = sp.GetRequiredService<BrokerMetrics>();
        metrics.SetDurableGauges(
            await db.Executions.CountAsync(e => e.Lifecycle == "outcome_unknown", ct),
            await db.Leases.CountAsync(l => l.CleanupStatus == "pending" || l.CleanupStatus == "failed", ct),
            await db.Executions.CountAsync(e => e.Lifecycle == "preparing" || e.Lifecycle == "admitted" || e.Lifecycle == "dispatching", ct));
    }

    private sealed record ClaimRow(Guid Id, long Generation);
}
