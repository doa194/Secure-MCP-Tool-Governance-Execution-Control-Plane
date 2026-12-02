// Broker-owned tamper-evident audit stream ("broker-audit"). Same contract as Governance's stream:
// evidence is appended inside the transaction of the transition it describes, through SECURITY DEFINER
// functions only, so the Broker runtime role cannot rewrite or delete history. Bodies are minimized.
using System.Diagnostics;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using SecureMcp.Contracts.Audit;

namespace SecureMcp.Broker.Persistence;

public sealed record BrokerEvent(string EventType, string Outcome, Guid? ExecutionId, Guid? InvocationId)
{
    public string? ReasonCode { get; init; }
    public Guid? AuthorityId { get; init; }
    public Guid? AttemptId { get; init; }
    public string? IntentDigest { get; init; }
    public JsonObject? Details { get; init; }
}

public sealed class BrokerAudit(BrokerDbContext db, TimeProvider time)
{
    public const string StreamId = "broker-audit";

    public async Task AppendAsync(BrokerEvent evt, CancellationToken ct)
    {
        var tx = db.Database.CurrentTransaction ?? throw new InvalidOperationException("Audit evidence must be appended inside the transition transaction.");
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        var transaction = (NpgsqlTransaction)tx.GetDbTransaction();
        long headSequence;
        string headHash;
        await using (var lockCmd = new NpgsqlCommand("SELECT out_sequence, out_head_hash FROM execution.lock_audit_head(@s)", connection, transaction))
        {
            lockCmd.Parameters.AddWithValue("s", StreamId);
            await using var reader = await lockCmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
            {
                throw new InvalidOperationException("Audit stream head is missing.");
            }
            headSequence = reader.GetInt64(0);
            headHash = reader.GetString(1);
        }
        var now = time.GetUtcNow();
        var eventId = Guid.NewGuid();
        var body = new JsonObject
        {
            ["schemaVersion"] = 1,
            ["eventId"] = eventId.ToString("D"),
            ["eventType"] = evt.EventType,
            ["producer"] = "execution-broker",
            ["occurredAtUtc"] = now.UtcDateTime.ToString("O"),
            ["outcome"] = evt.Outcome,
            ["reasonCode"] = evt.ReasonCode,
            ["operation"] = new JsonObject
            {
                ["invocationId"] = evt.InvocationId?.ToString("D"),
                ["executionId"] = evt.ExecutionId?.ToString("D"),
                ["authorityId"] = evt.AuthorityId?.ToString("D"),
                ["attemptId"] = evt.AttemptId?.ToString("D"),
                ["intentDigest"] = evt.IntentDigest,
            },
            ["details"] = evt.Details?.DeepClone() ?? new JsonObject(),
            ["correlation"] = new JsonObject { ["traceId"] = Activity.Current?.TraceId.ToHexString() },
        };
        var sequence = headSequence + 1;
        var hash = AuditChain.ComputeEventHash(StreamId, sequence, headHash, body);
        await using var append = new NpgsqlCommand("SELECT execution.append_audit_event(@s, @q, @id, @t, @o, @b::jsonb, @p, @h)", connection, transaction);
        append.Parameters.AddWithValue("s", StreamId);
        append.Parameters.AddWithValue("q", sequence);
        append.Parameters.AddWithValue("id", eventId);
        append.Parameters.AddWithValue("t", evt.EventType);
        append.Parameters.AddWithValue("o", now);
        append.Parameters.AddWithValue("b", body.ToJsonString());
        append.Parameters.AddWithValue("p", headHash);
        append.Parameters.AddWithValue("h", hash);
        await append.ExecuteNonQueryAsync(ct);
    }
}
