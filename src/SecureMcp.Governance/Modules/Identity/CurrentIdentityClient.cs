// Authoritative current-identity checks against Keycloak (ADR-06.04 #6/#7).
// Used at human review, deferred dispatch and other security-critical transitions so that an account
// disabled or stripped of roles after its token was issued cannot keep progressing work.
// The Governance workload holds only the narrow realm-management "view-users" permission.
// There is deliberately no positive cache: every security-critical check asks Keycloak.
using System.Net.Http.Headers;
using System.Text.Json;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Governance.Modules.Identity;

public sealed record CurrentIdentity(bool Exists, bool Enabled, string PrincipalType, IReadOnlySet<string> Roles);

public enum CurrentIdentityStatus
{
    Established,
    Unavailable,
}

public sealed class KeycloakAdminOptions
{
    public const string SectionName = "KeycloakAdmin";
    public string BaseUrl { get; init; } = "";
    public string Realm { get; init; } = "secure-mcp";
    public string ReadScope { get; init; } = "keycloak-user-read kc-admin-api";
}

public sealed class CurrentIdentityClient(HttpClient http, WorkloadTokenClient tokens, KeycloakAdminOptions options, ILogger<CurrentIdentityClient> logger)
{
    public async Task<(CurrentIdentityStatus Status, CurrentIdentity? Identity)> GetAsync(string subject, CancellationToken ct)
    {
        if (!Guid.TryParse(subject, out _))
        {
            return (CurrentIdentityStatus.Established, new CurrentIdentity(false, false, "unknown", new HashSet<string>()));
        }
        try
        {
            var token = await tokens.GetTokenAsync(options.ReadScope, ct);
            var basePath = $"{options.BaseUrl.TrimEnd('/')}/admin/realms/{options.Realm}/users/{subject}";
            using var userRequest = new HttpRequestMessage(HttpMethod.Get, basePath);
            userRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var userResponse = await http.SendAsync(userRequest, ct);
            if (userResponse.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return (CurrentIdentityStatus.Established, new CurrentIdentity(false, false, "unknown", new HashSet<string>()));
            }
            if (!userResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Current identity lookup failed with HTTP {Status}", (int)userResponse.StatusCode);
                return (CurrentIdentityStatus.Unavailable, null);
            }
            using var userDoc = JsonDocument.Parse(await userResponse.Content.ReadAsStringAsync(ct));
            var enabled = userDoc.RootElement.TryGetProperty("enabled", out var en) && en.GetBoolean();
            var type = "unknown";
            if (userDoc.RootElement.TryGetProperty("attributes", out var attrs) && attrs.TryGetProperty("principal_type", out var pt) && pt.ValueKind == JsonValueKind.Array && pt.GetArrayLength() > 0)
            {
                type = pt[0].GetString() ?? "unknown";
            }

            using var rolesRequest = new HttpRequestMessage(HttpMethod.Get, basePath + "/role-mappings/realm/composite");
            rolesRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var rolesResponse = await http.SendAsync(rolesRequest, ct);
            if (!rolesResponse.IsSuccessStatusCode)
            {
                return (CurrentIdentityStatus.Unavailable, null);
            }
            using var rolesDoc = JsonDocument.Parse(await rolesResponse.Content.ReadAsStringAsync(ct));
            var roles = rolesDoc.RootElement.EnumerateArray().Select(r => r.GetProperty("name").GetString()!).ToHashSet(StringComparer.Ordinal);
            return (CurrentIdentityStatus.Established, new CurrentIdentity(true, enabled, type, roles));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or WorkloadTokenException or JsonException)
        {
            if (ct.IsCancellationRequested)
            {
                throw;
            }
            logger.LogWarning("Current identity dependency unavailable: {ErrorType}", ex.GetType().Name);
            return (CurrentIdentityStatus.Unavailable, null);
        }
    }
}
