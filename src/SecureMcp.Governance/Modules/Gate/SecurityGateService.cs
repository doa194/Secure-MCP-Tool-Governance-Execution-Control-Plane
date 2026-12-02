// Platform-wide security transition gate (ADR-10.03 §3). It works like a reader/writer lock on one row:
//  * restrictive changes (revocation, disablement, quarantine, policy activation, cancellation) take the
//    row EXCLUSIVELY (FOR UPDATE);
//  * authority issuance, admission and dispatch commitment take it SHARED (FOR SHARE).
// A restriction therefore waits for in-flight admissions and blocks new ones until it commits, so a
// restriction committed first is always seen by a later admission, while admissions do not queue behind
// each other (their own single-use guarantees come from conditional updates and unique indexes).
// The generation number advances on each restrictive change; it is diagnostic ordering information,
// never authority by itself. Locks are held only for short local transactions.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Modules.Gate;

public sealed record GateSnapshot(string State, long Generation, string? RequiredPolicyRevision)
{
    public bool IsOpen => State == "open";
}

public sealed class SecurityGateService(GovernanceDbContext db, TimeProvider time)
{
    public const string GateId = "platform";

    public async Task<GateSnapshot> GetAsync(CancellationToken ct)
    {
        var g = await db.Gates.AsNoTracking().SingleAsync(x => x.GateId == GateId, ct);
        return new GateSnapshot(g.State, g.Generation, g.RequiredPolicyRevision);
    }

    // Exclusive lock for restrictive changes; held for the rest of the current transaction.
    public Task<GateSnapshot> LockAsync(CancellationToken ct) => LockCoreAsync(exclusive: true, ct);

    // Shared lock for admissions: concurrent with other admissions, ordered against restrictive changes.
    public Task<GateSnapshot> LockSharedAsync(CancellationToken ct) => LockCoreAsync(exclusive: false, ct);

    private async Task<GateSnapshot> LockCoreAsync(bool exclusive, CancellationToken ct)
    {
        var (connection, transaction) = Current();
        await using var cmd = exclusive
            ? new NpgsqlCommand("SELECT state, generation, required_policy_revision FROM policy.security_gate WHERE gate_id = @id FOR UPDATE", connection, transaction)
            : new NpgsqlCommand("SELECT state, generation, required_policy_revision FROM policy.security_gate WHERE gate_id = @id FOR SHARE", connection, transaction);
        cmd.Parameters.AddWithValue("id", GateId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            throw new InvalidOperationException("Security gate row is missing.");
        }
        return new GateSnapshot(reader.GetString(0), reader.GetInt64(1), reader.IsDBNull(2) ? null : reader.GetString(2));
    }

    public async Task<long> LockAndAdvanceAsync(bool advance, string reason, CancellationToken ct)
    {
        var snapshot = await LockAsync(ct);
        if (!advance)
        {
            return snapshot.Generation;
        }
        var (connection, transaction) = Current();
        await using var cmd = new NpgsqlCommand(
            "UPDATE policy.security_gate SET generation = generation + 1, reason = @reason, updated_at = @now WHERE gate_id = @id RETURNING generation", connection, transaction);
        cmd.Parameters.AddWithValue("id", GateId);
        cmd.Parameters.AddWithValue("reason", reason);
        cmd.Parameters.AddWithValue("now", time.GetUtcNow());
        return (long)(await cmd.ExecuteScalarAsync(ct))!;
    }

    public async Task SetStateAsync(string state, string? requiredRevision, string reason, CancellationToken ct)
    {
        await LockAsync(ct);
        var (connection, transaction) = Current();
        await using var cmd = new NpgsqlCommand(
            "UPDATE policy.security_gate SET state = @state, required_policy_revision = @rev, generation = generation + 1, reason = @reason, updated_at = @now WHERE gate_id = @id", connection, transaction);
        cmd.Parameters.AddWithValue("id", GateId);
        cmd.Parameters.AddWithValue("state", state);
        cmd.Parameters.AddWithValue("rev", (object?)requiredRevision ?? DBNull.Value);
        cmd.Parameters.AddWithValue("reason", reason);
        cmd.Parameters.AddWithValue("now", time.GetUtcNow());
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private (NpgsqlConnection, NpgsqlTransaction) Current()
    {
        var tx = db.Database.CurrentTransaction ?? throw new InvalidOperationException("Gate operations require an open transaction.");
        return ((NpgsqlConnection)db.Database.GetDbConnection(), (NpgsqlTransaction)tx.GetDbTransaction());
    }
}
