// The Gateway's explicit MCP feature/version profile (ADR-04.02, ADR-04.06-04.08, ADR-13.03).
// Supported revisions: 2026-07-28 (primary) and 2025-11-25 (bounded compatibility). Anything else is
// negotiated down or rejected. Tasks and MRTR are offered only on 2026-07-28 and only to clients that
// declare the capability on the request itself; capability declarations are technical, never authority.
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace SecureMcp.Gateway.Mcp;

public static class ProtocolProfile
{
    public const string Primary = "2026-07-28";
    public const string Legacy = "2025-11-25";
    public const string TasksExtension = "io.modelcontextprotocol/tasks";
    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal) { Primary, Legacy };

    public static string? HeaderVersion(HttpContext? http) => http?.Request.Headers["MCP-Protocol-Version"].FirstOrDefault();

    public static bool IsModern(HttpContext? http) => HeaderVersion(http) == Primary;

    // Tasks opt-in is per request: _meta["io.modelcontextprotocol/clientCapabilities"].extensions[tasks].
    public static bool ClientDeclaresTasks(RequestParams? parameters, HttpContext? http)
    {
        if (!IsModern(http))
        {
            return false;
        }
        var caps = parameters?.Meta?[MetaKeys.ClientCapabilities] as JsonObject;
        return caps?["extensions"] is JsonObject ext && ext.ContainsKey(TasksExtension);
    }

    // MRTR clarification requires the modern revision, SDK MRTR support and declared form elicitation.
    public static bool ClientSupportsClarification(McpServer server, RequestParams? parameters, HttpContext? http)
    {
        if (!IsModern(http) || !server.IsMrtrSupported)
        {
            return false;
        }
        var caps = parameters?.Meta?[MetaKeys.ClientCapabilities] as JsonObject;
        return caps?["elicitation"] is JsonObject || server.ClientCapabilities?.Elicitation is not null;
    }
}
