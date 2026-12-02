// Shared encoding for the tamper-evident audit chains kept by Governance and Broker.
// H(i) = SHA-256( "secure-mcp-audit-v1" 0x00 streamId 0x00 sequence 0x00 H(i-1) 0x00 canonical(event) )
// The prefix gives domain separation, and binding the stream and sequence stops events being moved
// between streams or reordered. The Python checkpoint tool implements the same formula independently.
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using SecureMcp.Contracts.Canonical;

namespace SecureMcp.Contracts.Audit;

public static class AuditChain
{
    public const string DomainPrefix = "secure-mcp-audit-v1";
    public const string GenesisHash = "sha256:0000000000000000000000000000000000000000000000000000000000000000";

    public static string ComputeEventHash(string streamId, long sequence, string previousHash, JsonObject eventBody)
    {
        var canonical = CanonicalJson.Canonicalize(eventBody);
        using var buffer = new MemoryStream();
        void Part(string s)
        {
            var bytes = Encoding.UTF8.GetBytes(s);
            buffer.Write(bytes);
            buffer.WriteByte(0);
        }
        Part(DomainPrefix);
        Part(streamId);
        Part(sequence.ToString(CultureInfo.InvariantCulture));
        Part(previousHash);
        buffer.Write(canonical);
        return CanonicalJson.FormatDigest(SHA256.HashData(buffer.ToArray()));
    }
}
