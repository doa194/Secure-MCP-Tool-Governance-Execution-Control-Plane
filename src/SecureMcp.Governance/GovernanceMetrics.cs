// Governance-owned operational metrics (ADR-12.02). Labels are bounded enumerations only:
// no user, invocation, trace or resource identifiers ever become label values.
using System.Diagnostics.Metrics;

namespace SecureMcp.Governance;

public sealed class GovernanceMetrics
{
    public const string MeterName = "SecureMcp.Governance";
    private static readonly HashSet<string> KnownOutcomes = [.. Contracts.V1.GovernedOutcome.All];
    private static readonly HashSet<string> KnownDecisions = ["ALLOW", "DENY", "APPROVAL_REQUIRED", "unavailable", "contract_invalid"];

    private readonly Counter<long> _decisions;
    private readonly Counter<long> _outcomes;
    private readonly Counter<long> _approvalTransitions;
    private readonly Histogram<double> _decisionDuration;
    private long _pendingApprovals = -1;
    private long _dispatchedOpen = -1;

    public GovernanceMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _decisions = meter.CreateCounter<long>("governance.decisions", description: "Governance policy decisions by outcome");
        _outcomes = meter.CreateCounter<long>("governance.invocation.outcomes", description: "Terminal or lifecycle invocation outcomes");
        _approvalTransitions = meter.CreateCounter<long>("governance.approval.transitions");
        _decisionDuration = meter.CreateHistogram<double>("governance.decision.duration", unit: "s");
        // Durable-state gauges are refreshed from the database by the lifecycle worker; -1 means unknown.
        meter.CreateObservableGauge("governance.approval.pending", () => _pendingApprovals);
        meter.CreateObservableGauge("governance.invocations.in_flight", () => _dispatchedOpen);
    }

    public void Decision(string outcome, TimeSpan duration)
    {
        var label = KnownDecisions.Contains(outcome) ? outcome : "other";
        _decisions.Add(1, new KeyValuePair<string, object?>("outcome", label));
        _decisionDuration.Record(duration.TotalSeconds, new KeyValuePair<string, object?>("outcome", label));
    }

    public void Outcome(string outcome) => _outcomes.Add(1, new KeyValuePair<string, object?>("outcome", KnownOutcomes.Contains(outcome) ? outcome : "other"));

    public void ApprovalTransition(string to) => _approvalTransitions.Add(1, new KeyValuePair<string, object?>("to", to));

    public void SetDurableGauges(long pendingApprovals, long inFlight)
    {
        Interlocked.Exchange(ref _pendingApprovals, pendingApprovals);
        Interlocked.Exchange(ref _dispatchedOpen, inFlight);
    }
}
