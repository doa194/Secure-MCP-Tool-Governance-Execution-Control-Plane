// Audit evidence is append-only for the services and transactional with the transition it records.
// These tests run as the real runtime roles against the real migration-created functions and grants.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SecureMcp.Contracts.Audit;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class AuditEvidenceTests(PostgresFixture pg)
{
    [Theory]
    [InlineData("governance_runtime", "governance.audit_events")]
    [InlineData("broker_runtime", "execution.audit_events")]
    [InlineData("governance_runtime", "governance.audit_heads")]
    public async Task Runtime_roles_cannot_modify_or_delete_audit_records(string role, string table)
    {
        await using var connection = new NpgsqlConnection(pg.Connection(role));
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        foreach (var statement in new[] { $"UPDATE {table} SET stream_id = stream_id", $"DELETE FROM {table}", $"TRUNCATE {table}" })
        {
            await using var command = new NpgsqlCommand(statement, connection);
            var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
        }
    }

    [Fact]
    public async Task Appended_events_form_a_chain_that_recomputes_independently()
    {
        await using var db = pg.GovernanceRuntime();
        var audit = new GovernanceAudit(db, TimeProvider.System);
        var marker = Guid.NewGuid();
        for (var i = 0; i < 3; i++)
        {
            await audit.AppendStandaloneAsync(new AuditEvent("test.chain", "recorded", new JsonObject { ["marker"] = marker.ToString(), ["n"] = i }), TestContext.Current.CancellationToken);
        }

        var rows = await db.AuditEvents.AsNoTracking().OrderBy(e => e.Sequence).ToListAsync(TestContext.Current.CancellationToken);
        var previous = AuditChain.GenesisHash;
        foreach (var row in rows)
        {
            Assert.Equal(previous, row.PreviousHash);
            Assert.Equal(row.EventHash, AuditChain.ComputeEventHash(row.StreamId, row.Sequence, row.PreviousHash, row.Body));
            previous = row.EventHash;
        }
        var head = await db.AuditHeads.AsNoTracking().SingleAsync(h => h.StreamId == GovernanceAudit.StreamId, TestContext.Current.CancellationToken);
        Assert.Equal(previous, head.HeadHash);
    }

    [Fact]
    public async Task Append_function_refuses_an_event_that_does_not_link_to_the_head()
    {
        await using var connection = new NpgsqlConnection(pg.Connection("governance_runtime"));
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var tx = await connection.BeginTransactionAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT governance.append_audit_event('governance-audit', 999999, gen_random_uuid(), 'forged', now(), '{}'::jsonb, 'sha256:not-the-head', 'sha256:forged')",
            connection, tx);

        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));

        Assert.Contains("linkage", error.MessageText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Rolling_back_a_transition_also_discards_its_evidence()
    {
        await using var db = pg.GovernanceRuntime();
        var before = await db.AuditHeads.AsNoTracking().SingleAsync(h => h.StreamId == GovernanceAudit.StreamId, TestContext.Current.CancellationToken);

        await using (var tx = await db.Database.BeginTransactionAsync(TestContext.Current.CancellationToken))
        {
            await new GovernanceAudit(db, TimeProvider.System).AppendAsync(new AuditEvent("test.rollback", "recorded", new JsonObject()), TestContext.Current.CancellationToken);
            await tx.RollbackAsync(TestContext.Current.CancellationToken);
        }

        var after = await db.AuditHeads.AsNoTracking().SingleAsync(h => h.StreamId == GovernanceAudit.StreamId, TestContext.Current.CancellationToken);
        Assert.Equal(before.Sequence, after.Sequence);
        Assert.Equal(before.HeadHash, after.HeadHash);
    }

    [Fact]
    public async Task A_tampered_event_body_no_longer_matches_its_recorded_hash()
    {
        await using var db = pg.GovernanceRuntime();
        await new GovernanceAudit(db, TimeProvider.System).AppendStandaloneAsync(new AuditEvent("test.tamper", "recorded", new JsonObject { ["amount"] = 1 }), TestContext.Current.CancellationToken);
        var target = await db.AuditEvents.AsNoTracking().Where(e => e.EventType == "test.tamper").OrderByDescending(e => e.Sequence).FirstAsync(TestContext.Current.CancellationToken);

        // An attacker with superuser access rewrites the body in place.
        await pg.ExecuteAsSuperuserAsync($"UPDATE governance.audit_events SET body = jsonb_set(body, '{{details,amount}}', '1000') WHERE sequence = {target.Sequence}");
        try
        {
            var tampered = await db.AuditEvents.AsNoTracking().SingleAsync(e => e.Sequence == target.Sequence, TestContext.Current.CancellationToken);
            Assert.NotEqual(tampered.EventHash, AuditChain.ComputeEventHash(tampered.StreamId, tampered.Sequence, tampered.PreviousHash, tampered.Body));
        }
        finally
        {
            // The database is shared by the collection: restore the original evidence for other tests.
            await pg.ExecuteAsSuperuserAsync($"UPDATE governance.audit_events SET body = jsonb_set(body, '{{details,amount}}', '1') WHERE sequence = {target.Sequence}");
        }
    }
}
