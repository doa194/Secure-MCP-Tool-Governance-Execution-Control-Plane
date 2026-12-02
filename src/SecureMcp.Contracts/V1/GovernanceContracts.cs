// Version 1 of the authenticated internal HTTP/JSON contracts owned by the Governance Service.
// Callers: the Gateway (discovery, invocation, lifecycle, evidence) and the Broker (authority
// resolution, conditional consumption, dispatch commitment). Fields here are requests and typed
// outcomes only; none of them is proof of authority by itself, and receivers re-validate everything.
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SecureMcp.Contracts.V1;

public static class ContractRoutes
{
    public const string Discovery = "/internal/v1/discovery";
    public const string Invocations = "/internal/v1/invocations";
    public const string OperationStatus = "/internal/v1/operations/status";
    public const string OperationCancel = "/internal/v1/operations/cancel";
    public const string ResourceRead = "/internal/v1/resources/read";
    public const string GatewayEvidence = "/internal/v1/evidence";
    public const string AuthorityResolve = "/internal/v1/authorities/resolve";
    public const string AuthorityConsume = "/internal/v1/authorities/consume";
    public const string DispatchCommitment = "/internal/v1/commitments";
    public const string BrokerExecutions = "/internal/v1/executions";
    public const string BrokerMetadataObserve = "/internal/v1/metadata/observe";
    public const string BrokerAuditHead = "/internal/v1/audit/head";
}

// Governed outcome categories shared by Governance, Gateway and Agent. Unknown values must be
// treated as failures by every receiver (fail closed), never as success.
public static class GovernedOutcome
{
    public const string Completed = "completed";
    public const string Denied = "denied";
    public const string ValidationFailed = "validation_failed";
    public const string UnknownTool = "unknown_tool";
    public const string ClarificationRequired = "clarification_required";
    public const string PendingApproval = "pending_approval";
    public const string Accepted = "accepted";
    public const string Rejected = "rejected";
    public const string Expired = "expired";
    public const string Cancelled = "cancelled";
    public const string Failed = "failed";
    public const string Uncertain = "uncertain";
    public const string Unavailable = "unavailable";
    public const string Unauthenticated = "unauthenticated";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Completed, Denied, ValidationFailed, UnknownTool, ClarificationRequired, PendingApproval, Accepted,
        Rejected, Expired, Cancelled, Failed, Uncertain, Unavailable, Unauthenticated,
    };

    public static bool IsTerminal(string outcome) => outcome is Completed or Denied or ValidationFailed or UnknownTool
        or Rejected or Expired or Cancelled or Failed or Uncertain;
}

// Ingress context supplied by the Gateway. The human subject is NOT taken from these fields:
// Governance reads it from the separately validated subject-evidence token.
public sealed record IngressContext(string ClientId, string? DelegationReference, string ProtocolVersion, string? McpRequestId);

public sealed record DiscoveryRequest(IngressContext Context);

public sealed record ExposedTool(
    string Name,
    string? Title,
    string Description,
    JsonElement InputSchema,
    JsonElement? OutputSchema,
    bool ReadOnly,
    bool SupportsDeferredExecution,
    int ContractRevision);

public sealed record ExposedResource(string Uri, string Name, string Description, string MimeType);

public sealed record DiscoveryResponse(IReadOnlyList<ExposedTool> Tools, IReadOnlyList<ExposedResource> Resources, string PolicyRevision);

// Continuation of an earlier clarification (MRTR). InteractionId is an opaque server-side reference
// and the responses are untrusted requester input that Governance validates against what it offered.
public sealed record ClarificationContinuation(string InteractionId, IReadOnlyDictionary<string, JsonElement> Responses);

public sealed record InvocationRequest(
    IngressContext Context,
    string ToolName,
    JsonObject? Arguments,
    string? SubmissionKey,
    bool TaskRequested,
    bool ClarificationSupported,
    ClarificationContinuation? Continuation);

public sealed record ClarificationOption(string Value, string Title);

public sealed record ClarificationRequest(string InteractionId, string Message, string FieldName, string FieldTitle, IReadOnlyList<ClarificationOption> Options);

public sealed record ToolResultPayload(JsonObject? StructuredContent, string Text, bool IsError);

public sealed record TaskProjection(
    string TaskId,
    string Status,
    string? StatusMessage,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastUpdatedAt,
    long? TtlMs,
    long? PollIntervalMs);

public sealed record InvocationResponse(
    string Outcome,
    Guid? OperationId,
    string? ReasonCode,
    string Message,
    ToolResultPayload? Result,
    ClarificationRequest? Clarification,
    TaskProjection? Task);

public sealed record OperationStatusRequest(IngressContext Context, Guid? OperationId, string? TaskId);

public sealed record OperationStatusResponse(
    Guid OperationId,
    string Outcome,
    string LifecycleState,
    string? EffectClassification,
    string StatusMessage,
    bool Terminal,
    ToolResultPayload? Result,
    TaskProjection? Task);

public sealed record OperationCancelRequest(IngressContext Context, Guid? OperationId, string? TaskId);

public sealed record OperationCancelResponse(Guid OperationId, string Outcome, string Message);

public sealed record ResourceReadRequest(IngressContext Context, string Uri);

public sealed record ResourceReadResponse(string Outcome, string Uri, string? MimeType, string? Text);

// Narrow evidence contract: the Gateway can report ingress observations but cannot assert
// approvals, authority consumption or execution results (enforced by an allowlist in Governance).
public sealed record GatewayEvidenceRequest(string EventType, string Outcome, string? ReasonCode, string? ClientId, string? ProtocolVersion);

// ---- Broker-facing authority contracts (Broker -> Governance) ----

public sealed record AuthorityResolveRequest(Guid AuthorityId, Guid InvocationId);

public sealed record AuthorityRoute(string ServerId, string Endpoint, string UpstreamTool, string CredentialProfileId, string RetrySafety, IReadOnlyList<string> ResultFields, string EffectClass);

public sealed record AuthorityResolution(
    Guid AuthorityId,
    Guid InvocationId,
    string State,
    string IntendedRecipient,
    DateTimeOffset ExpiresAt,
    JsonObject Intent,
    string IntentDigest,
    Guid? ApprovalId,
    string PolicyRevision,
    IReadOnlyList<string> Obligations,
    AuthorityRoute Route,
    string EffectiveRisk,
    long SecurityGeneration,
    JsonObject PolicyContext);

public sealed record AuthorityConsumeRequest(Guid AuthorityId, Guid InvocationId, Guid ExecutionId, string VerifiedDigest);

public static class ConsumptionOutcome
{
    public const string Consumed = "consumed";
    public const string AlreadyConsumedBySameExecution = "already_consumed_same_execution";
    public const string Conflict = "conflict";
    public const string Expired = "expired";
    public const string Invalidated = "invalidated";
    public const string NotFound = "not_found";
    public const string DigestMismatch = "digest_mismatch";
    public const string Blocked = "blocked";
}

public sealed record AuthorityConsumeResponse(string Outcome, Guid? ExecutionId, string? ReasonCode);

public sealed record DispatchCommitmentRequest(Guid AuthorityId, Guid InvocationId, Guid ExecutionId, Guid AttemptId, string VerifiedDigest, long WorkGeneration);

public static class CommitmentOutcome
{
    public const string Committed = "committed";
    public const string AlreadyCommitted = "already_committed";
    public const string Rejected = "rejected";
}

public sealed record DispatchCommitmentResponse(string Outcome, string? ReasonCode);
