// Deterministic JSON encoding used for security bindings (intent digests and audit hashes).
// It follows RFC 8785 (JSON Canonicalization Scheme) for a deliberately small data model:
// objects, arrays, strings, booleans, null and integers in the signed 64-bit range.
// Anything outside that model (fractions, exponents, huge numbers, duplicate keys) is rejected,
// because an ambiguous value could make two components disagree about what was approved.
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SecureMcp.Contracts.Canonical;

public sealed class CanonicalizationException(string message) : Exception(message);

public static class CanonicalJson
{
    public const int MaxDepth = 16;
    public const int MaxStringLength = 4096;

    // Parses raw JSON text strictly (duplicate properties rejected) and returns canonical UTF-8 bytes.
    public static byte[] CanonicalizeText(string json)
    {
        var node = ParseStrict(json);
        return Canonicalize(node);
    }

    // Parses JSON while refusing duplicate property names. System.Text.Json would otherwise keep the last value,
    // which lets an attacker show one value to a validator and another to the executor.
    public static JsonNode? ParseStrict(string json)
    {
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json), new JsonReaderOptions { MaxDepth = MaxDepth, CommentHandling = JsonCommentHandling.Disallow });
        var node = ReadValue(ref reader, depth: 0, first: true);
        if (reader.Read())
        {
            throw new CanonicalizationException("Trailing content after JSON value.");
        }
        return node;
    }

    public static byte[] Canonicalize(JsonNode? node)
    {
        var builder = new StringBuilder();
        Write(builder, node, depth: 0);
        return Encoding.UTF8.GetBytes(builder.ToString());
    }

    public static string CanonicalString(JsonNode? node) => Encoding.UTF8.GetString(Canonicalize(node));

    // Digest format used across Governance and Broker: "sha256:" followed by lowercase hex.
    public static string Sha256Digest(JsonNode? node) => FormatDigest(SHA256.HashData(Canonicalize(node)));

    public static string FormatDigest(ReadOnlySpan<byte> hash) => "sha256:" + Convert.ToHexStringLower(hash);

    private static JsonNode? ReadValue(ref Utf8JsonReader reader, int depth, bool first)
    {
        if (first && !reader.Read())
        {
            throw new CanonicalizationException("Empty JSON input.");
        }
        if (depth > MaxDepth)
        {
            throw new CanonicalizationException("JSON nesting exceeds the supported depth.");
        }

        switch (reader.TokenType)
        {
            case JsonTokenType.StartObject:
                var obj = new JsonObject();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
                {
                    var name = reader.GetString() ?? throw new CanonicalizationException("Invalid property name.");
                    if (!seen.Add(name))
                    {
                        throw new CanonicalizationException($"Duplicate property '{name}'.");
                    }
                    reader.Read();
                    obj[name] = ReadValue(ref reader, depth + 1, first: false);
                }
                return obj;
            case JsonTokenType.StartArray:
                var arr = new JsonArray();
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    arr.Add(ReadValue(ref reader, depth + 1, first: false));
                }
                return arr;
            case JsonTokenType.String:
                return JsonValue.Create(reader.GetString());
            case JsonTokenType.Number:
                if (!reader.TryGetInt64(out var number))
                {
                    throw new CanonicalizationException("Only integers in the signed 64-bit range are supported.");
                }
                return JsonValue.Create(number);
            case JsonTokenType.True:
                return JsonValue.Create(true);
            case JsonTokenType.False:
                return JsonValue.Create(false);
            case JsonTokenType.Null:
                return null;
            default:
                throw new CanonicalizationException($"Unsupported JSON token {reader.TokenType}.");
        }
    }

    private static void Write(StringBuilder sb, JsonNode? node, int depth)
    {
        if (depth > MaxDepth)
        {
            throw new CanonicalizationException("JSON nesting exceeds the supported depth.");
        }

        switch (node)
        {
            case null:
                sb.Append("null");
                return;
            case JsonObject obj:
                sb.Append('{');
                // RFC 8785 orders members by the UTF-16 code units of their names (ordinal string comparison).
                var first = true;
                foreach (var pair in obj.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    if (!first)
                    {
                        sb.Append(',');
                    }
                    first = false;
                    WriteString(sb, pair.Key);
                    sb.Append(':');
                    Write(sb, pair.Value, depth + 1);
                }
                sb.Append('}');
                return;
            case JsonArray arr:
                sb.Append('[');
                for (var i = 0; i < arr.Count; i++)
                {
                    if (i > 0)
                    {
                        sb.Append(',');
                    }
                    Write(sb, arr[i], depth + 1);
                }
                sb.Append(']');
                return;
            case JsonValue value:
                WriteValue(sb, value);
                return;
            default:
                throw new CanonicalizationException("Unsupported JSON node.");
        }
    }

    private static void WriteValue(StringBuilder sb, JsonValue value)
    {
        var element = value.GetValueKind();
        switch (element)
        {
            case JsonValueKind.String:
                WriteString(sb, value.GetValue<string>());
                return;
            case JsonValueKind.True:
                sb.Append("true");
                return;
            case JsonValueKind.False:
                sb.Append("false");
                return;
            case JsonValueKind.Null:
                sb.Append("null");
                return;
            case JsonValueKind.Number:
                // Accept only values that round-trip as 64-bit integers; fractions would need the full
                // ECMAScript number formatting of RFC 8785, which this profile intentionally excludes.
                if (value.TryGetValue<long>(out var l))
                {
                    sb.Append(l.ToString(CultureInfo.InvariantCulture));
                    return;
                }
                if (value.TryGetValue<int>(out var i))
                {
                    sb.Append(i.ToString(CultureInfo.InvariantCulture));
                    return;
                }
                if (value.TryGetValue<JsonElement>(out var je) && je.TryGetInt64(out var fromElement))
                {
                    sb.Append(fromElement.ToString(CultureInfo.InvariantCulture));
                    return;
                }
                throw new CanonicalizationException("Only integers in the signed 64-bit range are supported.");
            default:
                throw new CanonicalizationException($"Unsupported JSON value kind {element}.");
        }
    }

    private static void WriteString(StringBuilder sb, string value)
    {
        if (value.Length > MaxStringLength)
        {
            throw new CanonicalizationException("String exceeds the supported length.");
        }
        sb.Append('"');
        foreach (var c in value)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20)
                    {
                        sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else if (char.IsSurrogate(c))
                    {
                        // Lone surrogates cannot be encoded as valid UTF-8; reject rather than guess.
                        sb.Append(c);
                    }
                    else
                    {
                        sb.Append(c);
                    }
                    break;
            }
        }
        sb.Append('"');
        if (!IsWellFormedUtf16(value))
        {
            throw new CanonicalizationException("String contains an unpaired surrogate.");
        }
    }

    private static bool IsWellFormedUtf16(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (char.IsHighSurrogate(value[i]))
            {
                if (i + 1 >= value.Length || !char.IsLowSurrogate(value[i + 1]))
                {
                    return false;
                }
                i++;
            }
            else if (char.IsLowSurrogate(value[i]))
            {
                return false;
            }
        }
        return true;
    }
}
