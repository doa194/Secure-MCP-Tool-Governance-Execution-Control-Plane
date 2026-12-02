// Policy Enforcement Point adapter for the shared OPA Policy Decision Point (ADR-07.02/07.03).
// Sends typed input, reads a typed result plus OPA's own provenance (the bundle revision actually
// loaded), and fails closed on anything unexpected: timeouts, undefined results, unknown outcomes,
// unknown mandatory obligations or a contract version mismatch all become "unavailable", never allow.
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SecureMcp.Governance.Modules.Policy;

public sealed class PolicyOptions
{
    public const string SectionName = "Policy";
    public string OpaUrl { get; init; } = "";
    public string TokenFile { get; init; } = "";
    public string BundleName { get; init; } = "securemcp";
    public int TimeoutMilliseconds { get; init; } = 2000;
}

public enum PolicyStatus
{
    Decided,
    Unavailable,
    ContractInvalid,
}

public sealed record PolicyDecision(
    PolicyStatus Status,
    string Outcome,
    string EffectiveRisk,
    IReadOnlyList<string> ReasonCodes,
    IReadOnlyList<string> Obligations,
    string? ObservedRevision,
    JsonObject? Raw)
{
    public static PolicyDecision Failure(PolicyStatus status, string reason, string? revision = null) =>
        new(status, "", "", [reason], [], revision, null);

    public bool IsAllow => Status == PolicyStatus.Decided && Outcome == PolicyOutcomes.Allow;
    public bool IsDeny => Status == PolicyStatus.Decided && Outcome == PolicyOutcomes.Deny;
    public bool IsApprovalRequired => Status == PolicyStatus.Decided && Outcome == PolicyOutcomes.ApprovalRequired;
}

public static class PolicyOutcomes
{
    public const string Allow = "ALLOW";
    public const string Deny = "DENY";
    public const string ApprovalRequired = "APPROVAL_REQUIRED";
    public static readonly IReadOnlySet<string> Known = new HashSet<string> { Allow, Deny, ApprovalRequired };
    public static readonly IReadOnlySet<string> Risks = new HashSet<string> { "low", "medium", "high", "prohibited" };

    // Obligations this application knows how to enforce. Anything else blocks progression (ADR-07.05 #8).
    public static readonly IReadOnlySet<string> SupportedObligations = new HashSet<string>
    {
        "human_approval", "current_identity_revalidation", "resource_scope", "argument_bounds", "credential_scope", "result_disclosure",
    };
}

public sealed class OpaPolicyClient(HttpClient http, PolicyOptions options, ILogger<OpaPolicyClient> logger)
{
    public static readonly ActivitySource Source = new("SecureMcp.Governance");
    private readonly string _token = ServiceDefaults.Security.SecretFiles.ReadRequired(options.TokenFile, "opa evaluation token");

    // path example: "securemcp/invocation/decision"
    public async Task<PolicyDecision> EvaluateDecisionAsync(string path, JsonObject input, CancellationToken ct)
    {
        using var activity = Source.StartActivity("policy.evaluate");
        activity?.SetTag("policy.path", path);
        var (status, result, revision) = await QueryAsync(path, input, ct);
        if (status != PolicyStatus.Decided)
        {
            activity?.SetTag("policy.status", status.ToString());
            return PolicyDecision.Failure(status, status == PolicyStatus.Unavailable ? "POLICY_UNAVAILABLE" : "POLICY_RESULT_UNDEFINED", revision);
        }
        var decision = Interpret(result!, revision);
        activity?.SetTag("policy.outcome", decision.Status == PolicyStatus.Decided ? decision.Outcome : decision.Status.ToString());
        return decision;
    }

    // Generic query for non-decision documents (e.g. visible tool lists). Returns null on any failure.
    public async Task<(PolicyStatus Status, JsonNode? Result, string? Revision)> QueryAsync(string path, JsonObject input, CancellationToken ct)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(options.TimeoutMilliseconds);
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{options.OpaUrl.TrimEnd('/')}/v1/data/{path}?provenance=true")
            {
                Content = JsonContent.Create(new JsonObject { ["input"] = input }),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
            using var response = await http.SendAsync(request, cts.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Policy evaluation returned HTTP {Status}", (int)response.StatusCode);
                return (PolicyStatus.Unavailable, null, null);
            }
            var body = await response.Content.ReadFromJsonAsync<JsonObject>(cts.Token);
            var revision = body?["provenance"]?["bundles"]?[options.BundleName]?["revision"]?.GetValue<string>();
            var result = body?["result"];
            if (result is null)
            {
                // Undefined decision: the policy did not produce a result. Never treated as allow.
                return (PolicyStatus.ContractInvalid, null, revision);
            }
            return (PolicyStatus.Decided, result, revision);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException or JsonException)
        {
            if (ct.IsCancellationRequested)
            {
                throw;
            }
            logger.LogWarning("Policy evaluation unavailable: {ErrorType}", ex.GetType().Name);
            return (PolicyStatus.Unavailable, null, null);
        }
    }

    internal static PolicyDecision Interpret(JsonNode result, string? revision)
    {
        if (result is not JsonObject obj)
        {
            return PolicyDecision.Failure(PolicyStatus.ContractInvalid, "POLICY_RESULT_MALFORMED", revision);
        }
        try
        {
            if (obj["contract_version"]?.GetValue<int>() != 1)
            {
                return PolicyDecision.Failure(PolicyStatus.ContractInvalid, "POLICY_CONTRACT_VERSION", revision);
            }
            var outcome = obj["outcome"]?.GetValue<string>();
            var risk = obj["effective_risk"]?.GetValue<string>();
            if (outcome is null || !PolicyOutcomes.Known.Contains(outcome) || risk is null || !PolicyOutcomes.Risks.Contains(risk))
            {
                return PolicyDecision.Failure(PolicyStatus.ContractInvalid, "POLICY_OUTCOME_UNKNOWN", revision);
            }
            var reasons = (obj["reason_codes"] as JsonArray)?.Select(n => n!.GetValue<string>()).ToList() ?? [];
            var obligations = (obj["obligations"] as JsonArray)?.Select(n => n!.GetValue<string>()).ToList() ?? [];
            if (obligations.Any(o => !PolicyOutcomes.SupportedObligations.Contains(o)))
            {
                return PolicyDecision.Failure(PolicyStatus.ContractInvalid, "OBLIGATION_UNSUPPORTED", revision);
            }
            // Defense in depth: a prohibited risk can only ever be a denial, and an approval requirement
            // must carry the human_approval obligation, otherwise the policy contract is inconsistent.
            if (risk == "prohibited" && outcome != PolicyOutcomes.Deny)
            {
                return PolicyDecision.Failure(PolicyStatus.ContractInvalid, "POLICY_INCONSISTENT", revision);
            }
            if (outcome == PolicyOutcomes.ApprovalRequired && !obligations.Contains("human_approval"))
            {
                return PolicyDecision.Failure(PolicyStatus.ContractInvalid, "POLICY_INCONSISTENT", revision);
            }
            if (risk == "high" && outcome == PolicyOutcomes.Allow)
            {
                // ADR-07.05 #7: every High-risk operation needs human review; an ALLOW would violate that.
                return PolicyDecision.Failure(PolicyStatus.ContractInvalid, "POLICY_INCONSISTENT", revision);
            }
            return new PolicyDecision(PolicyStatus.Decided, outcome, risk, reasons, obligations, revision, obj);
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException)
        {
            return PolicyDecision.Failure(PolicyStatus.ContractInvalid, "POLICY_RESULT_MALFORMED", revision);
        }
    }
}
