// Broker-owned MCP client integration with enrolled protected servers (ADR-04.01 #4, ADR-08.03 #10).
// A fresh SDK client is created per dispatch so a credential header is attached ONLY to that request
// context (no shared mutable credential state); the underlying HTTP connections are pooled safely.
// The endpoint comes from trusted Broker configuration, redirects are disabled, SDK reconnection retries
// are disabled (no hidden retries of protected calls), and every response is classified from evidence:
// a timeout or broken connection after sending is "unknown", never success or failure.
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using SecureMcp.Broker.Credentials;
using SecureMcp.Broker.Infrastructure;
using SecureMcp.Contracts.V1;

namespace SecureMcp.Broker.Upstream;

public sealed record UpstreamObservation(string Effect, JsonObject? Structured, bool IsError, string? ErrorCategory, bool ProtocolValid);

public sealed class ProtectedMcpInvoker(IHttpClientFactory httpFactory, BrokerSettings settings, ILoggerFactory loggerFactory)
{
    public const string HttpClientName = "protected-upstream";
    private static readonly JsonElement EmptyObjectSchema = JsonDocument.Parse("""{"type":"object"}""").RootElement.Clone();

    public async Task<UpstreamObservation> CallToolAsync(string serverId, string upstreamTool, JsonObject upstreamArguments, ScopedCredential credential, CancellationToken ct)
    {
        var upstream = settings.Upstreams[serverId];
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(upstream.TimeoutSeconds));
        var sent = false;
        try
        {
            await using var client = await ConnectAsync(serverId, credential, cts.Token);
            // The approved upstream contracts carry no header-mapped parameters; registering the tool name
            // tells the SDK so it does not try to discover them with an extra tools/list round trip.
            client.AddKnownTools([new Tool { Name = upstreamTool, InputSchema = EmptyObjectSchema }]);
            var arguments = upstreamArguments.ToDictionary(p => p.Key, p => JsonSerializer.SerializeToElement(p.Value));
            sent = true;
            var result = await client.CallToolAsync(new CallToolRequestParams { Name = upstreamTool, Arguments = arguments }, cts.Token);
            var structured = result.StructuredContent is { ValueKind: JsonValueKind.Object } element ? JsonNode.Parse(element.GetRawText())!.AsObject() : null;
            if (structured is null)
            {
                // Approved contracts require structured output; a missing one cannot establish the effect.
                return new UpstreamObservation(EffectClassification.Unknown, null, result.IsError == true, "RESULT_CONTRACT_INVALID", false);
            }
            // The approved result adapter: protected servers report "effect": "applied" | "none" | "partial".
            var reported = structured["effect"]?.GetValue<string>();
            if (result.IsError == true)
            {
                return new UpstreamObservation(reported == "none" ? EffectClassification.ConfirmedNoEffect : EffectClassification.Unknown, structured, true, structured["errorCode"]?.GetValue<string>() ?? "UPSTREAM_ERROR", true);
            }
            return reported is "applied" or "none"
                ? new UpstreamObservation(EffectClassification.ConfirmedSuccess, structured, false, null, true)
                : new UpstreamObservation(EffectClassification.Unknown, structured, false, "RESULT_CONTRACT_INVALID", false);
        }
        catch (McpProtocolException ex) when (ex.ErrorCode is McpErrorCode.InvalidParams or McpErrorCode.MethodNotFound or McpErrorCode.InvalidRequest)
        {
            // The server rejected the request at protocol level, before any tool logic ran.
            return new UpstreamObservation(EffectClassification.ConfirmedNoEffect, null, true, "UPSTREAM_PROTOCOL_REJECTED", true);
        }
        catch (Exception ex) when (!sent && !ct.IsCancellationRequested && (IsConnectFailure(ex) || ex is OperationCanceledException or HttpRequestException or McpException or IOException))
        {
            // Failure while connecting/negotiating: the tools/call request was never sent.
            return new UpstreamObservation(EffectClassification.ConfirmedNoEffect, null, true, "UPSTREAM_UNREACHABLE", true);
        }
        catch (Exception ex) when (ex is OperationCanceledException or HttpRequestException or McpException or IOException)
        {
            if (ct.IsCancellationRequested && !cts.IsCancellationRequested)
            {
                throw;
            }
            // Request may have been delivered and applied: preserve uncertainty.
            return new UpstreamObservation(EffectClassification.Unknown, null, true, ex is OperationCanceledException ? "UPSTREAM_TIMEOUT" : "UPSTREAM_RESPONSE_LOST", false);
        }
    }

    public async Task<IReadOnlyList<Tool>> ListToolsAsync(string serverId, ScopedCredential credential, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(settings.Upstreams[serverId].TimeoutSeconds));
        await using var client = await ConnectAsync(serverId, credential, cts.Token);
        var result = await client.ListToolsAsync(new ListToolsRequestParams(), cts.Token);
        return result.Tools.Take(50).ToList();
    }

    private async Task<McpClient> ConnectAsync(string serverId, ScopedCredential credential, CancellationToken ct)
    {
        var upstream = settings.Upstreams[serverId];
        var headers = new Dictionary<string, string>();
        if (credential.Delivery == "bearer")
        {
            headers["Authorization"] = VaultCredentialProvider.BearerFor(credential).ToString();
        }
        else
        {
            headers["X-Target-Credential"] = VaultCredentialProvider.TargetCredentialHeader(credential);
        }
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(upstream.Endpoint),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = headers,
            MaxReconnectionAttempts = 0,
            ConnectionTimeout = TimeSpan.FromSeconds(5),
            Name = serverId,
        }, httpFactory.CreateClient(HttpClientName), loggerFactory, ownsHttpClient: false);
        return await McpClient.CreateAsync(transport, new McpClientOptions
        {
            ProtocolVersion = upstream.ProtocolVersion,
            ClientInfo = new Implementation { Name = "secure-mcp-broker", Version = "1.0.0" },
        }, loggerFactory, ct);
    }

    private static bool IsConnectFailure(Exception ex) =>
        ex is HttpRequestException { InnerException: SocketException { SocketErrorCode: SocketError.ConnectionRefused or SocketError.HostNotFound or SocketError.HostUnreachable or SocketError.NetworkUnreachable } };
}
