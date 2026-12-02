// The ONE controlled execution path of the Broker (ADR-08.03/08.04), shared by immediate submissions,
// deferred work and crash recovery. Order of a protected attempt:
//   durable preparation -> resolve bound intent from Governance -> INDEPENDENT verification (recipient,
//   expiry, canonical digest, trusted route/profile, recovery interlock, current Keycloak identity, direct
//   OPA dispatch policy) -> just-in-time scoped credential -> single-use consumption via Governance ->
//   per-attempt durable commitment via Governance -> ownership-guarded transition to "dispatching" ->
//   MCP call -> evidence-based effect classification -> durable outcome -> credential cleanup.
// Nothing here trusts the caller's word: the submission carries only references.
// A non-idempotent operation is attempted at most once; uncertainty is recorded, never retried blindly.
using System.Diagnostics;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Broker.Credentials;
using SecureMcp.Broker.Infrastructure;
using SecureMcp.Broker.Persistence;
using SecureMcp.Broker.Upstream;
using SecureMcp.Contracts.Intent;
using SecureMcp.Contracts.V1;
using SecureMcp.ServiceDefaults.Hosting;

namespace SecureMcp.Broker.Execution;

public sealed class ExecutionCapacity(BrokerSettings settings)
{
    private readonly SemaphoreSlim _slots = new(settings.MaxConcurrentExecutions, settings.MaxConcurrentExecutions);
    public bool TryEnter() => _slots.Wait(0);
    public void Exit() => _slots.Release();
    public int InUse => settings.MaxConcurrentExecutions - _slots.CurrentCount;
}

