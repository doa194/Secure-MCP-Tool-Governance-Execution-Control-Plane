// Independent Broker-side checks that do not rely on Governance's word (ADR-07.02 #4, ADR-08.03 #4):
//  * authoritative CURRENT identity of the initiating human, read from Keycloak with the narrow
//    view-users permission (no positive cache), and
//  * direct evaluation of the dispatch policy against the shared OPA PDP, with fail-closed parsing.
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Broker.Infrastructure;

public sealed record InitiatorIdentity(bool Exists, bool Enabled, string PrincipalType, IReadOnlySet<string> Roles);

public sealed class BrokerIdentityClient(HttpClient http, WorkloadTokenClient tokens, BrokerSettings settings, ILogger<BrokerIdentityClient> logger)
{
    // Returns null when the identity provider cannot be consulted (caller must fail closed).
    public async Task<InitiatorIdentity?> GetAsync(string subject, CancellationToken ct)
    {
        if (!Guid.TryParse(subject, out _))
        {
            return new InitiatorIdentity(false, false, "unknown", new HashSet<string>());
        }
        try
        {
            var token = await tokens.GetTokenAsync(settings.KeycloakReadScope, ct);
            var basePath = $"{settings.KeycloakAdminBaseUrl.TrimEnd('/')}/admin/realms/{settings.KeycloakRealm}/users/{subject}";
            using var user = new HttpRequestMessage(HttpMethod.Get, basePath);
            user.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var userResponse = await http.SendAsync(user, ct);
            if (userResponse.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return new InitiatorIdentity(false, false, "unknown", new HashSet<string>());
            }
            if (!userResponse.IsSuccessStatusCode)
            {
                return null;
            }
            using var userDoc = JsonDocument.Parse(await userResponse.Content.ReadAsStringAsync(ct));
            var enabled = userDoc.RootElement.TryGetProperty("enabled", out var e) && e.GetBoolean();
            var type = userDoc.RootElement.TryGetProperty("attributes", out var a) && a.TryGetProperty("principal_type", out var pt) && pt.GetArrayLength() > 0 ? pt[0].GetString() ?? "unknown" : "unknown";
            using var roles = new HttpRequestMessage(HttpMethod.Get, basePath + "/role-mappings/realm/composite");
            roles.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var rolesResponse = await http.SendAsync(roles, ct);
            if (!rolesResponse.IsSuccessStatusCode)
            {
                return null;
            }
            using var rolesDoc = JsonDocument.Parse(await rolesResponse.Content.ReadAsStringAsync(ct));
            return new InitiatorIdentity(true, enabled, type, rolesDoc.RootElement.EnumerateArray().Select(r => r.GetProperty("name").GetString()!).ToHashSet(StringComparer.Ordinal));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or WorkloadTokenException or JsonException)
        {
            if (ct.IsCancellationRequested)
            {
                throw;
            }
            logger.LogWarning("Current identity unavailable: {ErrorType}", ex.GetType().Name);
            return null;
        }
    }
}

public sealed record DispatchDecision(bool Established, string? Outcome, string? Risk, IReadOnlyList<string> Obligations, IReadOnlyList<string> Reasons, string? Revision);

public sealed class DispatchPolicyClient(HttpClient http, BrokerSettings settings, ILogger<DispatchPolicyClient> logger)
{
    private static readonly HashSet<string> Supported = ["human_approval", "current_identity_revalidation", "resource_scope", "argument_bounds", "credential_scope", "result_disclosure"];
    private readonly string _token = SecretFiles.ReadRequired(settings.OpaTokenFile, "opa broker token");

    public async Task<DispatchDecision> EvaluateAsync(JsonObject input, CancellationToken ct)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(2));
            using var request = new HttpRequestMessage(HttpMethod.Post, settings.OpaUrl.TrimEnd('/') + "/v1/data/securemcp/invocation/decision?provenance=true")
            {
                Content = JsonContent.Create(new JsonObject { ["input"] = input }),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
            using var response = await http.SendAsync(request, cts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return new DispatchDecision(false, null, null, [], ["POLICY_UNAVAILABLE"], null);
            }
            var body = await response.Content.ReadFromJsonAsync<JsonObject>(cts.Token);
            var revision = body?["provenance"]?["bundles"]?["securemcp"]?["revision"]?.GetValue<string>();
            if (body?["result"] is not JsonObject result || result["contract_version"]?.GetValue<int>() != 1)
            {
                return new DispatchDecision(false, null, null, [], ["POLICY_RESULT_INVALID"], revision);
            }
            var outcome = result["outcome"]?.GetValue<string>();
            var obligations = (result["obligations"] as JsonArray)?.Select(o => o!.GetValue<string>()).ToList() ?? [];
            var reasons = (result["reason_codes"] as JsonArray)?.Select(o => o!.GetValue<string>()).ToList() ?? [];
            if (outcome is not ("ALLOW" or "DENY" or "APPROVAL_REQUIRED") || obligations.Any(o => !Supported.Contains(o)))
            {
                // Unknown outcomes or obligations block dispatch (fail closed).
                return new DispatchDecision(false, null, null, [], ["POLICY_RESULT_INVALID"], revision);
            }
            return new DispatchDecision(true, outcome, result["effective_risk"]?.GetValue<string>(), obligations, reasons, revision);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            if (ct.IsCancellationRequested)
            {
                throw;
            }
            logger.LogWarning("Dispatch policy unavailable: {ErrorType}", ex.GetType().Name);
            return new DispatchDecision(false, null, null, [], ["POLICY_UNAVAILABLE"], null);
        }
    }
}
