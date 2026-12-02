// Broker-owned operational metrics (ADR-12.02). Bounded label values only.
using System.Diagnostics.Metrics;

namespace SecureMcp.Broker;

public sealed class BrokerMetrics
{
    public const string MeterName = "SecureMcp.Broker";
    private readonly Counter<long> _verifications;
    private readonly Counter<long> _attempts;
    private readonly Counter<long> _effects;
    private readonly Counter<long> _rejections;
    private readonly Counter<long> _credentials;
    private readonly Counter<long> _cleanup;
    private long _unknownOutcomes = -1;
    private long _pendingCleanup = -1;
    private long _pendingWork = -1;

    public BrokerMetrics(IMeterFactory factory)
    {
        var meter = factory.Create(MeterName);
        _verifications = meter.CreateCounter<long>("broker.verifications");
        _attempts = meter.CreateCounter<long>("broker.dispatch.attempts");
        _effects = meter.CreateCounter<long>("broker.effect.outcomes");
        _rejections = meter.CreateCounter<long>("broker.not_executed");
        _credentials = meter.CreateCounter<long>("broker.credential.acquisitions");
        _cleanup = meter.CreateCounter<long>("broker.credential.cleanup");
        meter.CreateObservableGauge("broker.executions.unknown_outcomes", () => _unknownOutcomes);
        meter.CreateObservableGauge("broker.credential.cleanup_pending", () => _pendingCleanup);
        meter.CreateObservableGauge("broker.executions.pending_work", () => _pendingWork);
    }

    public void Verification(string outcome) => _verifications.Add(1, new KeyValuePair<string, object?>("outcome", outcome));
    public void Attempt(string effect) => _attempts.Add(1, new KeyValuePair<string, object?>("effect", effect));
    public void Effect(string effect) => _effects.Add(1, new KeyValuePair<string, object?>("effect", effect));
    public void Rejected(string category) => _rejections.Add(1, new KeyValuePair<string, object?>("category", category));
    public void CredentialAcquisition(string status) => _credentials.Add(1, new KeyValuePair<string, object?>("status", status));
    public void Cleanup(string status) => _cleanup.Add(1, new KeyValuePair<string, object?>("status", status));

    public void SetDurableGauges(long unknownOutcomes, long pendingCleanup, long pendingWork)
    {
        Interlocked.Exchange(ref _unknownOutcomes, unknownOutcomes);
        Interlocked.Exchange(ref _pendingCleanup, pendingCleanup);
        Interlocked.Exchange(ref _pendingWork, pendingWork);
    }
}