public sealed class ExecutionPipeline(
    BrokerDbContext db,
    BrokerAudit audit,
    GovernanceAuthorityClient governance,
    BrokerIdentityClient identity,
    DispatchPolicyClient policy,
    VaultCredentialProvider vault,
    ProtectedMcpInvoker invoker,
    BrokerSettings settings,
    RecoveryInterlock interlock,
    ExecutionCapacity capacity,
    BrokerMetrics metrics,
    TimeProvider time,
    ILogger<ExecutionPipeline> logger)
{
    public static readonly ActivitySource Source = new("SecureMcp.Broker");
    public static readonly string WorkerId = Environment.MachineName + ":" + Environment.ProcessId;

    public async Task<ExecutionStatus> SubmitAsync(ExecutionSubmission submission, CancellationToken ct)
    {
        var existing = await db.Executions.AsNoTracking().SingleOrDefaultAsync(e => e.AuthorityId == submission.AuthorityId || e.InvocationId == submission.InvocationId, ct);
        if (existing is not null)
        {
            // Duplicate submission resolves the existing lifecycle; it never creates a second admission.
            return ToStatus(existing);
        }
        if (!capacity.TryEnter())
        {
            metrics.Rejected("overloaded");
            return new ExecutionStatus(Guid.Empty, submission.InvocationId, ExecutionLifecycle.NotExecuted, EffectClassification.NotDispatched,
                ResultDisposition.None, null, "DEPENDENCY_BROKER_OVERLOADED", true, "not_required");
        }
        try
        {
            var now = time.GetUtcNow();
            var record = new ExecutionRecord
            {
                ExecutionId = Guid.NewGuid(),
                AuthorityId = submission.AuthorityId,
                InvocationId = submission.InvocationId,
                Lifecycle = ExecutionLifecycle.Preparing,
                // Immediate work is owned by this request; deferred work is left unowned for the worker.
                WorkerId = submission.WaitForOutcome ? WorkerId : null,
                WorkGeneration = 1,
                LeaseExpiresAt = submission.WaitForOutcome ? now.AddSeconds(settings.LeaseSeconds) : null,
                CreatedAt = now,
                UpdatedAt = now,
            };
            try
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);
                db.Executions.Add(record);
                await db.SaveChangesAsync(ct);
                await audit.AppendAsync(new BrokerEvent("execution.prepared", "preparing", record.ExecutionId, record.InvocationId) { AuthorityId = record.AuthorityId }, ct);
                await tx.CommitAsync(ct);
            }
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
                var winner = await db.Executions.AsNoTracking().SingleAsync(e => e.AuthorityId == submission.AuthorityId || e.InvocationId == submission.InvocationId, ct);
                return ToStatus(winner);
            }
            if (!submission.WaitForOutcome)
            {
                return ToStatus(record);
            }
            // The protected attempt must not be torn down by the caller's HTTP cancellation once started;
            // a bounded independent budget applies instead (ADR-03.05 #6).
            using var budget = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            return await ProcessAsync(record.ExecutionId, record.WorkGeneration, budget.Token);
        }
        finally
        {
            capacity.Exit();
        }
    }

    public async Task<ExecutionStatus> ProcessAsync(Guid executionId, long generation, CancellationToken ct)
    {
        using var activity = Source.StartActivity("execution.process");
        db.ChangeTracker.Clear();
        var exec = await db.Executions.SingleAsync(e => e.ExecutionId == executionId, ct);
        if (IsTerminal(exec.Lifecycle))
        {
            return ToStatus(exec);
        }
        if (exec.Lifecycle == ExecutionLifecycle.Dispatching)
        {
            // An attempt may already have been transmitted by an earlier worker: never re-send.
            return await FinishAsync(exec, ExecutionLifecycle.OutcomeUnknown, EffectClassification.Unknown, null, ResultDisposition.None, "INTERRUPTED_AFTER_COMMITMENT", null, ct);
        }

        // ---- Resolve the bound intent from its owner ----
        var (resolved, resolution) = await governance.ResolveAsync(new AuthorityResolveRequest(exec.AuthorityId, exec.InvocationId), ct);
        if (!resolved)
        {
            return await NotExecutedAsync(exec, "DEPENDENCY_GOVERNANCE_UNAVAILABLE", null, ct);
        }
        if (resolution is null)
        {
            return await NotExecutedAsync(exec, "VERIFY_AUTHORITY_NOT_FOUND", null, ct);
        }

        // ---- Independent verification ----
        var verification = Verify(exec, resolution);
        metrics.Verification(verification is null ? "verified" : "rejected");
        if (verification is not null)
        {
            return await NotExecutedAsync(exec, verification, null, ct);
        }
        var intent = OperationIntentV1.FromCanonicalNode(resolution.Intent);
        if (!interlock.Current().AllowsProtectedProgression)
        {
            return await NotExecutedAsync(exec, "VERIFY_RECOVERY_INTERLOCK", null, ct);
        }
        var initiator = await identity.GetAsync(intent.Initiator.Subject, ct);
        if (initiator is null)
        {
            return await NotExecutedAsync(exec, "DEPENDENCY_IDENTITY_UNAVAILABLE", null, ct);
        }
        if (initiator is not { Exists: true, Enabled: true, PrincipalType: "human" })
        {
            return await NotExecutedAsync(exec, "VERIFY_INITIATOR_NOT_CURRENT", null, ct);
        }
        var decision = await policy.EvaluateAsync(BuildPolicyInput(intent, resolution, initiator), ct);
        if (!decision.Established)
        {
            return await NotExecutedAsync(exec, "DEPENDENCY_POLICY_UNAVAILABLE", null, ct);
        }
        if (decision.Outcome == "DENY")
        {
            return await NotExecutedAsync(exec, "VERIFY_POLICY_DENIED", null, ct);
        }
        if (decision.Outcome == "APPROVAL_REQUIRED" && resolution.ApprovalId is null)
        {
            // Governance must have bound a human review; its validity is re-checked at consumption.
            return await NotExecutedAsync(exec, "VERIFY_APPROVAL_MISSING", null, ct);
        }

        exec.IntentDigest = resolution.IntentDigest;
        exec.ServerId = resolution.Route.ServerId;
        exec.UpstreamTool = resolution.Route.UpstreamTool;
        exec.RetrySafety = resolution.Route.RetrySafety;
        exec.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);

        // ---- Just-in-time scoped credential (after eligibility, near execution) ----
        var (credStatus, credential) = await vault.AcquireAsync(resolution.Route.CredentialProfileId, resolution.Route.ServerId, ct);
        metrics.CredentialAcquisition(credStatus.ToString());
        if (credStatus != CredentialStatus.Acquired)
        {
            return await NotExecutedAsync(exec, credStatus == CredentialStatus.ProfileRejected ? "VERIFY_CREDENTIAL_PROFILE_REJECTED" : "DEPENDENCY_VAULT_UNAVAILABLE", null, ct);
        }
        if (credential!.LeaseId is { } leaseId)
        {
            // Record the cleanup obligation BEFORE the credential is used.
            db.Leases.Add(new CredentialLease { CleanupId = Guid.NewGuid(), ExecutionId = exec.ExecutionId, ProfileId = credential.ProfileId, LeaseId = leaseId, IssuedAt = time.GetUtcNow(), ExpiresAt = credential.ExpiresAt, CleanupStatus = "pending" });
            exec.CleanupStatus = "pending";
            await db.SaveChangesAsync(ct);
        }
        if (resolution.ExpiresAt <= time.GetUtcNow())
        {
            return await NotExecutedAsync(exec, "VERIFY_AUTHORITY_EXPIRED", credential, ct);
        }

        // ---- Single-use admission through the authority owner ----
        var consume = await RetrySameAsync(() => governance.ConsumeAsync(new AuthorityConsumeRequest(exec.AuthorityId, exec.InvocationId, exec.ExecutionId, resolution.IntentDigest), ct));
        if (consume is null)
        {
            // Admission state unknown: leave it for recovery, which resolves the SAME association.
            await ReleaseAsync(credential, exec, ct);
            return ToStatus(exec);
        }
        if (consume.Outcome is not (ConsumptionOutcome.Consumed or ConsumptionOutcome.AlreadyConsumedBySameExecution))
        {
            return await NotExecutedAsync(exec, "VERIFY_ADMISSION_" + consume.Outcome.ToUpperInvariant(), credential, ct);
        }
        await TransitionAsync(exec, ExecutionLifecycle.Admitted, "admitted", ct, new BrokerEvent("execution.admitted", "admitted", exec.ExecutionId, exec.InvocationId) { AuthorityId = exec.AuthorityId, IntentDigest = exec.IntentDigest });

        // ---- Attempts ----
        var maxAttempts = exec.RetrySafety is "repeat_safe" or "idempotent_key" ? 1 + settings.MaxRetryAttempts : 1;
        UpstreamObservation? observation = null;
        var firstAttempt = exec.AttemptCount + 1;
        var lastAttempt = exec.AttemptCount + maxAttempts;
        for (var attemptNumber = firstAttempt; attemptNumber <= lastAttempt; attemptNumber++)
        {
            await db.Entry(exec).ReloadAsync(ct);
            if (exec.CancellationRequested)
            {
                return await NotExecutedAsync(exec, "CANCELLED_BEFORE_DISPATCH", credential, ct);
            }
            var attempt = new AttemptRecord { AttemptId = Guid.NewGuid(), ExecutionId = exec.ExecutionId, AttemptNumber = attemptNumber, WorkGeneration = generation, State = "prepared", PreparedAt = time.GetUtcNow() };
            db.Attempts.Add(attempt);
            await db.SaveChangesAsync(ct);

            var commit = await RetrySameAsync(() => governance.CommitAsync(new DispatchCommitmentRequest(exec.AuthorityId, exec.InvocationId, exec.ExecutionId, attempt.AttemptId, exec.IntentDigest, generation), ct));
            if (commit is null)
            {
                await ReleaseAsync(credential, exec, ct);
                return ToStatus(exec); // unresolved commitment: nothing was sent; recovery uses a new attempt
            }
            if (commit.Outcome == CommitmentOutcome.Rejected)
            {
                attempt.State = "rejected";
                attempt.ErrorCategory = commit.ReasonCode;
                await db.SaveChangesAsync(ct);
                return await NotExecutedAsync(exec, commit.ReasonCode == "CANCELLED" ? "CANCELLED_BEFORE_DISPATCH" : "VERIFY_COMMITMENT_" + commit.ReasonCode, credential, ct);
            }

            // Durable dispatch commitment, guarded by ownership: a stale worker cannot cross this line.
            await using (var tx = await db.Database.BeginTransactionAsync(ct))
            {
                var now = time.GetUtcNow();
                var owned = await db.Executions.Where(e => e.ExecutionId == exec.ExecutionId && e.WorkGeneration == generation
                        && (e.Lifecycle == ExecutionLifecycle.Admitted) && !e.CancellationRequested)
                    .ExecuteUpdateAsync(s => s.SetProperty(e => e.Lifecycle, ExecutionLifecycle.Dispatching).SetProperty(e => e.AttemptCount, attemptNumber)
                        .SetProperty(e => e.UpdatedAt, now).SetProperty(e => e.Version, e => e.Version + 1), ct);
                if (owned != 1)
                {
                    await tx.RollbackAsync(ct);
                    await ReleaseAsync(credential, exec, ct);
                    logger.LogWarning("Stale or cancelled work detected before dispatch; attempt abandoned");
                    db.ChangeTracker.Clear();
                    return ToStatus(await db.Executions.AsNoTracking().SingleAsync(e => e.ExecutionId == executionId, ct));
                }
                await db.Attempts.Where(a => a.AttemptId == attempt.AttemptId).ExecuteUpdateAsync(s => s.SetProperty(a => a.State, "committed").SetProperty(a => a.CommittedAt, now), ct);
                await audit.AppendAsync(new BrokerEvent("execution.dispatch.committed", "committed", exec.ExecutionId, exec.InvocationId)
                {
                    AttemptId = attempt.AttemptId, AuthorityId = exec.AuthorityId, IntentDigest = exec.IntentDigest,
                    Details = new JsonObject { ["attemptNumber"] = attemptNumber, ["workGeneration"] = generation },
                }, ct);
                await tx.CommitAsync(ct);
            }

            using (var dispatch = Source.StartActivity("execution.dispatch"))
            {
                dispatch?.SetTag("upstream.server", exec.ServerId);
                observation = await invoker.CallToolAsync(exec.ServerId, exec.UpstreamTool, intent.UpstreamArguments, credential, ct);
                dispatch?.SetTag("execution.effect", observation.Effect);
            }
            metrics.Attempt(observation.Effect);
            await db.Attempts.Where(a => a.AttemptId == attempt.AttemptId).ExecuteUpdateAsync(s => s.SetProperty(a => a.State, "responded")
                .SetProperty(a => a.RespondedAt, time.GetUtcNow()).SetProperty(a => a.Outcome, observation.Effect).SetProperty(a => a.ErrorCategory, observation.ErrorCategory), ct);

            var transientNoEffect = observation.Effect == EffectClassification.ConfirmedNoEffect && observation.ErrorCategory == "UPSTREAM_UNREACHABLE";
            var retryable = exec.RetrySafety != "non_idempotent" && (observation.Effect == EffectClassification.Unknown || transientNoEffect);
            if (!retryable || attemptNumber >= lastAttempt)
            {
                break;
            }
            // Qualified repeat-safe / idempotent-key operation: a bounded further attempt under a NEW
            // commitment, with the same logical operation key (bound in the intent).
            await db.Executions.Where(e => e.ExecutionId == exec.ExecutionId).ExecuteUpdateAsync(s => s.SetProperty(e => e.Lifecycle, ExecutionLifecycle.Admitted), ct);
            await Task.Delay(TimeSpan.FromMilliseconds(250 + Random.Shared.Next(250)), ct);
        }

        var projected = Project(observation!.Structured, resolution.Route.ResultFields);
        var lifecycle = observation.Effect == EffectClassification.Unknown ? ExecutionLifecycle.OutcomeUnknown : ExecutionLifecycle.Completed;
        var disposition = observation.Effect == EffectClassification.ConfirmedSuccess
            ? (observation.ProtocolValid ? ResultDisposition.Available : ResultDisposition.Invalid)
            : ResultDisposition.None;
        return await FinishAsync(exec, lifecycle, observation.Effect, observation.Effect == EffectClassification.ConfirmedSuccess ? projected : null, disposition, observation.ErrorCategory, credential, ct);
    }

    internal string? Verify(ExecutionRecord exec, AuthorityResolution resolution)
    {
        if (resolution.IntendedRecipient != settings.IntendedRecipient)
        {
            return "VERIFY_UNINTENDED_RECIPIENT";
        }
        if (resolution.State is not ("available" or "consumed"))
        {
            return "VERIFY_AUTHORITY_" + resolution.State.ToUpperInvariant();
        }
        if (resolution.ExpiresAt <= time.GetUtcNow() && resolution.State == "available")
        {
            return "VERIFY_AUTHORITY_EXPIRED";
        }
        OperationIntentV1 intent;
        try
        {
            intent = OperationIntentV1.FromCanonicalNode(resolution.Intent);
        }
        catch (Exception ex) when (ex is Contracts.Canonical.CanonicalizationException or InvalidOperationException or NullReferenceException or FormatException)
        {
            return "VERIFY_INTENT_MALFORMED";
        }
        // Recompute the canonical digest independently instead of trusting the supplied one.
        if (intent.ComputeDigest() != resolution.IntentDigest)
        {
            return "VERIFY_INTENT_DIGEST_MISMATCH";
        }
        if (intent.InvocationId != exec.InvocationId || resolution.InvocationId != exec.InvocationId)
        {
            return "VERIFY_INVOCATION_MISMATCH";
        }
        if (intent.Route.ServerId != resolution.Route.ServerId || intent.Route.UpstreamTool != resolution.Route.UpstreamTool || intent.Route.CredentialProfileId != resolution.Route.CredentialProfileId)
        {
            return "VERIFY_ROUTE_MISMATCH";
        }
        if (!settings.Upstreams.TryGetValue(intent.Route.ServerId, out var upstream) || upstream.Endpoint != resolution.Route.Endpoint)
        {
            return "VERIFY_ROUTE_NOT_ENROLLED";
        }
        if (!settings.CredentialProfiles.TryGetValue(intent.Route.CredentialProfileId, out var profile) || profile.Recipient != intent.Route.ServerId)
        {
            return "VERIFY_CREDENTIAL_PROFILE_REJECTED";
        }
        return null;
    }

    internal static JsonObject BuildPolicyInput(OperationIntentV1 intent, AuthorityResolution resolution, InitiatorIdentity initiator)
    {
        var context = resolution.PolicyContext;
        return new JsonObject
        {
            ["contract_version"] = 1,
            ["purpose"] = "dispatch",
            ["principal"] = new JsonObject
            {
                ["issuer"] = intent.Initiator.Issuer,
                ["subject"] = intent.Initiator.Subject,
                ["principal_type"] = initiator.PrincipalType,
                ["roles"] = new JsonArray(initiator.Roles.OrderBy(r => r, StringComparer.Ordinal).Select(r => (JsonNode)r!).ToArray()),
                ["client_id"] = intent.Initiator.ClientId,
                ["client_kind"] = context["client_kind"]?.DeepClone(),
            },
            ["delegation"] = context["delegation"]?.DeepClone(),
            ["tool"] = context["tool"]?.DeepClone(),
            ["resource"] = context["resource"]?.DeepClone(),
            ["arguments"] = intent.Arguments.DeepClone(),
        };
    }

    internal static JsonObject Project(JsonObject? structured, IReadOnlyList<string> fields)
    {
        var result = new JsonObject();
        if (structured is null)
        {
            return result;
        }
        foreach (var field in fields)
        {
            if (structured[field] is JsonValue value && value.GetValueKind() is System.Text.Json.JsonValueKind.String or System.Text.Json.JsonValueKind.Number or System.Text.Json.JsonValueKind.True or System.Text.Json.JsonValueKind.False)
            {
                result[field] = value.DeepClone();
            }
        }
        return result;
    }

    public async Task<ExecutionStatus> CancelAsync(Guid executionId, CancellationToken ct)
    {
        var exec = await db.Executions.SingleOrDefaultAsync(e => e.ExecutionId == executionId, ct);
        if (exec is null)
        {
            throw new KeyNotFoundException();
        }
        if (!IsTerminal(exec.Lifecycle) && !exec.CancellationRequested)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            exec.CancellationRequested = true;
            exec.UpdatedAt = time.GetUtcNow();
            exec.Version++;
            await db.SaveChangesAsync(ct);
            await audit.AppendAsync(new BrokerEvent("execution.cancellation.requested", exec.Lifecycle, exec.ExecutionId, exec.InvocationId), ct);
            await tx.CommitAsync(ct);
        }
        return ToStatus(exec);
    }

    private async Task<T?> RetrySameAsync<T>(Func<Task<(bool Ok, T? Value)>> call) where T : class
    {
        // Retries the SAME idempotent owner request (same ids) when the answer was lost.
        for (var i = 0; i < 3; i++)
        {
            var (ok, value) = await call();
            if (ok && value is not null)
            {
                return value;
            }
            await Task.Delay(200 * (i + 1));
        }
        return null;
    }

    private async Task<ExecutionStatus> NotExecutedAsync(ExecutionRecord exec, string reason, ScopedCredential? credential, CancellationToken ct)
    {
        metrics.Rejected(reason.StartsWith("DEPENDENCY_", StringComparison.Ordinal) ? "dependency" : reason.StartsWith("CANCEL", StringComparison.Ordinal) ? "cancelled" : "verification");
        return await FinishAsync(exec, ExecutionLifecycle.NotExecuted, EffectClassification.NotDispatched, null, ResultDisposition.None, reason, credential, ct);
    }

    private async Task<ExecutionStatus> FinishAsync(ExecutionRecord exec, string lifecycle, string effect, JsonObject? result, string disposition, string? reason, ScopedCredential? credential, CancellationToken ct)
    {
        // Earlier steps change the row with direct SQL updates (dispatch commitment, retry reset), so the
        // tracked copy may hold a stale concurrency version. Reload first; if another worker already
        // recorded a terminal outcome, keep it instead of overwriting established evidence.
        await db.Entry(exec).ReloadAsync(ct);
        if (IsTerminal(exec.Lifecycle))
        {
            await ReleaseAsync(credential, exec, ct);
            return ToStatus(exec);
        }
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var from = exec.Lifecycle;
            exec.Lifecycle = lifecycle;
            exec.Effect = effect;
            exec.Result = result;
            exec.ResultDisposition = disposition;
            exec.ReasonCode = reason;
            exec.UpdatedAt = time.GetUtcNow();
            exec.Version++;
            db.Transitions.Add(new ExecutionTransition { TransitionId = Guid.NewGuid(), ExecutionId = exec.ExecutionId, FromState = from, ToState = lifecycle, Reason = reason, At = exec.UpdatedAt });
            await db.SaveChangesAsync(ct);
            var type = effect switch
            {
                EffectClassification.Unknown => "execution.effect.uncertain",
                EffectClassification.NotDispatched => "execution.verification.rejected",
                _ => "execution.effect.established",
            };
            await audit.AppendAsync(new BrokerEvent(type, effect, exec.ExecutionId, exec.InvocationId)
            {
                ReasonCode = reason, AuthorityId = exec.AuthorityId, IntentDigest = exec.IntentDigest,
                Details = new JsonObject { ["lifecycle"] = lifecycle, ["resultDisposition"] = disposition },
            }, ct);
            await tx.CommitAsync(ct);
        }
        metrics.Effect(effect);
        await ReleaseAsync(credential, exec, ct);
        return ToStatus(exec);
    }

    // Credential cleanup is tracked independently of the effect: a failed revocation never changes the
    // execution outcome; it stays "pending" for the cleanup worker.
    private async Task ReleaseAsync(ScopedCredential? credential, ExecutionRecord exec, CancellationToken ct)
    {
        if (credential?.LeaseId is not { } leaseId)
        {
            return;
        }
        var revoked = await vault.RevokeLeaseAsync(leaseId, ct);
        var status = revoked ? "revoked" : "failed";
        await db.Leases.Where(l => l.ExecutionId == exec.ExecutionId && l.LeaseId == leaseId)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.CleanupStatus, status).SetProperty(l => l.CleanupAttempts, l => l.CleanupAttempts + 1).SetProperty(l => l.LastAttemptAt, time.GetUtcNow()), ct);
        await db.Executions.Where(e => e.ExecutionId == exec.ExecutionId).ExecuteUpdateAsync(s => s.SetProperty(e => e.CleanupStatus, revoked ? "completed" : "pending"), ct);
        exec.CleanupStatus = revoked ? "completed" : "pending";
        metrics.Cleanup(status);
    }

    private async Task TransitionAsync(ExecutionRecord exec, string to, string reason, CancellationToken ct, BrokerEvent evt)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.Transitions.Add(new ExecutionTransition { TransitionId = Guid.NewGuid(), ExecutionId = exec.ExecutionId, FromState = exec.Lifecycle, ToState = to, Reason = reason, At = time.GetUtcNow() });
        exec.Lifecycle = to;
        exec.UpdatedAt = time.GetUtcNow();
        exec.Version++;
        await db.SaveChangesAsync(ct);
        await audit.AppendAsync(evt, ct);
        await tx.CommitAsync(ct);
    }

    public static bool IsTerminal(string lifecycle) => lifecycle is ExecutionLifecycle.Completed or ExecutionLifecycle.NotExecuted or ExecutionLifecycle.OutcomeUnknown;

    public static ExecutionStatus ToStatus(ExecutionRecord e) =>
        new(e.ExecutionId, e.InvocationId, e.Lifecycle, e.Effect, e.ResultDisposition, e.Result?.DeepClone().AsObject(), e.ReasonCode, IsTerminal(e.Lifecycle), e.CleanupStatus);
}
