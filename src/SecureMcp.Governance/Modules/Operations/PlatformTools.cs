// Platform-owned lifecycle tools offered to ordinary (non-Tasks) MCP clients (ADR-04.07 #9).
// They read or cancel the caller's OWN governed operations and never reach the Broker or a protected
// server. Possessing an operation id grants nothing: ownership is checked on every call.
using System.Text.Json;
using SecureMcp.Contracts.V1;

namespace SecureMcp.Governance.Modules.Operations;

public static class PlatformTools
{
    public const string GetStatus = "platform.get_operation_status";
    public const string Cancel = "platform.cancel_operation";

    private static readonly JsonElement OperationIdSchema = JsonDocument.Parse(
        """
        {"type":"object","properties":{"operationId":{"type":"string","minLength":36,"maxLength":36,"description":"Operation id returned by a previous governed call."}},"required":["operationId"],"additionalProperties":false}
        """).RootElement.Clone();

    public static IReadOnlyList<ExposedTool> Definitions { get; } =
    [
        new(GetStatus, "Get governed operation status",
            "Returns the authoritative status of one of your own governed operations (pending approval, completed, failed or uncertain). Does not execute anything.",
            OperationIdSchema, null, true, false, 1),
        new(Cancel, "Cancel a governed operation",
            "Requests cancellation of one of your own governed operations. If the operation was already dispatched, cancellation does not undo effects that may have occurred.",
            OperationIdSchema, null, false, false, 1),
    ];

    public static bool IsPlatformTool(string name) => name is GetStatus or Cancel;
}
