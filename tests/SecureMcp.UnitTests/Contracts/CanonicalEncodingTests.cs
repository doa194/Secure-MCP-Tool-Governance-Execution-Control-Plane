// Canonical JSON and hash-chain encoding are security bindings: Governance, Broker and the Python
// checkpoint tool must agree byte-for-byte. Expected values below were computed with the independent
// Python implementation in scripts/secmcp_ops/checkpoints.py, not with the code under test.
using System.Text.Json.Nodes;
using SecureMcp.Contracts.Audit;
using SecureMcp.Contracts.Canonical;

namespace SecureMcp.UnitTests.Contracts;

public sealed class CanonicalEncodingTests
{
    [Theory]
    [InlineData("{\"b\": 2, \"a\": 1, \"c\": {\"z\": true, \"y\": null, \"x\": [3, \"s\", false]}}",
        "{\"a\":1,\"b\":2,\"c\":{\"x\":[3,\"s\",false],\"y\":null,\"z\":true}}",
        "sha256:7fcc0583a12585dc67630f42baa8a66a5c1b9f688b6ceb3b607c075eee8a0b1b")]
    [InlineData("{\"text\": \"line\\nbreak \\\"quoted\\\" back\\\\slash \\u00e9\\u20ac \\ud83d\\ude00 ctl\\u0001\", \"n\": -9007199254740993}",
        "{\"n\":-9007199254740993,\"text\":\"line\\nbreak \\\"quoted\\\" back\\\\slash \u00e9\u20ac \ud83d\ude00 ctl\\u0001\"}",
        "sha256:7de4e530b426ca095bc944b9ac753dcc490381acdfa16cc6f4f4b4426d5becf9")]
    [InlineData("{\"\\u00e9\": 1, \"e\": 2, \"Z\": 3, \"_\": 4}",
        "{\"Z\":3,\"_\":4,\"e\":2,\"\u00e9\":1}",
        "sha256:51bf7ccf1d691565dd3538c716eafc52762f9d7f3a8cd7d6f788fef8051f429b")]
    public void Canonical_form_and_digest_match_the_independent_implementation(string input, string expectedCanonical, string expectedDigest)
    {
        var node = CanonicalJson.ParseStrict(input);

        Assert.Equal(expectedCanonical, CanonicalJson.CanonicalString(node));
        Assert.Equal(expectedDigest, CanonicalJson.Sha256Digest(node));
    }

    [Theory]
    [InlineData("{\"a\":1,\"a\":2}")]          // duplicate property: validator and executor could see different values
    [InlineData("{\"amount\":1.5}")]           // fractions are outside the binding profile
    [InlineData("{\"amount\":1e3}")]           // exponent form is ambiguous across implementations
    [InlineData("{\"amount\":99999999999999999999}")]
    [InlineData("{\"a\":1} trailing")]
    public void Ambiguous_or_unsupported_input_is_rejected(string input)
    {
        Assert.ThrowsAny<Exception>(() => CanonicalJson.CanonicalizeText(input));
    }

    [Fact]
    public void Nesting_beyond_the_supported_depth_is_rejected()
    {
        var deep = string.Concat(Enumerable.Repeat("[", 40)) + string.Concat(Enumerable.Repeat("]", 40));

        Assert.ThrowsAny<Exception>(() => CanonicalJson.CanonicalizeText(deep));
    }

    [Fact]
    public void Audit_chain_hashes_match_the_independent_checkpoint_tool()
    {
        var body = new JsonObject
        {
            ["eventType"] = "policy.release.registered",
            ["outcome"] = "registered",
            ["details"] = new JsonObject { ["artifactDigest"] = "sha256:abc" },
            ["sequence"] = 1,
        };

        var first = AuditChain.ComputeEventHash("governance-audit", 1, AuditChain.GenesisHash, body);
        var second = AuditChain.ComputeEventHash("governance-audit", 2, first, new JsonObject { ["eventType"] = "x", ["n"] = 2 });

        Assert.Equal("sha256:19ce04d365a26c5d48ae786fca058281bc7fd041aa7ed8bb38bcf2786e489b1f", first);
        Assert.Equal("sha256:3f943ff2dd517ee9e14ed67b738f906938842a714c4ffdf3cea18a56d109bc46", second);
    }

    [Fact]
    public void The_same_event_hashes_differently_in_another_stream_or_position()
    {
        var body = new JsonObject
        {
            ["eventType"] = "policy.release.registered",
            ["outcome"] = "registered",
            ["details"] = new JsonObject { ["artifactDigest"] = "sha256:abc" },
            ["sequence"] = 1,
        };

        var governance = AuditChain.ComputeEventHash("governance-audit", 1, AuditChain.GenesisHash, body);
        var broker = AuditChain.ComputeEventHash("broker-audit", 1, AuditChain.GenesisHash, body);
        var moved = AuditChain.ComputeEventHash("governance-audit", 2, AuditChain.GenesisHash, body);

        Assert.Equal("sha256:a3a46f62660c8b0c00d08bcce916e3d715c615d88c5d1d38151d1495aa27c8c3", broker);
        Assert.NotEqual(governance, broker);
        Assert.NotEqual(governance, moved);
    }
}
