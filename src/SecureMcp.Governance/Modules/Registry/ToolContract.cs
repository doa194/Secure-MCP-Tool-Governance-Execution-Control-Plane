// Approved tool contract helpers: the conservative JSON Schema profile, argument validation,
// deterministic exposed-to-upstream argument mapping and allowlisted result projection (ADR-04.03/04.05).
// Upstream metadata is untrusted: only schemas inside this small profile can be approved, and
// invocation arguments must match the approved schema exactly (no extra properties, no coercion).
using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;
using SecureMcp.Contracts.Canonical;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Modules.Registry;

public static class ToolContract
{
    private static readonly HashSet<string> AllowedKeywords = new(StringComparer.Ordinal)
    {
        "type", "properties", "required", "additionalProperties", "description", "title",
        "minLength", "maxLength", "minimum", "maximum", "enum", "pattern",
    };

    private static readonly HashSet<string> AllowedTypes = new(StringComparer.Ordinal) { "string", "integer", "boolean" };

    // Returns null when the schema is inside the supported profile, otherwise a reason.
    public static string? CheckSchemaProfile(JsonObject schema)
    {
        if ((string?)schema["type"] != "object")
        {
            return "root schema must be an object";
        }
        if (schema["additionalProperties"] is not JsonValue ap || ap.GetValueKind() != JsonValueKind.False)
        {
            return "additionalProperties must be false";
        }
        if (schema["properties"] is not JsonObject props || props.Count == 0 || props.Count > 12)
        {
            return "properties must contain between 1 and 12 entries";
        }
        foreach (var key in schema.Select(p => p.Key))
        {
            if (!AllowedKeywords.Contains(key))
            {
                return $"keyword '{key}' is outside the supported profile";
            }
        }
        foreach (var (name, value) in props)
        {
            if (value is not JsonObject prop)
            {
                return $"property '{name}' must be an object schema";
            }
            if (prop.Select(p => p.Key).FirstOrDefault(k => !AllowedKeywords.Contains(k) || k is "properties" or "required" or "additionalProperties") is { } bad)
            {
                return $"property '{name}' uses unsupported keyword '{bad}'";
            }
            if (prop["type"] is not JsonValue t || !AllowedTypes.Contains(t.GetValue<string>()))
            {
                return $"property '{name}' must have type string, integer or boolean";
            }
        }
        return null;
    }

    public sealed record ValidationResult(bool Valid, string? Error);

    public static ValidationResult ValidateArguments(JsonObject schema, JsonObject arguments)
    {
        // Duplicate keys and non-integer numbers are rejected by the strict canonical parser first.
        try
        {
            CanonicalJson.ParseStrict(arguments.ToJsonString());
        }
        catch (CanonicalizationException ex)
        {
            return new ValidationResult(false, ex.Message);
        }
        var jsonSchema = JsonSchema.FromText(schema.ToJsonString());
        using var doc = JsonDocument.Parse(arguments.ToJsonString());
        var result = jsonSchema.Evaluate(doc.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (result.IsValid)
        {
            return new ValidationResult(true, null);
        }
        var first = result.Details?.FirstOrDefault(d => d.Errors is { Count: > 0 });
        var message = first?.Errors?.Values.FirstOrDefault() ?? "Arguments do not match the approved schema.";
        return new ValidationResult(false, message);
    }

    // Applies the approved mapping {exposedName: upstreamName}. Constant upstream values (operation keys)
    // are added by the caller and are part of the bound intent, so nothing is transformed after binding.
    public static JsonObject MapArguments(JsonObject mapping, JsonObject exposedArguments)
    {
        var upstream = new JsonObject();
        foreach (var (exposed, value) in exposedArguments)
        {
            var target = (string?)mapping[exposed] ?? exposed;
            upstream[target] = value?.DeepClone();
        }
        return upstream;
    }

    // Keeps only allowlisted, scalar result fields. Anything else (connection strings, internal
    // endpoints, unexpected structures) is dropped before the result leaves Governance.
    public static JsonObject Project(JsonObject projection, JsonObject? structured)
    {
        var result = new JsonObject();
        if (structured is null || projection["fields"] is not JsonArray fields)
        {
            return result;
        }
        foreach (var field in fields.Select(f => f!.GetValue<string>()))
        {
            if (structured[field] is JsonValue value && value.GetValueKind() is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
            {
                var text = value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;
                if (text is not null && text.Length > 500)
                {
                    continue;
                }
                result[field] = value.DeepClone();
            }
        }
        return result;
    }

    // Digest of the approved contract content; used to detect drift and bound into every intent.
    public static string ComputeContractDigest(ToolRevision revision, string serverId) => CanonicalJson.Sha256Digest(new JsonObject
    {
        ["toolId"] = revision.ToolId,
        ["serverId"] = serverId,
        ["upstreamName"] = revision.UpstreamName,
        ["inputSchema"] = revision.InputSchema.DeepClone(),
        ["argumentMapping"] = revision.ArgumentMapping.DeepClone(),
        ["resourceArgument"] = revision.ResourceArgument,
        ["resourceKind"] = revision.ResourceKind,
        ["baselineRisk"] = revision.BaselineRisk,
        ["effectClass"] = revision.EffectClass,
        ["retrySafety"] = revision.RetrySafety,
        ["credentialProfileId"] = revision.CredentialProfileId,
        ["resultProjection"] = revision.ResultProjection.DeepClone(),
    });

    // Digest of an observed upstream definition (name + description + input schema) for drift detection.
    public static string ComputeObservationDigest(string name, string? description, JsonObject inputSchema) => CanonicalJson.Sha256Digest(new JsonObject
    {
        ["name"] = name,
        ["description"] = description,
        ["inputSchema"] = inputSchema.DeepClone(),
    });
}
