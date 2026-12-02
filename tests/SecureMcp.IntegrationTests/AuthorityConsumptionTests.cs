// An execution authority is single-use: whatever the concurrency, exactly one execution is admitted.
// Restrictive state (closed gate, expiry, disabled capability) committed earlier always wins.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Modules.Authority;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Persistence;
using SecureMcp.ServiceDefaults.Hosting;

namespace SecureMcp.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class AuthorityConsumptionTests(PostgresFixture pg) : IAsyncLifetime, IDisposable
{
    private readonly string _interlockFile = Path.Combine(Directory.CreateTempSubdirectory("interlock-").FullName, "state.json");

    public async ValueTask InitializeAsync()
    {
        File.WriteAllText(_interlockFile, """{"mode":"normal","epoch":"test"}""");
        await GovernanceSeed.EnsureRegistryAsync(pg);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public void Dispose() => Directory.Delete(Path.GetDirectoryName(_interlockFile)!, recursive: true);

    private AuthorityService Service(GovernanceDbContext db, TimeProvider time) =>
        new(db, new SecurityGateService(db, time), new ApplicabilityChecker(db, time), new GovernanceAudit(db, time),
            new AuthorityOptions(), new RecoveryInterlock(_interlockFile, time), time);

    private async Task<AuthorityConsumeResponse> Consume(ExecutionAuthority authority, Guid executionId, TimeProvider time, string? digest = null)
    {
        await using var db = pg.GovernanceRuntime();
        return await Service(db, time).ConsumeAsync(new AuthorityConsumeRequest(authority.AuthorityId, authority.InvocationId, executionId, digest ?? authority.IntentDigest),
            "execution-broker", TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Concurrent_consumption_admits_exactly_one_execution()
    {
        var time = GovernanceSeed.Clock();
        var (_, authority) = await GovernanceSeed.AuthorityAsync(pg, time.GetUtcNow(), TimeSpan.FromMinutes(1));

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Consume(authority, Guid.NewGuid(), time)));

        Assert.Single(results, r => r.Outcome == ConsumptionOutcome.Consumed);
        Assert.All(results.Where(r => r.Outcome != ConsumptionOutcome.Consumed), r => Assert.Equal(ConsumptionOutcome.Conflict, r.Outcome));
    }

    [Fact]
    public async Task Repeating_the_same_admission_is_idempotent_not_a_second_admission()
    {
        var time = GovernanceSeed.Clock();
        var (_, authority) = await GovernanceSeed.AuthorityAsync(pg, time.GetUtcNow(), TimeSpan.FromMinutes(1));
        var executionId = Guid.NewGuid();

        var first = await Consume(authority, executionId, time);
        var repeat = await Consume(authority, executionId, time);
        var other = await Consume(authority, Guid.NewGuid(), time);

        Assert.Equal(ConsumptionOutcome.Consumed, first.Outcome);
        Assert.Equal(ConsumptionOutcome.AlreadyConsumedBySameExecution, repeat.Outcome);
        Assert.Equal(ConsumptionOutcome.Conflict, other.Outcome);
    }

    [Fact]
    public async Task A_different_intent_digest_is_never_admitted()
    {
        var time = GovernanceSeed.Clock();
        var (_, authority) = await GovernanceSeed.AuthorityAsync(pg, time.GetUtcNow(), TimeSpan.FromMinutes(1));

        var result = await Consume(authority, Guid.NewGuid(), time, digest: "sha256:changed-arguments");

        Assert.Equal(ConsumptionOutcome.DigestMismatch, result.Outcome);
    }

    [Fact]
    public async Task An_expired_authority_cannot_be_consumed()
    {
        var time = GovernanceSeed.Clock();
        var (_, authority) = await GovernanceSeed.AuthorityAsync(pg, time.GetUtcNow(), TimeSpan.FromSeconds(60));
        time.Advance(TimeSpan.FromSeconds(61));

        var result = await Consume(authority, Guid.NewGuid(), time);

        Assert.Equal(ConsumptionOutcome.Expired, result.Outcome);
    }

    [Fact]
    public async Task Disabling_the_capability_after_issuance_invalidates_the_authority()
    {
        var time = GovernanceSeed.Clock();
        var (_, authority) = await GovernanceSeed.AuthorityAsync(pg, time.GetUtcNow(), TimeSpan.FromMinutes(1));
        await pg.ExecuteAsSuperuserAsync("UPDATE registry.tools SET enabled = false WHERE tool_id = 'tool-ops-restart'");
        try
        {
            var result = await Consume(authority, Guid.NewGuid(), time);

            Assert.Equal(ConsumptionOutcome.Invalidated, result.Outcome);
            await using var db = pg.GovernanceRuntime();
            Assert.Equal("invalidated", (await db.Authorities.AsNoTracking().SingleAsync(a => a.AuthorityId == authority.AuthorityId, TestContext.Current.CancellationToken)).State);
        }
        finally
        {
            await pg.ExecuteAsSuperuserAsync("UPDATE registry.tools SET enabled = true WHERE tool_id = 'tool-ops-restart'");
        }
    }

    [Fact]
    public async Task An_admission_waits_for_an_in_flight_restriction_and_then_honours_it()
    {
        var time = GovernanceSeed.Clock();
        var (_, authority) = await GovernanceSeed.AuthorityAsync(pg, time.GetUtcNow(), TimeSpan.FromMinutes(1));
        await using var admin = pg.GovernanceRuntime();
        try
        {
            // A restrictive change holds the gate exclusively and has not committed yet.
            var restriction = await admin.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await new SecurityGateService(admin, time).LockAndAdvanceAsync(advance: true, "test.disable", TestContext.Current.CancellationToken);
            await admin.Database.ExecuteSqlRawAsync("UPDATE registry.tools SET enabled = false WHERE tool_id = 'tool-ops-restart'", TestContext.Current.CancellationToken);

            var admission = Consume(authority, Guid.NewGuid(), time);
            await Task.Delay(700, TestContext.Current.CancellationToken);
            Assert.False(admission.IsCompleted);   // shared gate lock waits for the exclusive holder

            await restriction.CommitAsync(TestContext.Current.CancellationToken);
            Assert.Equal(ConsumptionOutcome.Invalidated, (await admission).Outcome);
        }
        finally
        {
            await pg.ExecuteAsSuperuserAsync("UPDATE registry.tools SET enabled = true WHERE tool_id = 'tool-ops-restart'");
        }
    }

    [Fact]
    public async Task A_caller_other_than_the_broker_is_refused()
    {
        var time = GovernanceSeed.Clock();
        var (_, authority) = await GovernanceSeed.AuthorityAsync(pg, time.GetUtcNow(), TimeSpan.FromMinutes(1));
        await using var db = pg.GovernanceRuntime();

        var result = await Service(db, time).ConsumeAsync(new AuthorityConsumeRequest(authority.AuthorityId, authority.InvocationId, Guid.NewGuid(), authority.IntentDigest),
            "mcp-gateway", TestContext.Current.CancellationToken);

        Assert.Equal(ConsumptionOutcome.Blocked, result.Outcome);
    }

    [Fact]
    public async Task Recovery_mode_blocks_admission()
    {
        var time = GovernanceSeed.Clock();
        var (_, authority) = await GovernanceSeed.AuthorityAsync(pg, time.GetUtcNow(), TimeSpan.FromMinutes(1));
        File.WriteAllText(_interlockFile, """{"mode":"recovery","epoch":"test-2"}""");

        var result = await Consume(authority, Guid.NewGuid(), time);

        Assert.Equal(ConsumptionOutcome.Blocked, result.Outcome);
    }
}
