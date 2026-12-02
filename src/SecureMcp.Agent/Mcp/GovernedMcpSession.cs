// The agent's controlled MCP adapter (ADR-05.03). It talks ONLY to the configured Gateway using the
// official SDK client; the human's access token and the delegation reference are attached as transport
// headers by application code, never by the model. Tool definitions are mapped deterministically to
// model function names (dots are not portable in function names, so "a.b" becomes "a__b" with collision
// checks), and every governed result is normalized into a typed outcome the controller can rely on.
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using ModelContextProtocol.Extensions.Tasks;
using ModelContextProtocol.Protocol;

namespace SecureMcp.Agent.Mcp;

public sealed record GovernedResult(string Outcome, string? OperationId, string Message, bool IsError, bool ExecutionConfirmed, JsonObject? Data, string? TaskId)
{
    public static GovernedResult FromCallToolResult(CallToolResult result)
    {
        var text = string.Join("\n", result.Content.OfType<TextContentBlock>().Select(t => t.Text));
        var structured = result.StructuredContent is { ValueKind: JsonValueKind.Object } s ? JsonNode.Parse(s.GetRawText())!.AsObject() : null;
        var outcome = structured?["outcome"]?.GetValue<string>() ?? (result.IsError == true ? "failed" : "completed");
        return new GovernedResult(outcome, structured?["operationId"]?.GetValue<string>(), text, result.IsError == true,
            structured?["executionConfirmed"]?.GetValue<bool>() == true, structured, null);
    }
}

public sealed class ToolCatalog
{
    private readonly Dictionary<string, Tool> _byFunction = new(StringComparer.Ordinal);

    public ToolCatalog(IEnumerable<Tool> tools)
    {
        foreach (var tool in tools)
        {
            var fn = ToFunctionName(tool.Name);
            if (!_byFunction.TryAdd(fn, tool))
            {
                // Two tools would map to the same function name: neither is offered (fail safe).
                _byFunction.Remove(fn);
            }
        }
    }

    public static string ToFunctionName(string toolName) => toolName.Replace(".", "__", StringComparison.Ordinal);

    public bool TryResolve(string functionName, out Tool tool) => _byFunction.TryGetValue(functionName, out tool!);

    public IReadOnlyList<AITool> Declarations => _byFunction.Select(p => (AITool)AIFunctionFactory.CreateDeclaration(p.Key, p.Value.Description, p.Value.InputSchema)).ToList();

    public int Count => _byFunction.Count;
}

public sealed class GovernedMcpSession(McpClient client) : IAsyncDisposable
{
    public static async Task<GovernedMcpSession> ConnectAsync(AgentSettings settings, string accessToken, string? delegationReference, HttpClient http,
        Func<ElicitRequestParams?, CancellationToken, ValueTask<ElicitResult>> elicitation, ILoggerFactory loggerFactory, CancellationToken ct)
    {
        var headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + accessToken };
        if (delegationReference is not null)
        {
            headers["X-SecureMcp-Delegation"] = delegationReference;
        }
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(settings.GatewayEndpoint),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = headers,
            MaxReconnectionAttempts = 0,
            Name = "governed-gateway",
        }, http, loggerFactory, ownsHttpClient: false);
        var client = await McpClient.CreateAsync(transport, new McpClientOptions
        {
            ProtocolVersion = "2026-07-28",
            ClientInfo = new Implementation { Name = "secure-mcp-demo-agent", Version = "1.0.0" },
            Capabilities = new ClientCapabilities { Elicitation = new ElicitationCapability() },
            Handlers = new McpClientHandlers { ElicitationHandler = elicitation },
        }, loggerFactory, ct);
        return new GovernedMcpSession(client);
    }

    public async Task<ToolCatalog> DiscoverAsync(CancellationToken ct)
    {
        var result = await client.ListToolsAsync(new ListToolsRequestParams(), ct);
        return new ToolCatalog(result.Tools);
    }

    // Mutating calls opt in to Tasks so long-running/approval-bound work returns a handle instead of
    // holding the connection; the server decides whether a task is created.
    public async Task<GovernedResult> InvokeAsync(Tool tool, JsonObject arguments, CancellationToken ct)
    {
        var request = new CallToolRequestParams
        {
            Name = tool.Name,
            Arguments = arguments.ToDictionary(p => p.Key, p => JsonSerializer.SerializeToElement(p.Value)),
        };
        if (tool.Annotations?.ReadOnlyHint == true)
        {
            return GovernedResult.FromCallToolResult(await client.CallToolAsync(request, ct));
        }
        var outcome = await client.CallToolAsTaskAsync(request, ct);
        if (outcome.IsTask && outcome.TaskCreated is { } task)
        {
            return new GovernedResult("accepted", null, task.StatusMessage ?? "Accepted as a governed task.", false, false, null, task.TaskId);
        }
        return GovernedResult.FromCallToolResult(outcome.Result!);
    }

    // Authorized polling of an existing task never re-submits the operation and needs no model call.
    public async Task<GovernedResult> PollTaskAsync(string taskId, CancellationToken ct)
    {
        var task = await client.GetTaskAsync(taskId, ct);
        return task switch
        {
            CompletedTaskResult done => GovernedResult.FromCallToolResult(done.Result.Deserialize<CallToolResult>(ModelContextProtocol.McpJsonUtilities.DefaultOptions)!) with { TaskId = taskId },
            CancelledTaskResult => new GovernedResult("cancelled", null, task.StatusMessage ?? "Cancelled.", true, false, null, taskId),
            _ => new GovernedResult("accepted", null, task.StatusMessage ?? "Working.", false, false, null, taskId),
        };
    }

    public ValueTask DisposeAsync() => client.DisposeAsync();
}
