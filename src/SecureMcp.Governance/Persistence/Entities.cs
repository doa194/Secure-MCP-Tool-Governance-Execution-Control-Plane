// Governance-owned persistent records (ADR-10.02). Stable identities, immutable revisions and
// immutable intent are separate from mutable lifecycle state. Security-critical transitions on these
// tables are performed with conditional SQL in the owning modules, never through generic updates.
using System.Text.Json.Nodes;

namespace SecureMcp.Governance.Persistence;

public sealed class RegisteredServer
{
    public string ServerId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Endpoint { get; set; } = "";
    public string EnrollmentState { get; set; } = "enrolled";
    public string MetadataCredentialProfileId { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class RegisteredTool
{
    public string ToolId { get; set; } = "";
    public string ServerId { get; set; } = "";
    public string ExposedName { get; set; } = "";
    public bool Enabled { get; set; }
    public int? ActiveRevision { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

public sealed class ToolRevision
{
    public string ToolId { get; set; } = "";
    public int Revision { get; set; }
    public string UpstreamName { get; set; } = "";
    public string? Title { get; set; }
    public string Description { get; set; } = "";
    public JsonObject InputSchema { get; set; } = new();
    public JsonObject? OutputSchema { get; set; }
    public JsonObject ArgumentMapping { get; set; } = new();
    public string? ResourceArgument { get; set; }
    public string ResourceKind { get; set; } = "";
    public string BaselineRisk { get; set; } = "low";
    public string EffectClass { get; set; } = "read";
    public string RetrySafety { get; set; } = "non_idempotent";
    public bool SupportsDeferred { get; set; }
    public string CredentialProfileId { get; set; } = "";
    public JsonObject ResultProjection { get; set; } = new();
    public string ContractDigest { get; set; } = "";
    // Digest of the upstream definition observed (via the Broker) when this revision was reviewed.
    public string? ExpectedUpstreamDigest { get; set; }
    public string TrustState { get; set; } = "candidate";
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ToolObservation
{
    public Guid ObservationId { get; set; }
    public string ServerId { get; set; } = "";
    public string UpstreamName { get; set; } = "";
    public string ObservedDigest { get; set; } = "";
    public string Classification { get; set; } = "";
    public DateTimeOffset ObservedAt { get; set; }
}

public sealed class TrustTransition
{
    public Guid TransitionId { get; set; }
    public string ToolId { get; set; } = "";
    public int? Revision { get; set; }
    public string Action { get; set; } = "";
    public string FromState { get; set; } = "";
    public string ToState { get; set; } = "";
    public string Actor { get; set; } = "";
    public string? Reason { get; set; }
    public DateTimeOffset At { get; set; }
}

public sealed class ProtectedResource
{
    public string ResourceId { get; set; } = "";
    public string ResourceKind { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Environment { get; set; } = "";
    public string Criticality { get; set; } = "standard";
    public bool Active { get; set; } = true;
}

public sealed class RegisteredClient
{
    public string ClientId { get; set; } = "";
    public string Kind { get; set; } = "direct";
    public string? AgentId { get; set; }
    public bool Enabled { get; set; } = true;
}

public sealed class CredentialProfile
{
    public string ProfileId { get; set; } = "";
    public string CredentialType { get; set; } = "";
    public string SecretReference { get; set; } = "";
    public string IntendedRecipient { get; set; } = "";
    public string AllowedEnvironment { get; set; } = "";
    public string AcquisitionMode { get; set; } = "just-in-time";
}

public sealed class PolicyRelease
{
    public string Revision { get; set; } = "";
    public string ArtifactDigest { get; set; } = "";
    public string SourceReference { get; set; } = "";
    public int ContractVersion { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class PolicyActivation
{
    public Guid ActivationId { get; set; }
    public string Revision { get; set; } = "";
    public string Action { get; set; } = "";
    public string Actor { get; set; } = "";
    public string? ObservedRevision { get; set; }
    public DateTimeOffset At { get; set; }
}

public sealed class SecurityGate
{
    public string GateId { get; set; } = "platform";
    public string State { get; set; } = "closed";
    public long Generation { get; set; }
    public string? RequiredPolicyRevision { get; set; }
    public string? Reason { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class PolicyDecisionRecord
{
    public Guid DecisionId { get; set; }
    public Guid? InvocationId { get; set; }
    public string Purpose { get; set; } = "";
    public string Outcome { get; set; } = "";
    public string? EffectiveRisk { get; set; }
    public string? PolicyRevision { get; set; }
    public JsonArray ReasonCodes { get; set; } = [];
    public JsonArray Obligations { get; set; } = [];
    public string SubjectRef { get; set; } = "";
    public DateTimeOffset EvaluatedAt { get; set; }
}

public sealed class DelegationGrant
{
    public Guid GrantId { get; set; }
    public string Issuer { get; set; } = "";
    public string Subject { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string Purpose { get; set; } = "";
    public JsonArray AllowedTools { get; set; } = [];
    public JsonArray AllowedEnvironments { get; set; } = [];
    public string MaxRisk { get; set; } = "medium";
    public string Status { get; set; } = "active";
    public DateTimeOffset IssuedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? RevokedBy { get; set; }
    public int Version { get; set; }
}

public sealed class Invocation
{
    public Guid InvocationId { get; set; }
    public string? TaskId { get; set; }
    public string? SubmissionKey { get; set; }
    public string RequestFingerprint { get; set; } = "";
    public string ToolId { get; set; } = "";
    public string ExposedName { get; set; } = "";
    public int ContractRevision { get; set; }
    public JsonObject Intent { get; set; } = new();
    public string IntentDigest { get; set; } = "";
    public string InitiatorIssuer { get; set; } = "";
    public string InitiatorSubject { get; set; } = "";
    public string ClientId { get; set; } = "";
    public Guid? DelegationId { get; set; }
    public string ResourceId { get; set; } = "";
    public string EffectiveRisk { get; set; } = "";
    public Guid? DecisionId { get; set; }
    public string State { get; set; } = "";
    public string Outcome { get; set; } = "";
    public string StatusMessage { get; set; } = "";
    public Guid? ExecutionId { get; set; }
    public string? Effect { get; set; }
    public JsonObject? Result { get; set; }
    public bool ResultIsError { get; set; }
    public bool TaskRequested { get; set; }
    public bool CancellationRequested { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

public sealed class ApprovalRequest
{
    public Guid ApprovalId { get; set; }
    public Guid InvocationId { get; set; }
    public string IntentDigest { get; set; } = "";
    public Guid DecisionId { get; set; }
    public string State { get; set; } = "pending";
    public string RequesterIssuer { get; set; } = "";
    public string RequesterSubject { get; set; } = "";
    public string EffectiveRisk { get; set; } = "";
    public DateTimeOffset ReviewDeadline { get; set; }
    public DateTimeOffset? UsableUntil { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

public sealed class ApprovalDecision
{
    public Guid DecisionRecordId { get; set; }
    public Guid ApprovalId { get; set; }
    public string ReviewerIssuer { get; set; } = "";
    public string ReviewerSubject { get; set; } = "";
    public string Decision { get; set; } = "";
    public string ReviewedDigest { get; set; } = "";
    public string? Reason { get; set; }
    public Guid EligibilityDecisionId { get; set; }
    public DateTimeOffset DecidedAt { get; set; }
}

public sealed class ExecutionAuthority
{
    public Guid AuthorityId { get; set; }
    public Guid InvocationId { get; set; }
    public string IntentDigest { get; set; } = "";
    public Guid? ApprovalId { get; set; }
    public Guid DecisionId { get; set; }
    public string PolicyRevision { get; set; } = "";
    public string IntendedRecipient { get; set; } = "";
    public JsonArray Obligations { get; set; } = [];
    public string State { get; set; } = "available";
    public DateTimeOffset IssuedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public Guid? ExecutionId { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public long SecurityGeneration { get; set; }
    public int Version { get; set; }
}

public sealed class DispatchCommitment
{
    public Guid AttemptId { get; set; }
    public Guid ExecutionId { get; set; }
    public Guid AuthorityId { get; set; }
    public long SecurityGeneration { get; set; }
    public DateTimeOffset CommittedAt { get; set; }
}

public sealed class ClarificationInteraction
{
    public string InteractionId { get; set; } = "";
    public string Issuer { get; set; } = "";
    public string Subject { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string ToolId { get; set; } = "";
    public string FieldName { get; set; } = "";
    public JsonArray OfferedValues { get; set; } = [];
    public JsonObject Arguments { get; set; } = new();
    public string State { get; set; } = "open";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class AuditEventRecord
{
    public string StreamId { get; set; } = "";
    public long Sequence { get; set; }
    public Guid EventId { get; set; }
    public string EventType { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public JsonObject Body { get; set; } = new();
    public string PreviousHash { get; set; } = "";
    public string EventHash { get; set; } = "";
}

public sealed class AuditHeadRecord
{
    public string StreamId { get; set; } = "";
    public long Sequence { get; set; }
    public string HeadHash { get; set; } = "";
}
