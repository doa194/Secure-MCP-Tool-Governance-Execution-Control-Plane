// Outcome recording rules (regression for a defect found during runtime verification): an unchanged
// state must not be re-recorded on every worker tick, an established outcome must never be overwritten,
// and an uncertain outcome may still be established later by reconciliation.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging.Abstractions;
using SecureMcp.Governance;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Modules.Operations;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class OutcomeRecordingTests(PostgresFixture pg) : IAsyncLifetime
{
    private static readonly IMeterFactory Meters = new ServiceCollection().AddMetrics().BuildServiceProvider().GetRequiredService<IMeterFactory>();

    public async ValueTask InitializeAsync() => await GovernanceSeed.EnsureRegistryAsync(pg);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static ExecutionProgression Progression(GovernanceDbContext db) =>
        // Authority issuance and Broker calls are not exercised by FinishAsync.
        new(db, null!, null!, new SecurityGateService(db, TimeProvider.System), new GovernanceAudit(db, TimeProvider.System),
            new GovernanceMetrics(Meters), TimeProvider.System, NullLogger<ExecutionProgression>.Instance);

    private async Task Finish(Guid invocationId, string state, string outcome)
    {
        await using var db = pg.GovernanceRuntime();
        await Progression(db).FinishAsync(invocationId, state, outcome, null, null, state != "completed", "test", null, TestContext.Current.CancellationToken);
    }

    private async Task<(string State, int Events)> Observe(Guid invocationId)
    {
        await using var db = pg.GovernanceRuntime();
        var state = (await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == invocationId, TestContext.Current.CancellationToken)).State;
        var id = invocationId.ToString();
        var events = await db.AuditEvents.FromSqlInterpolated($"SELECT * FROM governance.audit_events WHERE event_type = 'invocation.outcome.recorded' AND body -> 'operation' ->> 'invocationId' = {id}")
            .CountAsync(TestContext.Current.CancellationToken);
        return (state, events);
    }

    [Fact]
    public async Task Repeating_the_same_outcome_records_no_additional_evidence()
    {
        var (invocation, _) = await GovernanceSeed.AuthorityAsync(pg, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));

        for (var i = 0; i < 5; i++)
        {
            await Finish(invocation.InvocationId, "uncertain", "uncertain");
        }

        Assert.Equal(("uncertain", 1), await Observe(invocation.InvocationId));
    }

    [Fact]
    public async Task An_established_outcome_is_never_overwritten()
    {
        var (invocation, _) = await GovernanceSeed.AuthorityAsync(pg, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
        await Finish(invocation.InvocationId, "completed", "completed");

        await Finish(invocation.InvocationId, "failed", "failed");

        Assert.Equal(("completed", 1), await Observe(invocation.InvocationId));
    }

    [Fact]
    public async Task An_uncertain_outcome_can_be_established_by_reconciliation()
    {
        var (invocation, _) = await GovernanceSeed.AuthorityAsync(pg, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
        await Finish(invocation.InvocationId, "uncertain", "uncertain");

        await Finish(invocation.InvocationId, "completed", "completed");

        Assert.Equal(("completed", 2), await Observe(invocation.InvocationId));
    }
}
