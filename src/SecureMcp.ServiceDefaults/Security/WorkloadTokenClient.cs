// Acquires recipient-scoped machine access tokens with OAuth Client Credentials (ADR-06.02).
// Each recipient has its own Keycloak client scope that adds exactly one audience, so a token
// obtained for Governance can never be replayed against the Broker or Vault. Tokens live only in
// process memory, are refreshed before expiry and are attached per request (never as a shared
// default header). Failure to obtain a token fails the affected call; there is no fallback.
using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text.Json;

namespace SecureMcp.ServiceDefaults.Security;

public sealed class WorkloadTokenClient
{
    private readonly HttpClient _http;
    private readonly IdentityOptions _identity;
    private readonly string _clientSecret;
    private readonly TimeProvider _time;
    private readonly ConcurrentDictionary<string, CachedToken> _cache = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _gate = new(1, 1);

    private sealed record CachedToken(string Value, DateTimeOffset ExpiresAt);

    public WorkloadTokenClient(HttpClient http, IdentityOptions identity, TimeProvider time)
    {
        _http = http;
        _identity = identity;
        _time = time;
        _clientSecret = SecretFiles.ReadRequired(identity.ClientSecretFile, "workload client secret");
    }

    // recipientScope is a Keycloak client scope name such as "aud-governance-service".
    public async Task<string> GetTokenAsync(string recipientScope, CancellationToken ct)
    {
        if (_cache.TryGetValue(recipientScope, out var cached) && cached.ExpiresAt - _time.GetUtcNow() > TimeSpan.FromSeconds(30))
        {
            return cached.Value;
        }
        await _gate.WaitAsync(ct);
        try
        {
            if (_cache.TryGetValue(recipientScope, out cached) && cached.ExpiresAt - _time.GetUtcNow() > TimeSpan.FromSeconds(30))
            {
                return cached.Value;
            }
            using var request = new HttpRequestMessage(HttpMethod.Post, _identity.TokenEndpoint)
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["scope"] = recipientScope,
                }),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(
                Uri.EscapeDataString(_identity.ClientId!) + ":" + Uri.EscapeDataString(_clientSecret))));
            using var response = await _http.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                // The response body may echo request details; log only the status code.
                throw new WorkloadTokenException($"Token endpoint returned {(int)response.StatusCode}.");
            }
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var token = doc.RootElement.GetProperty("access_token").GetString() ?? throw new WorkloadTokenException("Token response had no access_token.");
            var lifetime = doc.RootElement.TryGetProperty("expires_in", out var exp) ? exp.GetInt32() : 60;
            var entry = new CachedToken(token, _time.GetUtcNow().AddSeconds(lifetime));
            _cache[recipientScope] = entry;
            return entry.Value;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Invalidate(string recipientScope) => _cache.TryRemove(recipientScope, out _);
}

public sealed class WorkloadTokenException(string message) : Exception(message);
