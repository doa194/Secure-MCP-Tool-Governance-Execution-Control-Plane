// The intent digest is what a reviewer approves and what the Broker re-verifies. Any change to the
// target, arguments, route, contract or initiator must change the digest; representation details
// (property order) must not.
using System.Text.Json.Nodes;
using SecureMcp.Contracts.Intent;

namespace SecureMcp.UnitTests.Contracts;

public sealed class OperationIntentTests
{
    private static OperationIntentV1 Intent(JsonObject? args = null, string resource = "wl-staging-api", string? delegation = null) => new(
        Guid.Parse("6f9619ff-8b86-d011-b42d-00c04fc964ff"),
        new IntentCapability("operations.restart_workload", "operations.restart_workload", 1, "sha256:contract"),
        new IntentRoute("operations-mcp", "restart_workload", "operations-invoke"),
        new IntentTarget(resource, "staging", "standard"),
        args ?? new JsonObject { ["workloadId"] = resource, ["graceSeconds"] = 10 },
        new JsonObject { ["workload_id"] = resource, ["grace_seconds"] = 10 },
        new IntentInitiator("https://issuer", "user-1", "mcp-test-client", delegation));

    [Fact]
    public void Digest_is_stable_and_round_trips_through_the_canonical_form()
    {
        var intent = Intent();

        var restored = OperationIntentV1.FromCanonicalNode(intent.ToCanonicalNode());

        Assert.Equal(intent.ComputeDigest(), restored.ComputeDigest());
        Assert.StartsWith("sha256:", intent.ComputeDigest(), StringComparison.Ordinal);
    }

    [Fact]
    public void Argument_property_order_does_not_change_the_digest()
    {
        var reordered = Intent(new JsonObject { ["graceSeconds"] = 10, ["workloadId"] = "wl-staging-api" });

        Assert.Equal(Intent().ComputeDigest(), reordered.ComputeDigest());
    }

    [Fact]
    public void Any_security_relevant_change_produces_a_different_digest()
    {
        var baseline = Intent().ComputeDigest();

        Assert.NotEqual(baseline, Intent(resource: "wl-staging-db").ComputeDigest());
        Assert.NotEqual(baseline, Intent(new JsonObject { ["workloadId"] = "wl-staging-api", ["graceSeconds"] = 11 }).ComputeDigest());
        Assert.NotEqual(baseline, Intent(delegation: "grant-1").ComputeDigest());
        Assert.NotEqual(baseline, (Intent() with { Route = new IntentRoute("operations-mcp", "delete_workload", "operations-invoke") }).ComputeDigest());
    }
}
