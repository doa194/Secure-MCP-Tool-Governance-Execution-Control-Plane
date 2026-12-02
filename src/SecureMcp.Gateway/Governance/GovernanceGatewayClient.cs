// Gateway -> Governance contract client. Every call carries two credentials:
//  * the Gateway's own workload token (audience governance-service) for interface authorization, and
//  * a SUBJECT-EVIDENCE token: the caller's access token exchanged at Keycloak (RFC 8693 / Keycloak
//    standard token exchange) for a token whose audience is Governance. The original user token is never
//    forwarded; Governance learns the human subject only from Keycloak-signed evidence (ADR-06.03).
// Exchanged tokens are cached in memory per original token (bounded) until shortly before expiry.
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SecureMcp.Contracts.V1;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Gateway.Governance;

public sealed class GatewaySettings
{
    public const string SectionName = "Gateway";
    public string GovernanceBaseUrl { get; init; } = "";
    public string GovernanceScope { get; init; } = "aud-governance-service";
    public string GovernanceAudience { get; init; } = "governance-service";
    public string PublicResource { get; init; } = "https://localhost:8443/mcp";
    public int InvocationTimeoutSeconds { get; init; } = 40;
    public string[] AllowedOrigins { get; init; } = [];
}

public enum GovernanceCallStatus
{
    Ok,
    NotFound,
    Unauthorized,
    Unavailable,
}

public sealed class SubjectTokenExchanger(HttpClient http, IdentityOptions identity, GatewaySettings settings, TimeProvider time, ILogger<SubjectTokenExchanger> logger)
{
    private readonly string _secret = SecretFiles.ReadRequired(identity.ClientSecretFile, "gateway client secret");
    private readonly ConcurrentDictionary<string, (string Token, DateTimeOffset Expires)> _cache = new(StringComparer.Ordinal);

    public async Task<string?> ExchangeAsync(string subjectToken, CancellationToken ct)
    {
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(subjectToken)));
        if (_cache.TryGetValue(key, out var cached) && cached.Expires - time.GetUtcNow() > TimeSpan.FromSeconds(20))
        {
            return cached.Token;
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, identity.TokenEndpoint)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:token-exchange",
                ["subject_token"] = subjectToken,
                ["subject_token_type"] = "urn:ietf:params:oauth:token-type:access_token",
                ["requested_token_type"] = "urn:ietf:params:oauth:token-type:access_token",
                ["audience"] = settings.GovernanceAudience,
                // Keycloak only grants an audience that is reachable through a scope the exchanging client
                // requested, so the recipient-scoped audience scope is requested explicitly.
                ["scope"] = settings.GovernanceScope,
            }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(
            Uri.EscapeDataString(identity.ClientId!) + ":" + Uri.EscapeDataString(_secret))));
        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            // Keycloak refuses exchange for disabled users or ended sessions: no evidence, no access.
            // Only the OAuth error code is logged, never token material.
            var error = await ReadOAuthErrorAsync(response, ct);
            logger.LogWarning("Subject token exchange refused: HTTP {Status} {OAuthError}", (int)response.StatusCode, error);
            return null;
        }
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var token = doc.RootElement.GetProperty("access_token").GetString()!;
        var expires = time.GetUtcNow().AddSeconds(doc.RootElement.TryGetProperty("expires_in", out var e) ? e.GetInt32() : 60);
        if (_cache.Count > 5000)
        {
            _cache.Clear(); // bounded memory; entries are cheap to recreate
        }
        _cache[key] = (token, expires);
        return token;
    }

    private static async Task<string> ReadOAuthErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            return doc.RootElement.TryGetProperty("error", out var e) ? e.GetString() ?? "unknown" : "unknown";
        }
        catch (JsonException)
        {
            return "unparseable";
        }
    }
}

public sealed class GovernanceGatewayClient(HttpClient http, WorkloadTokenClient workloadTokens, SubjectTokenExchanger exchanger, GatewaySettings settings, ILogger<GovernanceGatewayClient> logger)
{
    public Task<(GovernanceCallStatus, DiscoveryResponse?)> DiscoverAsync(string userToken, DiscoveryRequest request, CancellationToken ct) =>
        PostAsync<DiscoveryResponse>(ContractRoutes.Discovery, userToken, request, ct);

    public Task<(GovernanceCallStatus, InvocationResponse?)> InvokeAsync(string userToken, InvocationRequest request, CancellationToken ct) =>
        PostAsync<InvocationResponse>(ContractRoutes.Invocations, userToken, request, ct, TimeSpan.FromSeconds(settings.InvocationTimeoutSeconds));

    public Task<(GovernanceCallStatus, OperationStatusResponse?)> StatusAsync(string userToken, OperationStatusRequest request, CancellationToken ct) =>
        PostAsync<OperationStatusResponse>(ContractRoutes.OperationStatus, userToken, request, ct);

    public Task<(GovernanceCallStatus, OperationCancelResponse?)> CancelAsync(string userToken, OperationCancelRequest request, CancellationToken ct) =>
        PostAsync<OperationCancelResponse>(ContractRoutes.OperationCancel, userToken, request, ct);

    public Task<(GovernanceCallStatus, ResourceReadResponse?)> ReadResourceAsync(string userToken, ResourceReadRequest request, CancellationToken ct) =>
        PostAsync<ResourceReadResponse>(ContractRoutes.ResourceRead, userToken, request, ct);

    public async Task ReportEvidenceAsync(GatewayEvidenceRequest evidence, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, settings.GovernanceBaseUrl.TrimEnd('/') + ContractRoutes.GatewayEvidence) { Content = JsonContent.Create(evidence) };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await workloadTokens.GetTokenAsync(settings.GovernanceScope, ct));
            using var _ = await http.SendAsync(request, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or WorkloadTokenException)
        {
            logger.LogWarning("Gateway evidence could not be delivered: {ErrorType}", ex.GetType().Name);
        }
    }

    private async Task<(GovernanceCallStatus, T?)> PostAsync<T>(string path, string userToken, object body, CancellationToken ct, TimeSpan? timeout = null) where T : class
    {
        try
        {
            var subjectEvidence = await exchanger.ExchangeAsync(userToken, ct);
            if (subjectEvidence is null)
            {
                return (GovernanceCallStatus.Unauthorized, null);
            }
            using var request = new HttpRequestMessage(HttpMethod.Post, settings.GovernanceBaseUrl.TrimEnd('/') + path) { Content = JsonContent.Create(body, body.GetType()) };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await workloadTokens.GetTokenAsync(settings.GovernanceScope, ct));
            request.Headers.Add("X-Subject-Token", subjectEvidence);
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(timeout ?? TimeSpan.FromSeconds(10));
            using var response = await http.SendAsync(request, cts.Token);
            return response.StatusCode switch
            {
                HttpStatusCode.OK => (GovernanceCallStatus.Ok, await response.Content.ReadFromJsonAsync<T>(cts.Token)),
                HttpStatusCode.NotFound => (GovernanceCallStatus.NotFound, null),
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => (GovernanceCallStatus.Unauthorized, null),
                _ => (GovernanceCallStatus.Unavailable, null),
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or WorkloadTokenException or JsonException)
        {
            if (ct.IsCancellationRequested)
            {
                throw;
            }
            logger.LogWarning("Governance call {Path} unavailable: {ErrorType}", path, ex.GetType().Name);
            return (GovernanceCallStatus.Unavailable, null);
        }
    }
}
