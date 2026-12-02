// OPA results are interpreted fail-closed: anything outside decision contract v1 (unknown outcomes,
// unsupported obligations, inconsistent risk/outcome pairs) is a technical failure, never an ALLOW.
using System.Text.Json.Nodes;
using SecureMcp.Governance.Modules.Policy;

namespace SecureMcp.UnitTests.Governance;

public sealed class PolicyInterpretationTests
{
    private static JsonObject Decision(string outcome, string risk, params string[] obligations) => new()
    {
        ["contract_version"] = 1,
        ["outcome"] = outcome,
        ["effective_risk"] = risk,
        ["reason_codes"] = new JsonArray("TEST"),
        ["obligations"] = new JsonArray(obligations.Select(o => (JsonNode)o).ToArray()),
    };

    [Fact]
    public void Valid_allow_is_decided_with_its_obligations()
    {
        var decision = OpaPolicyClient.Interpret(Decision("ALLOW", "medium", "current_identity_revalidation"), "r-1");

        Assert.True(decision.IsAllow);
        Assert.Equal("medium", decision.EffectiveRisk);
        Assert.Contains("current_identity_revalidation", decision.Obligations);
        Assert.Equal("r-1", decision.ObservedRevision);
    }

    [Fact]
    public void Approval_required_with_human_approval_obligation_is_decided()
    {
        var decision = OpaPolicyClient.Interpret(Decision("APPROVAL_REQUIRED", "high", "human_approval", "current_identity_revalidation"), "r-1");

        Assert.True(decision.IsApprovalRequired);
    }

    public static TheoryData<string, JsonNode> FailClosedCases => new()
    {
        { "high risk cannot be allowed without review", Decision("ALLOW", "high") },
        { "prohibited risk must be a denial", Decision("APPROVAL_REQUIRED", "prohibited", "human_approval") },
        { "approval without human_approval obligation", Decision("APPROVAL_REQUIRED", "high") },
        { "unknown obligation", Decision("ALLOW", "low", "notify_slack") },
        { "unknown outcome", Decision("MAYBE", "low") },
        { "unknown risk", Decision("ALLOW", "tiny") },
        { "wrong contract version", new JsonObject { ["contract_version"] = 2, ["outcome"] = "ALLOW", ["effective_risk"] = "low" } },
        { "not an object", new JsonArray("ALLOW") },
        { "wrongly typed outcome", new JsonObject { ["contract_version"] = 1, ["outcome"] = true, ["effective_risk"] = "low" } },
    };

    [Theory]
    [MemberData(nameof(FailClosedCases))]
    public void Contract_violations_are_technical_failures_not_decisions(string description, JsonNode result)
    {
        var decision = OpaPolicyClient.Interpret(result, "r-1");

        Assert.False(decision.IsAllow, description);
        Assert.Equal(PolicyStatus.ContractInvalid, decision.Status);
    }

    [Fact]
    public void Denial_is_a_valid_decision_not_a_failure()
    {
        var decision = OpaPolicyClient.Interpret(Decision("DENY", "prohibited"), "r-1");

        Assert.True(decision.IsDeny);
        Assert.Equal(PolicyStatus.Decided, decision.Status);
    }
}
