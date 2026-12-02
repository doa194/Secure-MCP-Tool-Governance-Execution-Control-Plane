// Maps the authoritative invocation record to client-facing projections (ordinary results and MCP Task
// state). Pending review and accepted work are never shown as success; a business failure or uncertain
// effect is a terminal tool error, not a protocol failure (ADR-04.07 #5, ADR-08.05 #12).
using System.Text.Json.Nodes;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Modules.Operations;

public static class OperationProjector
{
    public const long TaskTtlMs = 3_600_000;
    public const long TaskPollIntervalMs = 2_000;

    private static readonly HashSet<string> TerminalStates = ["denied", "completed", "failed", "uncertain", "rejected", "expired", "cancelled"];

    public static bool IsTerminal(Invocation i) => TerminalStates.Contains(i.State);

    public static ToolResultPayload? ResultPayload(Invocation i)
    {
        if (!IsTerminal(i))
        {
            return null;
        }
        var structured = new JsonObject
        {
            ["outcome"] = i.Outcome,
            ["operationId"] = i.InvocationId.ToString(),
            ["executionConfirmed"] = i.Effect == "confirmed_success",
            ["effect"] = i.Effect,
        };
        if (i.Result is not null)
        {
            structured["result"] = i.Result.DeepClone();
        }
        return new ToolResultPayload(structured, i.StatusMessage, i.State != "completed" || i.ResultIsError);
    }

    public static TaskProjection? Task(Invocation i)
    {
        if (i.TaskId is null)
        {
            return null;
        }
        var status = i.State switch
        {
            "cancelled" when i.Effect is "not_dispatched" or null => "cancelled",
            _ when IsTerminal(i) => "completed",
            _ => "working",
        };
        return new TaskProjection(i.TaskId, status, i.StatusMessage, i.CreatedAt, i.UpdatedAt, TaskTtlMs, TaskPollIntervalMs);
    }

    public static OperationStatusResponse Status(Invocation i) =>
        new(i.InvocationId, i.Outcome, i.State, i.Effect, i.StatusMessage, IsTerminal(i), ResultPayload(i), Task(i));

    public static InvocationResponse Response(Invocation i, string? reason = null) =>
        new(i.Outcome, i.InvocationId, reason, i.StatusMessage, ResultPayload(i), null, Task(i));
}
