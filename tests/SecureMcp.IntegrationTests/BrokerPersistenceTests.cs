// Broker-owned execution state: the database itself refuses a second execution for the same authority or
// invocation (defense in depth behind the single-use admission), and the runtime role can read Governance
// data only through the HTTP contract, never through the database.
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SecureMcp.Broker.Persistence;

namespace SecureMcp.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class BrokerPersistenceTests(PostgresFixture pg)
{
    private static ExecutionRecord Execution(Guid authorityId, Guid invocationId) => new()
    {
        ExecutionId = Guid.NewGuid(), AuthorityId = authorityId, InvocationId = invocationId, Lifecycle = "preparing",
        WorkGeneration = 1, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow,
    };

    [Fact]
    public async Task A_second_execution_for_the_same_authority_is_refused_by_the_database()
    {
        var authorityId = Guid.NewGuid();
        await using (var db = pg.BrokerRuntime())
        {
            db.Executions.Add(Execution(authorityId, Guid.NewGuid()));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var second = pg.BrokerRuntime();
        second.Executions.Add(Execution(authorityId, Guid.NewGuid()));
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => second.SaveChangesAsync(TestContext.Current.CancellationToken));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, (error.InnerException as PostgresException)?.SqlState);
    }

    [Fact]
    public async Task Broker_runtime_role_cannot_read_governance_owned_tables()
    {
        await using var connection = new NpgsqlConnection(pg.Connection("broker_runtime"));
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand("SELECT count(*) FROM governance.execution_authorities", connection);

        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteScalarAsync(TestContext.Current.CancellationToken));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }
}
