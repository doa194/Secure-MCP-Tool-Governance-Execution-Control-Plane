// Pre-execution clarification for bounded multi-round-trip requests (ADR-04.08).
// When a required resource argument is missing, Governance offers ONLY resources that the current
// principal could be eligible for, and stores the interaction server-side. The opaque interaction id
// returned to the client is a locator, not proof: on continuation it must belong to the same subject,
// client and tool, be unexpired, be consumed exactly once (replay safe) and the chosen value must be one
// of the offered values. Clarification never approves anything; full governance runs afterwards.
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Modules.Operations;

public sealed class ClarificationService(GovernanceDbContext db, TimeProvider time)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    public const int MaxOptions = 10;

    public async Task<ClarificationRequest> CreateAsync(string issuer, string subject, string clientId, string toolId, string fieldName, string fieldTitle,
        IReadOnlyList<ClarificationOption> options, JsonObject partialArguments, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var interaction = new ClarificationInteraction
        {
            // 256 bits of randomness: the reference cannot be guessed, but it is still checked against the caller.
            InteractionId = Base64Url(RandomNumberGenerator.GetBytes(32)),
            Issuer = issuer,
            Subject = subject,
            ClientId = clientId,
            ToolId = toolId,
            FieldName = fieldName,
            OfferedValues = new JsonArray(options.Take(MaxOptions).Select(o => (JsonNode)o.Value!).ToArray()),
            Arguments = partialArguments.DeepClone().AsObject(),
            State = "open",
            CreatedAt = now,
            ExpiresAt = now.Add(Lifetime),
        };
        db.Interactions.Add(interaction);
        await db.SaveChangesAsync(ct);
        return new ClarificationRequest(interaction.InteractionId, $"Select the {fieldTitle} for this request.", fieldName, fieldTitle, options.Take(MaxOptions).ToList());
    }

    // Returns the completed arguments, or a reason code when the continuation is not acceptable.
    public async Task<(JsonObject? Arguments, string? Error)> ResumeAsync(string issuer, string subject, string clientId, string toolId,
        ClarificationContinuation continuation, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var interaction = await db.Interactions.AsNoTracking().SingleOrDefaultAsync(i => i.InteractionId == continuation.InteractionId, ct);
        if (interaction is null || interaction.Issuer != issuer || interaction.Subject != subject || interaction.ClientId != clientId || interaction.ToolId != toolId)
        {
            return (null, "INTERACTION_NOT_FOUND");
        }
        if (interaction.State != "open" || interaction.ExpiresAt <= now)
        {
            return (null, "INTERACTION_NOT_OPEN");
        }
        if (!continuation.Responses.TryGetValue(interaction.FieldName, out var response) || response.ValueKind != JsonValueKind.String)
        {
            return (null, "INTERACTION_RESPONSE_MISSING");
        }
        var chosen = response.GetString()!;
        if (!interaction.OfferedValues.Any(v => v!.GetValue<string>() == chosen))
        {
            return (null, "INTERACTION_VALUE_NOT_OFFERED");
        }
        // Single-use consumption: concurrent or repeated continuations cannot both proceed.
        var consumed = await db.Interactions.Where(i => i.InteractionId == interaction.InteractionId && i.State == "open")
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.State, "consumed"), ct);
        if (consumed != 1)
        {
            return (null, "INTERACTION_NOT_OPEN");
        }
        var arguments = interaction.Arguments.DeepClone().AsObject();
        arguments[interaction.FieldName] = chosen;
        return (arguments, null);
    }

    public async Task<int> ExpireDueAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        return await db.Interactions.Where(i => i.State == "open" && i.ExpiresAt <= now).ExecuteUpdateAsync(s => s.SetProperty(i => i.State, "expired"), ct);
    }

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
