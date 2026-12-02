// Human sign-in for the containerized agent using the OAuth Device Authorization Grant against Keycloak
// (the accepted optional CLI-oriented mechanism, ADR-06.01 #3). The human approves in their own browser;
// the agent never sees a password. Tokens stay in process memory only (no offline tokens, no files) and are
// never placed in model context. Logout clears them together with all identity-bound agent state.
using System.Text.Json;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Agent.Identity;

public sealed class DeviceLogin(HttpClient http, AgentSettings settings)
{
    private readonly string _secret = SecretFiles.ReadRequired(settings.ClientSecretFile, "agent client secret");
    private string? _accessToken;
    private string? _refreshToken;
    private DateTimeOffset _expires;

    public bool SignedIn => _accessToken is not null;

    public async Task SignInAsync(Action<string, string> showCode, CancellationToken ct)
    {
        using var start = await http.PostAsync(settings.DeviceEndpoint, Form(new() { ["client_id"] = settings.ClientId, ["client_secret"] = _secret, ["scope"] = "openid" }), ct);
        start.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await start.Content.ReadAsStringAsync(ct));
        var deviceCode = doc.RootElement.GetProperty("device_code").GetString()!;
        var interval = doc.RootElement.TryGetProperty("interval", out var i) ? i.GetInt32() : 5;
        showCode(doc.RootElement.GetProperty("verification_uri_complete").GetString()!, doc.RootElement.GetProperty("user_code").GetString()!);
        var deadline = DateTimeOffset.UtcNow.AddSeconds(doc.RootElement.GetProperty("expires_in").GetInt32());
        while (DateTimeOffset.UtcNow < deadline)
        {
            await Task.Delay(TimeSpan.FromSeconds(interval), ct);
            using var poll = await http.PostAsync(settings.TokenEndpoint, Form(new()
            {
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code", ["device_code"] = deviceCode,
                ["client_id"] = settings.ClientId, ["client_secret"] = _secret,
            }), ct);
            if (poll.IsSuccessStatusCode)
            {
                Store(await poll.Content.ReadAsStringAsync(ct));
                return;
            }
        }
        throw new InvalidOperationException("Device sign-in timed out.");
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        if (_accessToken is null)
        {
            throw new InvalidOperationException("Not signed in.");
        }
        if (_expires - DateTimeOffset.UtcNow > TimeSpan.FromSeconds(30) || _refreshToken is null)
        {
            return _accessToken;
        }
        using var refresh = await http.PostAsync(settings.TokenEndpoint, Form(new()
        {
            ["grant_type"] = "refresh_token", ["refresh_token"] = _refreshToken, ["client_id"] = settings.ClientId, ["client_secret"] = _secret,
        }), ct);
        if (!refresh.IsSuccessStatusCode)
        {
            SignOut();
            throw new InvalidOperationException("Session ended; please sign in again.");
        }
        Store(await refresh.Content.ReadAsStringAsync(ct));
        return _accessToken!;
    }

    public void SignOut()
    {
        _accessToken = null;
        _refreshToken = null;
    }

    private void Store(string json)
    {
        using var doc = JsonDocument.Parse(json);
        _accessToken = doc.RootElement.GetProperty("access_token").GetString();
        _refreshToken = doc.RootElement.TryGetProperty("refresh_token", out var r) ? r.GetString() : null;
        _expires = DateTimeOffset.UtcNow.AddSeconds(doc.RootElement.GetProperty("expires_in").GetInt32());
    }

    private static FormUrlEncodedContent Form(Dictionary<string, string> values) => new(values);
}
