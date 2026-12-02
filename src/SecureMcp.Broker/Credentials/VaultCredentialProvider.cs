// Broker-only credential integration with Vault (ADR-09.01/09.02).
// Authentication: the Broker obtains a Keycloak token whose ONLY audience is "vault" and logs in to
// Vault's JWT auth method with the dedicated "execution-broker" role; the resulting Vault token stays in
// process memory and is renewed by re-login. Acquisition: credentials are read just in time for one
// execution from the TRUSTED profile (never from caller input). Dynamic database credentials carry a lease
// that is recorded before use and revoked afterwards; cleanup is tracked separately from the effect.
// Credential values never enter logs, traces, the database or results.
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using SecureMcp.Broker.Infrastructure;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Broker.Credentials;

// Holds a credential for exactly one dispatch. ToString is overridden so it cannot leak by accident.
public sealed class ScopedCredential(string profileId, string delivery, string secret, string? leaseId, DateTimeOffset expiresAt)
{
    public string ProfileId { get; } = profileId;
    public string Delivery { get; } = delivery;
    public string? LeaseId { get; } = leaseId;
    public DateTimeOffset ExpiresAt { get; } = expiresAt;
    internal string Secret { get; } = secret;
    public override string ToString() => $"ScopedCredential({ProfileId}, [redacted])";
}

public enum CredentialStatus
{
    Acquired,
    ProfileRejected,
    Unavailable,
}

public sealed class VaultCredentialProvider(HttpClient http, WorkloadTokenClient tokens, BrokerSettings settings, TimeProvider time, ILogger<VaultCredentialProvider> logger)
{
    private string? _vaultToken;
    private DateTimeOffset _vaultTokenExpiry;
    private readonly SemaphoreSlim _loginGate = new(1, 1);

    public async Task<(CredentialStatus Status, ScopedCredential? Credential)> AcquireAsync(string profileId, string routeServerId, CancellationToken ct)
    {
        // The profile must exist in TRUSTED Broker configuration and be meant for this exact recipient.
        if (!settings.CredentialProfiles.TryGetValue(profileId, out var profile) || profile.Recipient != routeServerId)
        {
            return (CredentialStatus.ProfileRejected, null);
        }
        try
        {
            var token = await GetVaultTokenAsync(ct);
            if (profile.Type == "vault-kv-v2")
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"{settings.VaultAddress.TrimEnd('/')}/v1/{profile.Path}");
                request.Headers.Add("X-Vault-Token", token);
                using var response = await http.SendAsync(request, ct);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("Vault KV read for profile {Profile} returned {Status}", profileId, (int)response.StatusCode);
                    return (CredentialStatus.Unavailable, null);
                }
                var body = await response.Content.ReadFromJsonAsync<JsonObject>(ct);
                var secret = body?["data"]?["data"]?[profile.Field]?.GetValue<string>();
                return secret is null ? (CredentialStatus.Unavailable, null)
                    : (CredentialStatus.Acquired, new ScopedCredential(profileId, profile.Delivery, secret, null, time.GetUtcNow().AddMinutes(5)));
            }
            if (profile.Type == "vault-database")
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, $"{settings.VaultAddress.TrimEnd('/')}/v1/database/creds/{profile.Role}");
                request.Headers.Add("X-Vault-Token", token);
                using var response = await http.SendAsync(request, ct);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("Vault dynamic credential for profile {Profile} returned {Status}", profileId, (int)response.StatusCode);
                    return (CredentialStatus.Unavailable, null);
                }
                var body = await response.Content.ReadFromJsonAsync<JsonObject>(ct);
                var user = body?["data"]?["username"]?.GetValue<string>();
                var password = body?["data"]?["password"]?.GetValue<string>();
                var lease = body?["lease_id"]?.GetValue<string>();
                var duration = body?["lease_duration"]?.GetValue<int>() ?? 0;
                if (user is null || password is null || lease is null)
                {
                    return (CredentialStatus.Unavailable, null);
                }
                return (CredentialStatus.Acquired, new ScopedCredential(profileId, profile.Delivery, $"{user}:{password}", lease, time.GetUtcNow().AddSeconds(duration)));
            }
            return (CredentialStatus.ProfileRejected, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or WorkloadTokenException or InvalidOperationException)
        {
            if (ct.IsCancellationRequested)
            {
                throw;
            }
            logger.LogWarning("Vault unavailable for profile {Profile}: {ErrorType}", profileId, ex.GetType().Name);
            return (CredentialStatus.Unavailable, null);
        }
    }

    // Requests lease revocation. Returns false when revocation could not be confirmed (cleanup stays pending).
    public async Task<bool> RevokeLeaseAsync(string leaseId, CancellationToken ct)
    {
        try
        {
            var token = await GetVaultTokenAsync(ct);
            // Path-scoped revocation endpoint: the Vault policy allows it only under the Broker's own roles.
            using var request = new HttpRequestMessage(HttpMethod.Put, $"{settings.VaultAddress.TrimEnd('/')}/v1/sys/leases/revoke/{leaseId}");
            request.Headers.Add("X-Vault-Token", token);
            using var response = await http.SendAsync(request, ct);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or WorkloadTokenException)
        {
            if (ct.IsCancellationRequested)
            {
                throw;
            }
            return false;
        }
    }

    public async Task<bool> IsReadyAsync(CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync($"{settings.VaultAddress.TrimEnd('/')}/v1/sys/health", ct);
            // 200 = initialized, unsealed and active. Sealed (503) or uninitialized (501) is not ready.
            return response.StatusCode == System.Net.HttpStatusCode.OK;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    private async Task<string> GetVaultTokenAsync(CancellationToken ct)
    {
        if (_vaultToken is not null && _vaultTokenExpiry - time.GetUtcNow() > TimeSpan.FromSeconds(30))
        {
            return _vaultToken;
        }
        await _loginGate.WaitAsync(ct);
        try
        {
            if (_vaultToken is not null && _vaultTokenExpiry - time.GetUtcNow() > TimeSpan.FromSeconds(30))
            {
                return _vaultToken;
            }
            // A dedicated Keycloak token with audience "vault" only; it is presented to Vault and nothing else.
            var jwt = await tokens.GetTokenAsync(settings.VaultScope, ct);
            using var response = await http.PostAsJsonAsync($"{settings.VaultAddress.TrimEnd('/')}/v1/auth/jwt/login", new { role = settings.VaultRole, jwt }, ct);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Vault login failed with {(int)response.StatusCode}.");
            }
            var body = await response.Content.ReadFromJsonAsync<JsonObject>(ct);
            _vaultToken = body?["auth"]?["client_token"]?.GetValue<string>() ?? throw new InvalidOperationException("Vault login returned no token.");
            _vaultTokenExpiry = time.GetUtcNow().AddSeconds(body["auth"]?["lease_duration"]?.GetValue<int>() ?? 60);
            return _vaultToken;
        }
        finally
        {
            _loginGate.Release();
        }
    }

    public static AuthenticationHeaderValue BearerFor(ScopedCredential credential) => new("Bearer", credential.Secret);

    public static string TargetCredentialHeader(ScopedCredential credential) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(credential.Secret));
}
