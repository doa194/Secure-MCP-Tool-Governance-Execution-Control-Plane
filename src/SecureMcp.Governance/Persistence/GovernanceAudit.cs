// Writes mandatory security evidence into the Governance-owned tamper-evident audit stream.
// Evidence is appended inside the SAME database transaction as the security transition it describes,
// so either both commit or neither does (ADR-12.04 class 1). The runtime role cannot INSERT/UPDATE the
// audit tables directly: it can only call two SECURITY DEFINER functions that lock the stream head and
// append the next linked event. Event bodies are minimized: references and classifications, no secrets.
using System.Diagnostics;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using SecureMcp.Contracts.Audit;

namespace SecureMcp.Governance.Persistence;

public sealed record AuditEvent(string EventType, string Outcome, JsonObject Details)
{
    public string? ReasonCode { get; init; }
    public Guid? InvocationId { get; init; }
    public Guid? ApprovalId { get; init; }
    public Guid? AuthorityId { get; init; }
    public Guid? ExecutionId { get; init; }
    public string? ActorType { get; init; }
    public string? ActorRef { get; init; }
    public string? IntentDigest { get; init; }
    public string? PolicyRevision { get; init; }
}

public sealed class GovernanceAudit(GovernanceDbContext db, TimeProvider time)
{
    public const string StreamId = "governance-audit";

    // Must be called while a transaction is open on db.Database; throws if evidence cannot be written,
    // which makes the caller roll back the corresponding transition.
    public async Task AppendAsync(AuditEvent evt, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Audit evidence must be appended inside the transition transaction.");
        }
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        var transaction = (NpgsqlTransaction)db.Database.CurrentTransaction.GetDbTransaction();

        long headSequence;
        string headHash;
        await using (var lockCmd = new NpgsqlCommand("SELECT out_sequence, out_head_hash FROM governance.lock_audit_head(@stream)", connection, transaction))
        {
            lockCmd.Parameters.AddWithValue("stream", StreamId);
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
        var sequence = headSequence + 1;
        var body = BuildBody(evt, eventId, now);
        var hash = AuditChain.ComputeEventHash(StreamId, sequence, headHash, body);

        await using var append = new NpgsqlCommand(
            "SELECT governance.append_audit_event(@stream, @seq, @id, @type, @occurred, @body::jsonb, @prev, @hash)", connection, transaction);
        append.Parameters.AddWithValue("stream", StreamId);
        append.Parameters.AddWithValue("seq", sequence);
        append.Parameters.AddWithValue("id", eventId);
        append.Parameters.AddWithValue("type", evt.EventType);
        append.Parameters.AddWithValue("occurred", now);
        append.Parameters.AddWithValue("body", body.ToJsonString());
        append.Parameters.AddWithValue("prev", headHash);
        append.Parameters.AddWithValue("hash", hash);
        await append.ExecuteNonQueryAsync(ct);
    }

    // Standalone evidence (class 2): opens its own short transaction when there is no state transition.
    public async Task AppendStandaloneAsync(AuditEvent evt, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await AppendAsync(evt, ct);
        await tx.CommitAsync(ct);
    }

    private static JsonObject BuildBody(AuditEvent evt, Guid eventId, DateTimeOffset now)
    {
        var activity = Activity.Current;
        return new JsonObject
        {
            ["schemaVersion"] = 1,
            ["eventId"] = eventId.ToString("D"),
            ["eventType"] = evt.EventType,
            ["producer"] = "governance-service",
            ["occurredAtUtc"] = now.UtcDateTime.ToString("O"),
            ["outcome"] = evt.Outcome,
            ["reasonCode"] = evt.ReasonCode,
            ["actor"] = new JsonObject { ["type"] = evt.ActorType, ["ref"] = evt.ActorRef },
            ["operation"] = new JsonObject
            {
                ["invocationId"] = evt.InvocationId?.ToString("D"),
                ["approvalId"] = evt.ApprovalId?.ToString("D"),
                ["authorityId"] = evt.AuthorityId?.ToString("D"),
                ["executionId"] = evt.ExecutionId?.ToString("D"),
                ["intentDigest"] = evt.IntentDigest,
                ["policyRevision"] = evt.PolicyRevision,
            },
            ["details"] = evt.Details.DeepClone(),
            ["correlation"] = new JsonObject { ["traceId"] = activity?.TraceId.ToHexString() },
        };
    }
}
