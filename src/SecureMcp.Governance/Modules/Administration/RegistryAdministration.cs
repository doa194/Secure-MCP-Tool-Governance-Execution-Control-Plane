// Registry provisioning and reconciliation workflows (ADR-04.03, ADR-07.04).
// Provisioning applies a version-controlled, non-secret registry document idempotently: missing records
// are created as CANDIDATES; existing records are never silently overwritten (differences are reported).
// Reconciliation asks the Broker to observe an enrolled server's upstream metadata through its scoped
// metadata path, then compares it with approved revisions: unknown tools stay unregistered, material drift
// or a missing approved tool quarantines the affected revision through the security gate.
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Modules.Execution;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Modules.Registry;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.Governance.Modules.Administration;

public sealed class RegistryProvisioningOptions
{
    public const string SectionName = "RegistryProvisioning";
    public string DocumentPath { get; init; } = "/config/registry.json";
}

public sealed record ProvisionReport(int Created, int Unchanged, IReadOnlyList<string> Differences);

public sealed record ReconcileReport(string ServerId, string Outcome, IReadOnlyList<string> Matched, IReadOnlyList<string> Baselined, IReadOnlyList<string> Quarantined, IReadOnlyList<string> Unregistered);

public sealed class RegistryAdministration(
    GovernanceDbContext db,
    SecurityGateService gate,
    GovernanceAudit audit,
    BrokerClient broker,
    RegistryProvisioningOptions options,
    TimeProvider time)
{
    public async Task<ProvisionReport> ProvisionAsync(string actor, CancellationToken ct)
    {
        var document = JsonNode.Parse(await File.ReadAllTextAsync(options.DocumentPath, ct))!.AsObject();
        var created = 0;
        var unchanged = 0;
        var differences = new List<string>();
        var now = time.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        foreach (var s in document["servers"]!.AsArray())
        {
            var id = (string)s!["serverId"]!;
            var existing = await db.Servers.SingleOrDefaultAsync(x => x.ServerId == id, ct);
            if (existing is null)
            {
                db.Servers.Add(new RegisteredServer { ServerId = id, DisplayName = (string)s["displayName"]!, Endpoint = (string)s["endpoint"]!, MetadataCredentialProfileId = (string)s["metadataCredentialProfileId"]!, EnrollmentState = "enrolled", CreatedAt = now, UpdatedAt = now });
                created++;
            }
            else if (existing.Endpoint != (string)s["endpoint"]!)
            {
                differences.Add($"server {id}: endpoint differs (not overwritten)");
            }
            else
            {
                unchanged++;
            }
        }
        foreach (var c in document["clients"]!.AsArray())
        {
            var id = (string)c!["clientId"]!;
            if (await db.Clients.AnyAsync(x => x.ClientId == id, ct))
            {
                unchanged++;
                continue;
            }
            db.Clients.Add(new RegisteredClient { ClientId = id, Kind = (string)c["kind"]!, AgentId = (string?)c["agentId"], Enabled = true });
            created++;
        }
        foreach (var r in document["resources"]!.AsArray())
        {
            var id = (string)r!["resourceId"]!;
            if (await db.Resources.AnyAsync(x => x.ResourceId == id, ct))
            {
                unchanged++;
                continue;
            }
            db.Resources.Add(new ProtectedResource { ResourceId = id, ResourceKind = (string)r["resourceKind"]!, DisplayName = (string)r["displayName"]!, Environment = (string)r["environment"]!, Criticality = (string)r["criticality"]!, Active = true });
            created++;
        }
        foreach (var p in document["credentialProfiles"]!.AsArray())
        {
            var id = (string)p!["profileId"]!;
            if (await db.CredentialProfiles.AnyAsync(x => x.ProfileId == id, ct))
            {
                unchanged++;
                continue;
            }
            db.CredentialProfiles.Add(new CredentialProfile { ProfileId = id, CredentialType = (string)p["credentialType"]!, SecretReference = (string)p["secretReference"]!, IntendedRecipient = (string)p["intendedRecipient"]!, AllowedEnvironment = (string)p["allowedEnvironment"]! });
            created++;
        }
        await db.SaveChangesAsync(ct);

        foreach (var t in document["tools"]!.AsArray())
        {
            var toolId = (string)t!["toolId"]!;
            var serverId = (string)t["serverId"]!;
            var rev = t["revision"]!.AsObject();
            var revision = new ToolRevision
            {
                ToolId = toolId,
                Revision = (int)rev["revision"]!,
                UpstreamName = (string)rev["upstreamName"]!,
                Title = (string?)rev["title"],
                Description = (string)rev["description"]!,
                InputSchema = rev["inputSchema"]!.DeepClone().AsObject(),
                OutputSchema = rev["outputSchema"]?.DeepClone().AsObject(),
                ArgumentMapping = rev["argumentMapping"]!.DeepClone().AsObject(),
                ResourceArgument = (string?)rev["resourceArgument"],
                ResourceKind = (string)rev["resourceKind"]!,
                BaselineRisk = (string)rev["baselineRisk"]!,
                EffectClass = (string)rev["effectClass"]!,
                RetrySafety = (string)rev["retrySafety"]!,
                SupportsDeferred = (bool)rev["supportsDeferred"]!,
                CredentialProfileId = (string)rev["credentialProfileId"]!,
                ResultProjection = rev["resultProjection"]!.DeepClone().AsObject(),
                TrustState = "candidate",
                CreatedAt = now,
            };
            if (ToolContract.CheckSchemaProfile(revision.InputSchema) is { } schemaError)
            {
                differences.Add($"tool {toolId}: schema rejected ({schemaError})");
                continue;
            }
            revision.ContractDigest = ToolContract.ComputeContractDigest(revision, serverId);
            var tool = await db.Tools.SingleOrDefaultAsync(x => x.ToolId == toolId, ct);
            if (tool is null)
            {
                db.Tools.Add(new RegisteredTool { ToolId = toolId, ServerId = serverId, ExposedName = (string)t["exposedName"]!, Enabled = false, CreatedAt = now, UpdatedAt = now });
                db.ToolRevisions.Add(revision);
                created++;
                continue;
            }
            var stored = await db.ToolRevisions.AsNoTracking().SingleOrDefaultAsync(r => r.ToolId == toolId && r.Revision == revision.Revision, ct);
            if (stored is null)
            {
                // A new revision number becomes a new candidate; the active revision is unaffected.
                db.ToolRevisions.Add(revision);
                created++;
            }
            else if (stored.ContractDigest != revision.ContractDigest)
            {
                differences.Add($"tool {toolId} revision {revision.Revision}: content differs from the stored immutable revision (not overwritten)");
            }
            else
            {
                unchanged++;
            }
        }
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(new AuditEvent("governance.configuration.provisioned", "applied", new JsonObject
        {
            ["created"] = created, ["unchanged"] = unchanged, ["differences"] = differences.Count,
        }) { ActorType = "human", ActorRef = actor }, ct);
        await tx.CommitAsync(ct);
        return new ProvisionReport(created, unchanged, differences);
    }

    public async Task<ReconcileReport> ReconcileAsync(string serverId, string actor, CancellationToken ct)
    {
        var server = await db.Servers.AsNoTracking().SingleOrDefaultAsync(s => s.ServerId == serverId, ct) ?? throw new RegistryException("SERVER_NOT_FOUND");
        var (status, observation) = await broker.ObserveMetadataAsync(new MetadataObserveRequest(server.ServerId, server.Endpoint, server.MetadataCredentialProfileId), ct);
        if (status != BrokerCallStatus.Ok || observation is null || observation.Outcome != "observed")
        {
            // Observation failure is a dependency problem: trust is not changed either way.
            await audit.AppendStandaloneAsync(new AuditEvent("registry.reconciliation.failed", "unavailable", new JsonObject { ["serverId"] = serverId }) { ActorType = "human", ActorRef = actor }, ct);
            return new ReconcileReport(serverId, "unavailable", [], [], [], []);
        }

        var matched = new List<string>();
        var baselined = new List<string>();
        var quarantined = new List<string>();
        var unregistered = new List<string>();
        var now = time.GetUtcNow();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var generation = await gate.LockAndAdvanceAsync(advance: true, "registry.reconcile", ct);
        var tools = await db.Tools.Where(t => t.ServerId == serverId).ToListAsync(ct);
        var revisions = await db.ToolRevisions.Where(r => tools.Select(t => t.ToolId).Contains(r.ToolId)).ToListAsync(ct);
        var observedByName = observation.Tools.Where(o => o.Name.Length <= 128).ToDictionary(o => o.Name, StringComparer.Ordinal);

        foreach (var observed in observation.Tools)
        {
            var digest = ToolContract.ComputeObservationDigest(observed.Name, observed.Description, observed.InputSchema);
            var known = revisions.Any(r => r.UpstreamName == observed.Name);
            db.ToolObservations.Add(new ToolObservation { ObservationId = Guid.NewGuid(), ServerId = serverId, UpstreamName = observed.Name, ObservedDigest = digest, Classification = known ? "observed" : "unregistered", ObservedAt = now });
            if (!known)
            {
                // Upstream tools that were never enrolled are recorded but never exposed (V-04.03-01).
                unregistered.Add(observed.Name);
            }
        }

        foreach (var revision in revisions.Where(r => r.TrustState is "candidate" or "trusted"))
        {
            var tool = tools.Single(t => t.ToolId == revision.ToolId);
            if (!observedByName.TryGetValue(revision.UpstreamName, out var observed))
            {
                if (revision.TrustState == "trusted")
                {
                    Quarantine(tool, revision, actor, "UPSTREAM_TOOL_MISSING", now);
                    quarantined.Add(tool.ExposedName);
                }
                continue;
            }
            var digest = ToolContract.ComputeObservationDigest(observed.Name, observed.Description, observed.InputSchema);
            if (revision.TrustState == "candidate" && revision.ExpectedUpstreamDigest is null)
            {
                // First observation of a candidate becomes the baseline an administrator reviews before trust.
                revision.ExpectedUpstreamDigest = digest;
                baselined.Add(tool.ExposedName);
            }
            else if (revision.ExpectedUpstreamDigest == digest)
            {
                matched.Add(tool.ExposedName);
            }
            else if (revision.TrustState == "trusted")
            {
                Quarantine(tool, revision, actor, "UPSTREAM_METADATA_DRIFT", now);
                quarantined.Add(tool.ExposedName);
            }
        }
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(new AuditEvent("registry.reconciliation.completed", quarantined.Count > 0 ? "drift" : "consistent", new JsonObject
        {
            ["serverId"] = serverId,
            ["matched"] = matched.Count,
            ["baselined"] = baselined.Count,
            ["quarantined"] = new JsonArray(quarantined.Select(q => (JsonNode)q!).ToArray()),
            ["unregistered"] = new JsonArray(unregistered.Select(u => (JsonNode)u!).ToArray()),
            ["securityGeneration"] = generation,
        }) { ActorType = "human", ActorRef = actor }, ct);
        await tx.CommitAsync(ct);
        return new ReconcileReport(serverId, "observed", matched, baselined, quarantined, unregistered);
    }

    public async Task<IReadOnlyList<JsonObject>> ListRegistryAsync(CancellationToken ct)
    {
        var tools = await db.Tools.AsNoTracking().OrderBy(t => t.ExposedName).ToListAsync(ct);
        var revisions = await db.ToolRevisions.AsNoTracking().ToListAsync(ct);
        return tools.Select(t => new JsonObject
        {
            ["toolId"] = t.ToolId,
            ["exposedName"] = t.ExposedName,
            ["serverId"] = t.ServerId,
            ["enabled"] = t.Enabled,
            ["activeRevision"] = t.ActiveRevision,
            ["revisions"] = new JsonArray(revisions.Where(r => r.ToolId == t.ToolId).OrderBy(r => r.Revision).Select(r => (JsonNode)new JsonObject
            {
                ["revision"] = r.Revision,
                ["trustState"] = r.TrustState,
                ["baselineRisk"] = r.BaselineRisk,
                ["contractDigest"] = r.ContractDigest,
                ["upstreamObserved"] = r.ExpectedUpstreamDigest is not null,
            }).ToArray()),
        }).ToList();
    }

    private void Quarantine(RegisteredTool tool, ToolRevision revision, string actor, string reason, DateTimeOffset now)
    {
        db.TrustTransitions.Add(new TrustTransition { TransitionId = Guid.NewGuid(), ToolId = tool.ToolId, Revision = revision.Revision, Action = "quarantine", FromState = revision.TrustState, ToState = "quarantined", Actor = actor, Reason = reason, At = now });
        revision.TrustState = "quarantined";
        tool.Version++;
        tool.UpdatedAt = now;
    }
}
