// The governed invocation pipeline (ADR-04.05, ADR-07, ADR-08). For every tools/call relayed by the Gateway:
//   enrolled client -> approved capability -> (optional clarification) -> strict schema validation ->
//   trusted resource resolution -> delegation -> immutable intent + digest -> OPA decision (with the actual
//   loaded policy revision checked against the security gate) -> durable record + audit -> outcome.
// ALLOW leads to single-use authority and independent Broker verification; APPROVAL_REQUIRED creates a
// durable review; DENY never dispatches. Missing context, unknown policy results or unavailable
// dependencies always fail closed. Model text and caller fields are inputs to validate, never authority.
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Contracts.Canonical;
using SecureMcp.Contracts.Intent;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Modules.Approvals;
using SecureMcp.Governance.Modules.Delegation;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Modules.Identity;
using SecureMcp.Governance.Modules.Policy;
using SecureMcp.Governance.Modules.Registry;
using SecureMcp.Governance.Persistence;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Governance.Modules.Operations;

public sealed class InvocationCoordinator(
    GovernanceDbContext db,
    RegistryService registry,
    DelegationService delegations,
    OpaPolicyClient opa,
    SecurityGateService gate,
    ApprovalService approvals,
    ClarificationService clarifications,
    ExecutionProgression progression,
    OperationService operations,
    CurrentIdentityClient identity,
    GovernanceAudit audit,
    GovernanceMetrics metrics,
    TimeProvider time)
{
    public static readonly ActivitySource Source = new("SecureMcp.Governance");

    public async Task<InvocationResponse> HandleAsync(VerifiedPrincipal subject, InvocationRequest request, CancellationToken ct)
    {
        using var activity = Source.StartActivity("governance.invocation");
        activity?.SetTag("mcp.tool", request.ToolName.Length <= 80 ? request.ToolName : "oversized");

        var client = await registry.GetClientAsync(request.Context.ClientId, ct);
        if (client is null)
        {
            await AuditDenialAsync(subject, null, "CLIENT_NOT_ENROLLED", request.ToolName, ct);
            return Simple(GovernedOutcome.Denied, "CLIENT_NOT_ENROLLED", "This client is not enrolled for governed access.");
        }

        if (PlatformTools.IsPlatformTool(request.ToolName))
        {
            return await operations.HandlePlatformToolAsync(subject, request, ct);
        }

        var (capStatus, capability) = await registry.ResolveAsync(request.ToolName, ct);
        if (capStatus != CapabilityStatus.Available)
        {
            // Unknown, disabled, quarantined and unenrolled tools are indistinguishable to the caller.
            await AuditDenialAsync(subject, null, capStatus == CapabilityStatus.Unknown ? "TOOL_UNKNOWN" : "CAPABILITY_NOT_AVAILABLE", request.ToolName, ct);
            return Simple(GovernedOutcome.UnknownTool, "TOOL_UNKNOWN", $"Unknown tool: {Truncate(request.ToolName)}");
        }
        var revision = capability!.Revision;

        var arguments = request.Arguments?.DeepClone().AsObject() ?? new JsonObject();
        if (request.Continuation is { } continuation)
        {
            var (merged, error) = await clarifications.ResumeAsync(subject.Issuer, subject.Subject, client.ClientId, capability.Tool.ToolId, continuation, ct);
            if (merged is null)
            {
                return Simple(GovernedOutcome.ValidationFailed, error!, "The clarification response is not valid for this request.");
            }
            arguments = merged;
        }

        DelegationGrant? grant = null;
        if (client.Kind == "agent")
        {
            grant = await delegations.ResolveActiveAsync(subject.Issuer, subject.Subject, client.ClientId, request.Context.DelegationReference, ct);
        }
        var principal = new PolicyPrincipal(subject.Issuer, subject.Subject, subject.PrincipalType, subject.Roles, client.ClientId, client.Kind);

        // Pre-execution clarification: ask for the resource only among values this principal could use.
        if (revision.ResourceArgument is { } resourceArg && !arguments.ContainsKey(resourceArg) && request.ClarificationSupported && request.Continuation is null)
        {
            var options = new List<ClarificationOption>();
            foreach (var candidate in await registry.ListResourcesAsync(revision.ResourceKind, ct))
            {
                var preview = await opa.EvaluateDecisionAsync("securemcp/invocation/decision",
                    PolicyInputBuilder.Invocation("preview", principal, grant, capability, candidate, new JsonObject()), ct);
                if (preview.IsAllow || preview.IsApprovalRequired)
                {
                    options.Add(new ClarificationOption(candidate.ResourceId, $"{candidate.DisplayName} ({candidate.Environment})"));
                }
            }
            if (options.Count == 0)
            {
                return Simple(GovernedOutcome.Denied, "NO_ELIGIBLE_RESOURCES", "There is no resource you are permitted to use with this tool.");
            }
            var clarification = await clarifications.CreateAsync(subject.Issuer, subject.Subject, client.ClientId, capability.Tool.ToolId, resourceArg,
                resourceArg, options, arguments, ct);
            return new InvocationResponse(GovernedOutcome.ClarificationRequired, null, null, clarification.Message, null, clarification, null);
        }

        var validation = ToolContract.ValidateArguments(revision.InputSchema, arguments);
        if (!validation.Valid)
        {
            return Simple(GovernedOutcome.ValidationFailed, "ARGUMENTS_INVALID", $"Invalid arguments: {Truncate(validation.Error ?? "")}");
        }

        // Resource attributes come from the trusted registry, never from caller-supplied labels.
        var resourceId = revision.ResourceArgument is { } ra ? (string?)arguments[ra] : null;
        var resource = resourceId is null ? null : await registry.GetResourceAsync(resourceId, revision.ResourceKind, ct);
        if (resource is null)
        {
            await AuditDenialAsync(subject, null, "RESOURCE_NOT_PERMITTED", request.ToolName, ct);
            return Simple(GovernedOutcome.Denied, "RESOURCE_NOT_PERMITTED", "The requested resource is not available to you.");
        }

        var fingerprint = CanonicalJson.Sha256Digest(new JsonObject { ["tool"] = capability.Tool.ToolId, ["arguments"] = arguments.DeepClone(), ["client"] = client.ClientId });
        if (request.SubmissionKey is { Length: > 0 } key)
        {
            if (key.Length > 100)
            {
                return Simple(GovernedOutcome.ValidationFailed, "SUBMISSION_KEY_INVALID", "Submission key is too long.");
            }
            var existing = await db.Invocations.AsNoTracking().SingleOrDefaultAsync(i =>
                i.InitiatorIssuer == subject.Issuer && i.InitiatorSubject == subject.Subject && i.ClientId == client.ClientId && i.SubmissionKey == key, ct);
            if (existing is not null)
            {
                // Same key + same request returns the existing lifecycle; a changed request conflicts.
                return existing.RequestFingerprint == fingerprint
                    ? OperationProjector.Response(existing, "DUPLICATE_SUBMISSION")
                    : Simple(GovernedOutcome.ValidationFailed, "SUBMISSION_KEY_CONFLICT", "This submission key was already used for a different request.");
            }
        }

        var invocationId = Guid.NewGuid();
        var upstreamArguments = ToolContract.MapArguments(revision.ArgumentMapping, arguments);
        if (revision.RetrySafety is "non_idempotent" or "idempotent_key")
        {
            // Stable logical operation key (not per attempt) used by targets for receipts/deduplication.
            upstreamArguments["operationKey"] = invocationId.ToString();
        }
        var intent = new OperationIntentV1(
            invocationId,
            new IntentCapability(capability.Tool.ToolId, capability.Tool.ExposedName, revision.Revision, revision.ContractDigest),
            new IntentRoute(capability.Server.ServerId, revision.UpstreamName, revision.CredentialProfileId),
            new IntentTarget(resource.ResourceId, resource.Environment, resource.Criticality),
            arguments,
            upstreamArguments,
            new IntentInitiator(subject.Issuer, subject.Subject, client.ClientId, grant?.GrantId.ToString()));
        var intentNode = intent.ToCanonicalNode();
        var digest = CanonicalJson.Sha256Digest(intentNode);

        var started = Stopwatch.GetTimestamp();
        var decision = await opa.EvaluateDecisionAsync("securemcp/invocation/decision",
            PolicyInputBuilder.Invocation("invocation", principal, grant, capability, resource, arguments), ct);
        metrics.Decision(decision.Status == PolicyStatus.Decided ? decision.Outcome : decision.Status == PolicyStatus.Unavailable ? "unavailable" : "contract_invalid",
            Stopwatch.GetElapsedTime(started));

        var snapshot = await gate.GetAsync(ct);
        if (decision.Status != PolicyStatus.Decided || !snapshot.IsOpen || decision.ObservedRevision != snapshot.RequiredPolicyRevision)
        {
            // Technical inability to decide is reported as unavailable, never as a policy denial.
            var reason = decision.Status != PolicyStatus.Decided ? decision.ReasonCodes[0] : "POLICY_REVISION_NOT_ACTIVE";
            await audit.AppendStandaloneAsync(new AuditEvent("policy.evaluation.unavailable", "unavailable", new JsonObject { ["tool"] = capability.Tool.ExposedName })
            {
                ReasonCode = reason, ActorType = "human", ActorRef = subject.Subject, PolicyRevision = decision.ObservedRevision,
            }, ct);
            return Simple(GovernedOutcome.Unavailable, reason, "Authorization could not be established right now; nothing was executed.");
        }
        activity?.SetTag("governance.decision", decision.Outcome);
        activity?.SetTag("governance.risk", decision.EffectiveRisk);

        var now = time.GetUtcNow();
        var decisionRecord = new PolicyDecisionRecord
        {
            DecisionId = Guid.NewGuid(),
            InvocationId = invocationId,
            Purpose = "invocation",
            Outcome = decision.Outcome,
            EffectiveRisk = decision.EffectiveRisk,
            PolicyRevision = decision.ObservedRevision,
            ReasonCodes = new JsonArray(decision.ReasonCodes.Select(r => (JsonNode)r!).ToArray()),
            Obligations = new JsonArray(decision.Obligations.Select(o => (JsonNode)o!).ToArray()),
            SubjectRef = subject.Subject,
            EvaluatedAt = now,
        };
        var invocation = new Invocation
        {
            InvocationId = invocationId,
            SubmissionKey = request.SubmissionKey is { Length: > 0 } ? request.SubmissionKey : null,
            RequestFingerprint = fingerprint,
            ToolId = capability.Tool.ToolId,
            ExposedName = capability.Tool.ExposedName,
            ContractRevision = revision.Revision,
            Intent = intentNode,
            IntentDigest = digest,
            InitiatorIssuer = subject.Issuer,
            InitiatorSubject = subject.Subject,
            ClientId = client.ClientId,
            DelegationId = grant?.GrantId,
            ResourceId = resource.ResourceId,
            EffectiveRisk = decision.EffectiveRisk,
            DecisionId = decisionRecord.DecisionId,
            TaskRequested = request.TaskRequested,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var deferred = request.TaskRequested && revision.SupportsDeferred;
        if (deferred && !decision.IsDeny)
        {
            invocation.TaskId = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        ApprovalRequest? approval = null;
        if (decision.IsDeny)
        {
            (invocation.State, invocation.Outcome, invocation.Effect) = ("denied", GovernedOutcome.Denied, "not_dispatched");
            invocation.StatusMessage = $"Denied by policy ({string.Join(", ", decision.ReasonCodes.Take(3))}). Nothing was executed.";
        }
        else if (decision.IsApprovalRequired)
        {
            (invocation.State, invocation.Outcome) = ("pending_approval", GovernedOutcome.PendingApproval);
            invocation.StatusMessage = "Not executed yet: human approval is required. Approval in chat or tool arguments is not accepted.";
        }
        else
        {
            (invocation.State, invocation.Outcome) = deferred ? ("accepted", GovernedOutcome.Accepted) : ("allowed", GovernedOutcome.Accepted);
            invocation.StatusMessage = "Accepted for governed execution; not executed yet.";
        }

        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            db.PolicyDecisions.Add(decisionRecord);
            db.Invocations.Add(invocation);
            if (decision.IsApprovalRequired)
            {
                approval = approvals.CreatePending(invocation, decisionRecord.DecisionId);
            }
            await db.SaveChangesAsync(ct);
            await audit.AppendAsync(new AuditEvent("policy.evaluation.decided", decision.Outcome, new JsonObject
            {
                ["tool"] = capability.Tool.ExposedName,
                ["resource"] = resource.ResourceId,
                ["risk"] = decision.EffectiveRisk,
                ["reasons"] = new JsonArray(decision.ReasonCodes.Select(r => (JsonNode)r!).ToArray()),
                ["clientId"] = client.ClientId,
                ["delegationId"] = grant?.GrantId.ToString(),
            })
            {
                InvocationId = invocationId, IntentDigest = digest, PolicyRevision = decision.ObservedRevision, ActorType = "human", ActorRef = subject.Subject,
            }, ct);
            if (approval is not null)
            {
                await audit.AppendAsync(new AuditEvent("approval.created", "pending", new JsonObject { ["reviewDeadline"] = approval.ReviewDeadline.ToString("O") })
                {
                    InvocationId = invocationId, ApprovalId = approval.ApprovalId, IntentDigest = digest, ActorType = "workload", ActorRef = "governance-service",
                }, ct);
            }
            await tx.CommitAsync(ct);
        }
        metrics.Outcome(invocation.Outcome);

        if (!decision.IsAllow || deferred)
        {
            return OperationProjector.Response(invocation, decision.ReasonCodes.FirstOrDefault());
        }

        // Immediate path. High-risk work never reaches here (it requires approval); obligations that ask for
        // authoritative current identity are honoured before authority is issued.
        if (decision.Obligations.Contains("current_identity_revalidation"))
        {
            var (status, current) = await identity.GetAsync(subject.Subject, ct);
            if (status != CurrentIdentityStatus.Established || current is not { Exists: true, Enabled: true })
            {
                await progression.FinishAsync(invocationId, "failed", status == CurrentIdentityStatus.Established ? GovernedOutcome.Denied : GovernedOutcome.Unavailable,
                    "not_dispatched", null, true, "Current identity could not be established; nothing was executed.", "CURRENT_IDENTITY", ct);
                return OperationProjector.Response(await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == invocationId, ct));
            }
        }
        var finished = await progression.IssueAndDispatchAsync(invocationId, decision.ObservedRevision!, decisionRecord.DecisionId, decision.Obligations, waitForOutcome: true, ct);
        return OperationProjector.Response(finished);
    }

    private async Task AuditDenialAsync(VerifiedPrincipal subject, Guid? invocationId, string reason, string toolName, CancellationToken ct) =>
        await audit.AppendStandaloneAsync(new AuditEvent("invocation.rejected", "denied", new JsonObject { ["tool"] = Truncate(toolName) })
        {
            ReasonCode = reason, InvocationId = invocationId, ActorType = "human", ActorRef = subject.Subject,
        }, ct);

    private static InvocationResponse Simple(string outcome, string reason, string message) => new(outcome, null, reason, message, null, null, null);

    private static string Truncate(string value) => value.Length <= 80 ? value : value[..80];
}
