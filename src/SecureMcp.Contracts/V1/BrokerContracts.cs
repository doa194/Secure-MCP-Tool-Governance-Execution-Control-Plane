// Version 1 of the authenticated internal contracts owned by the Secure Execution Broker.
// Only the Governance workload may call these endpoints. A submission carries references only;
// the Broker resolves the bound intent from Governance and verifies it independently.
using System.Text.Json.Nodes;

namespace SecureMcp.Contracts.V1;

public sealed record ExecutionSubmission(Guid AuthorityId, Guid InvocationId, bool WaitForOutcome);

// Logical lifecycle labels (ADR-08.05). They describe Broker progress, not business success.
public static class ExecutionLifecycle
{
    public const string Preparing = "preparing";
    public const string Admitted = "admitted";
    public const string Dispatching = "dispatching";
    public const string Completed = "completed";
    public const string NotExecuted = "not_executed";
    public const string OutcomeUnknown = "outcome_unknown";
}

// External effect classification, kept separate from result validity and delivery.
public static class EffectClassification
{
    public const string NotDispatched = "not_dispatched";
    public const string ConfirmedNoEffect = "confirmed_no_effect";
    public const string ConfirmedSuccess = "confirmed_success";
    public const string ConfirmedFailure = "confirmed_failure";
    public const string Unknown = "unknown";
}

public static class ResultDisposition
{
    public const string Available = "available";
    public const string Withheld = "withheld";
    public const string Invalid = "invalid";
    public const string None = "none";
}

public sealed record ExecutionStatus(
    Guid ExecutionId,
    Guid InvocationId,
    string Lifecycle,
    string Effect,
    string ResultDisposition,
    JsonObject? Result,
    string? ReasonCode,
    bool Terminal,
    string CleanupStatus);

public sealed record ExecutionCancelRequest(Guid ExecutionId, string Reason);

public sealed record MetadataObserveRequest(string ServerId, string Endpoint, string MetadataCredentialProfileId);

public sealed record ObservedTool(string Name, string? Description, JsonObject InputSchema, JsonObject? Annotations);

public sealed record MetadataObserveResponse(string ServerId, string Outcome, IReadOnlyList<ObservedTool> Tools, DateTimeOffset ObservedAt);

public sealed record AuditHead(string StreamId, long Sequence, string HeadHash);
