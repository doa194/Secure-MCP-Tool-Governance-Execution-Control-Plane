// Constrained, short-lived, single-use execution authority (ADR-08.02, ADR-10.03 §2-§4).
// Governance issues authority bound to the exact intent digest and the Broker recipient. The Broker
// can only consume it through the authenticated conditional-consumption contract below: one successful
// claimant, bound to one execution id, ordered against restrictive changes by the security gate.
// Consumed authority never becomes available again; a lost acknowledgement is resolved by returning the
// existing association for the SAME execution only.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using SecureMcp.Contracts.Intent;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Persistence;
using SecureMcp.ServiceDefaults.Hosting;

namespace SecureMcp.Governance.Modules.Authority;

public sealed class AuthorityOptions
{
    public const string SectionName = "Authority";
    public int LifetimeSeconds { get; init; } = 60;
    public string BrokerRecipient { get; init; } = "execution-broker";
    public string BrokerClientId { get; init; } = "execution-broker";
}

public sealed class AuthorityService(
    GovernanceDbContext db,
    SecurityGateService gate,
    ApplicabilityChecker applicability,
    GovernanceAudit audit,
    AuthorityOptions options,
    RecoveryInterlock interlock,
    TimeProvider time)
{
    // Issues a new authority for an invocation. Requires an open gate whose required policy revision
    // equals the revision the governing decision was made under.
    public async Task<(ExecutionAuthority? Authority, string? Reason)> IssueAsync(Guid invocationId, string decisionPolicyRevision, Guid decisionId, IReadOnlyList<string> obligations, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var snapshot = await gate.LockSharedAsync(ct);
        if (!snapshot.IsOpen || snapshot.RequiredPolicyRevision != decisionPolicyRevision || !interlock.Current().AllowsProtectedProgression)
        {
            return (null, "POLICY_GATE_BLOCKED");
        }
        var invocation = await db.Invocations.SingleAsync(i => i.InvocationId == invocationId, ct);
        if (await applicability.CheckAsync(invocation, ct) is { } reason)
        {
            return (null, reason);
        }
        var existing = await db.Authorities.AnyAsync(a => a.InvocationId == invocationId && (a.State == "available" || a.State == "consumed"), ct);
        if (existing)
        {
            // Replay of issuance must not create a second independent lifecycle (V-08.02-12).
            return (null, "AUTHORITY_ALREADY_EXISTS");
        }
        var now = time.GetUtcNow();
        var expires = now.AddSeconds(options.LifetimeSeconds);
        var approval = await db.Approvals.AsNoTracking().SingleOrDefaultAsync(a => a.InvocationId == invocationId, ct);
        if (approval?.UsableUntil is { } usable && usable < expires)
        {
            expires = usable;
        }
        if (invocation.DelegationId is { } grantId)
        {
            var grantExpiry = await db.Delegations.AsNoTracking().Where(g => g.GrantId == grantId).Select(g => g.ExpiresAt).SingleAsync(ct);
            if (grantExpiry < expires)
            {
                expires = grantExpiry;
            }
        }
        var authority = new ExecutionAuthority
        {
            AuthorityId = Guid.NewGuid(),
            InvocationId = invocationId,
            IntentDigest = invocation.IntentDigest,
            ApprovalId = approval?.ApprovalId,
            DecisionId = decisionId,
            PolicyRevision = decisionPolicyRevision,
            IntendedRecipient = options.BrokerRecipient,
            Obligations = new JsonArray(obligations.Select(o => (JsonNode)o!).ToArray()),
            State = "available",
            IssuedAt = now,
            ExpiresAt = expires,
            SecurityGeneration = snapshot.Generation,
        };
        db.Authorities.Add(authority);
        invocation.State = "authorized";
        invocation.UpdatedAt = now;
        invocation.Version++;
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(new AuditEvent("authority.issued", "available", new JsonObject
        {
            ["expiresAt"] = expires.ToString("O"), ["recipient"] = authority.IntendedRecipient, ["securityGeneration"] = snapshot.Generation,
        })
        {
            InvocationId = invocationId, AuthorityId = authority.AuthorityId, ApprovalId = authority.ApprovalId,
            IntentDigest = authority.IntentDigest, PolicyRevision = decisionPolicyRevision, ActorType = "workload", ActorRef = "governance-service",
        }, ct);
        await tx.CommitAsync(ct);
        return (authority, null);
    }

    public async Task<AuthorityResolution?> ResolveAsync(AuthorityResolveRequest request, CancellationToken ct)
    {
        var authority = await db.Authorities.AsNoTracking().SingleOrDefaultAsync(a => a.AuthorityId == request.AuthorityId && a.InvocationId == request.InvocationId, ct);
        if (authority is null)
        {
            return null;
        }
        var invocation = await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == authority.InvocationId, ct);
        var intent = OperationIntentV1.FromCanonicalNode(invocation.Intent);
        var server = await db.Servers.AsNoTracking().SingleAsync(s => s.ServerId == intent.Route.ServerId, ct);
        var revision = await db.ToolRevisions.AsNoTracking().SingleAsync(r => r.ToolId == invocation.ToolId && r.Revision == invocation.ContractRevision, ct);
        var snapshot = await gate.GetAsync(ct);
        return new AuthorityResolution(
            authority.AuthorityId, authority.InvocationId, authority.State, authority.IntendedRecipient, authority.ExpiresAt,
            invocation.Intent.DeepClone().AsObject(), authority.IntentDigest, authority.ApprovalId, authority.PolicyRevision,
            authority.Obligations.Select(o => o!.GetValue<string>()).ToList(),
            new AuthorityRoute(server.ServerId, server.Endpoint, revision.UpstreamName, revision.CredentialProfileId, revision.RetrySafety,
                (revision.ResultProjection["fields"] as JsonArray)?.Select(f => f!.GetValue<string>()).ToList() ?? [], revision.EffectClass),
            invocation.EffectiveRisk, snapshot.Generation, await BuildPolicyContextAsync(invocation, revision, ct));
    }

    // Authoritative Governance-owned context the Broker needs for its own independent policy evaluation:
    // client kind, current delegation state, approved tool attributes and the resolved resource record.
    private async Task<JsonObject> BuildPolicyContextAsync(Invocation invocation, ToolRevision revision, CancellationToken ct)
    {
        var client = await db.Clients.AsNoTracking().SingleOrDefaultAsync(c => c.ClientId == invocation.ClientId, ct);
        var resource = await db.Resources.AsNoTracking().SingleOrDefaultAsync(r => r.ResourceId == invocation.ResourceId, ct);
        DelegationGrant? grant = invocation.DelegationId is { } id ? await db.Delegations.AsNoTracking().SingleOrDefaultAsync(g => g.GrantId == id, ct) : null;
        var now = time.GetUtcNow();
        return new JsonObject
        {
            ["client_kind"] = client?.Kind ?? "unknown",
            ["delegation"] = grant is null
                ? new JsonObject { ["present"] = false, ["active"] = false, ["allowed_tools"] = new JsonArray(), ["allowed_environments"] = new JsonArray(), ["max_risk"] = "none" }
                : new JsonObject
                {
                    ["present"] = true,
                    ["active"] = grant.Status == "active" && grant.ExpiresAt > now,
                    ["allowed_tools"] = grant.AllowedTools.DeepClone(),
                    ["allowed_environments"] = grant.AllowedEnvironments.DeepClone(),
                    ["max_risk"] = grant.MaxRisk,
                },
            ["tool"] = new JsonObject
            {
                ["tool_id"] = invocation.ToolId, ["exposed_name"] = invocation.ExposedName, ["baseline_risk"] = revision.BaselineRisk,
                ["effect_class"] = revision.EffectClass, ["contract_revision"] = revision.Revision,
            },
            ["resource"] = resource is null ? null : new JsonObject
            {
                ["id"] = resource.ResourceId, ["kind"] = resource.ResourceKind, ["environment"] = resource.Environment, ["criticality"] = resource.Criticality,
            },
        };
    }

    public async Task<AuthorityConsumeResponse> ConsumeAsync(AuthorityConsumeRequest request, string callerClientId, CancellationToken ct)
    {
        if (callerClientId != options.BrokerClientId)
        {
            return new AuthorityConsumeResponse(ConsumptionOutcome.Blocked, null, "UNINTENDED_RECIPIENT");
        }
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var snapshot = await gate.LockSharedAsync(ct);
        var authority = await db.Authorities.SingleOrDefaultAsync(a => a.AuthorityId == request.AuthorityId && a.InvocationId == request.InvocationId, ct);
        if (authority is null)
        {
            return new AuthorityConsumeResponse(ConsumptionOutcome.NotFound, null, "AUTHORITY_NOT_FOUND");
        }
        if (authority.State == "consumed")
        {
            // Idempotent resolution for a lost acknowledgement; never a second admission.
            return authority.ExecutionId == request.ExecutionId && authority.IntentDigest == request.VerifiedDigest
                ? new AuthorityConsumeResponse(ConsumptionOutcome.AlreadyConsumedBySameExecution, authority.ExecutionId, null)
                : await RejectAsync(authority, ConsumptionOutcome.Conflict, "AUTHORITY_ALREADY_CONSUMED", request, tx, ct);
        }
        if (authority.State != "available")
        {
            return new AuthorityConsumeResponse(authority.State == "expired" ? ConsumptionOutcome.Expired : ConsumptionOutcome.Invalidated, null, "AUTHORITY_NOT_AVAILABLE");
        }
        if (authority.IntentDigest != request.VerifiedDigest)
        {
            return await RejectAsync(authority, ConsumptionOutcome.DigestMismatch, "INTENT_DIGEST_MISMATCH", request, tx, ct);
        }
        if (!snapshot.IsOpen || !interlock.Current().AllowsProtectedProgression)
        {
            return new AuthorityConsumeResponse(ConsumptionOutcome.Blocked, null, "POLICY_GATE_CLOSED");
        }
        // Current time is read AFTER the gate lock was acquired, so waiting on the lock cannot extend validity.
        var now = time.GetUtcNow();
        if (authority.ExpiresAt <= now)
        {
            authority.State = "expired";
            authority.Version++;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return new AuthorityConsumeResponse(ConsumptionOutcome.Expired, null, "AUTHORITY_EXPIRED");
        }
        var invocation = await db.Invocations.SingleAsync(i => i.InvocationId == authority.InvocationId, ct);
        if (await applicability.CheckAsync(invocation, ct) is { } reason)
        {
            authority.State = "invalidated";
            authority.Version++;
            await db.SaveChangesAsync(ct);
            await audit.AppendAsync(new AuditEvent("authority.invalidated", "invalidated", new JsonObject { ["securityGeneration"] = snapshot.Generation })
            {
                ReasonCode = reason, InvocationId = invocation.InvocationId, AuthorityId = authority.AuthorityId, ActorType = "workload", ActorRef = "governance-service",
            }, ct);
            await tx.CommitAsync(ct);
            return new AuthorityConsumeResponse(ConsumptionOutcome.Invalidated, null, reason);
        }

        // Conditional single-use transition; the affected-row count is the authoritative answer.
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await using (var cmd = new NpgsqlCommand(
            """
            UPDATE governance.execution_authorities
               SET state = 'consumed', execution_id = @exec, consumed_at = @now, version = version + 1
             WHERE authority_id = @id AND invocation_id = @inv AND intent_digest = @digest
               AND intended_recipient = @recipient AND state = 'available' AND expires_at > @now
            """, connection, (NpgsqlTransaction)tx.GetDbTransaction()))
        {
            cmd.Parameters.AddWithValue("exec", request.ExecutionId);
            cmd.Parameters.AddWithValue("now", now);
            cmd.Parameters.AddWithValue("id", authority.AuthorityId);
            cmd.Parameters.AddWithValue("inv", authority.InvocationId);
            cmd.Parameters.AddWithValue("digest", request.VerifiedDigest);
            cmd.Parameters.AddWithValue("recipient", options.BrokerRecipient);
            if (await cmd.ExecuteNonQueryAsync(ct) != 1)
            {
                await tx.RollbackAsync(ct);
                return new AuthorityConsumeResponse(ConsumptionOutcome.Conflict, null, "CONCURRENT_CONSUMPTION");
            }
        }
        await db.Invocations.Where(i => i.InvocationId == invocation.InvocationId)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.State, "dispatched").SetProperty(i => i.ExecutionId, request.ExecutionId)
                .SetProperty(i => i.UpdatedAt, now).SetProperty(i => i.Version, i => i.Version + 1), ct);
        await audit.AppendAsync(new AuditEvent("authority.consumed", "consumed", new JsonObject { ["securityGeneration"] = snapshot.Generation })
        {
            InvocationId = invocation.InvocationId, AuthorityId = authority.AuthorityId, ExecutionId = request.ExecutionId,
            IntentDigest = authority.IntentDigest, PolicyRevision = authority.PolicyRevision, ApprovalId = authority.ApprovalId,
            ActorType = "workload", ActorRef = callerClientId,
        }, ct);
        await tx.CommitAsync(ct);
        return new AuthorityConsumeResponse(ConsumptionOutcome.Consumed, request.ExecutionId, null);
    }

    // Final dispatch commitment for an exact prepared attempt, ordered against restrictive changes and
    // cancellation. Admission alone is not an indefinite right to start protected effects.
    public async Task<DispatchCommitmentResponse> CommitAsync(DispatchCommitmentRequest request, string callerClientId, CancellationToken ct)
    {
        if (callerClientId != options.BrokerClientId)
        {
            return new DispatchCommitmentResponse(CommitmentOutcome.Rejected, "UNINTENDED_RECIPIENT");
        }
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var snapshot = await gate.LockSharedAsync(ct);
        var existing = await db.Commitments.AsNoTracking().SingleOrDefaultAsync(c => c.AttemptId == request.AttemptId, ct);
        if (existing is not null)
        {
            return existing.ExecutionId == request.ExecutionId
                ? new DispatchCommitmentResponse(CommitmentOutcome.AlreadyCommitted, null)
                : new DispatchCommitmentResponse(CommitmentOutcome.Rejected, "ATTEMPT_CONFLICT");
        }
        var authority = await db.Authorities.AsNoTracking().SingleOrDefaultAsync(a => a.AuthorityId == request.AuthorityId, ct);
        if (authority is null || authority.State != "consumed" || authority.ExecutionId != request.ExecutionId || authority.IntentDigest != request.VerifiedDigest || authority.InvocationId != request.InvocationId)
        {
            return new DispatchCommitmentResponse(CommitmentOutcome.Rejected, "ADMISSION_NOT_ESTABLISHED");
        }
        if (!snapshot.IsOpen || !interlock.Current().AllowsProtectedProgression)
        {
            return new DispatchCommitmentResponse(CommitmentOutcome.Rejected, "POLICY_GATE_CLOSED");
        }
        var invocation = await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == authority.InvocationId, ct);
        if (await applicability.CheckAsync(invocation, ct) is { } reason)
        {
            await audit.AppendAsync(new AuditEvent("execution.commitment.rejected", "rejected", new JsonObject { ["attemptId"] = request.AttemptId.ToString() })
            {
                ReasonCode = reason, InvocationId = invocation.InvocationId, ExecutionId = request.ExecutionId, AuthorityId = authority.AuthorityId,
                ActorType = "workload", ActorRef = callerClientId,
            }, ct);
            await tx.CommitAsync(ct);
            return new DispatchCommitmentResponse(CommitmentOutcome.Rejected, reason);
        }
        db.Commitments.Add(new DispatchCommitment
        {
            AttemptId = request.AttemptId, ExecutionId = request.ExecutionId, AuthorityId = authority.AuthorityId,
            SecurityGeneration = snapshot.Generation, CommittedAt = time.GetUtcNow(),
        });
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(new AuditEvent("execution.dispatch.committed", "committed", new JsonObject
        {
            ["attemptId"] = request.AttemptId.ToString(), ["workGeneration"] = request.WorkGeneration, ["securityGeneration"] = snapshot.Generation,
        })
        {
            InvocationId = invocation.InvocationId, ExecutionId = request.ExecutionId, AuthorityId = authority.AuthorityId,
            IntentDigest = authority.IntentDigest, ActorType = "workload", ActorRef = callerClientId,
        }, ct);
        await tx.CommitAsync(ct);
        return new DispatchCommitmentResponse(CommitmentOutcome.Committed, null);
    }

    // Invalidates any still-available authority of an invocation (used by cancellation and restrictive changes).
    public async Task InvalidateAvailableAsync(Guid invocationId, string reason, CancellationToken ct)
    {
        var count = await db.Authorities.Where(a => a.InvocationId == invocationId && a.State == "available")
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.State, "invalidated").SetProperty(a => a.Version, a => a.Version + 1), ct);
        if (count > 0)
        {
            await audit.AppendAsync(new AuditEvent("authority.invalidated", "invalidated", new JsonObject()) { ReasonCode = reason, InvocationId = invocationId }, ct);
        }
    }

    public async Task<int> ExpireDueAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        return await db.Authorities.Where(a => a.State == "available" && a.ExpiresAt <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.State, "expired").SetProperty(a => a.Version, a => a.Version + 1), ct);
    }

    private async Task<AuthorityConsumeResponse> RejectAsync(ExecutionAuthority authority, string outcome, string reason, AuthorityConsumeRequest request, Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx, CancellationToken ct)
    {
        // Replay or tampering attempts are security observations worth recording.
        await audit.AppendAsync(new AuditEvent("authority.reuse.rejected", outcome, new JsonObject { ["presentedExecutionId"] = request.ExecutionId.ToString() })
        {
            ReasonCode = reason, InvocationId = authority.InvocationId, AuthorityId = authority.AuthorityId, ActorType = "workload", ActorRef = "execution-broker",
        }, ct);
        await tx.CommitAsync(ct);
        return new AuthorityConsumeResponse(outcome, null, reason);
    }
}
