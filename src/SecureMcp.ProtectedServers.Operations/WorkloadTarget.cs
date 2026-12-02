// The isolated synthetic target behind operations-mcp: a few named fake workloads with restart counters.
// It records operation receipts (received/applied) keyed by the logical operation key so the Broker can
// reconcile uncertain outcomes through a causal receipt, and it exposes an effect ledger that test tooling
// reads through a loopback-only observation endpoint (independent of any MCP response).
using System.Collections.Concurrent;

namespace SecureMcp.ProtectedServers.Operations;

public sealed record Workload(string Id, string Environment, string Status, int RestartCount);

public sealed record Receipt(string OperationKey, string WorkloadId, bool Received, bool Applied, DateTimeOffset At);

public sealed class FaultSettings
{
    // none | delay | drop_response_after_effect | error_before_effect | drift
    public string Mode { get; set; } = "none";
    public int DelaySeconds { get; set; }
    public int RemainingUses { get; set; }
}

public sealed class WorkloadTarget
{
    private readonly ConcurrentDictionary<string, Workload> _workloads = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Receipt> _receipts = new(StringComparer.Ordinal);
    private readonly object _faultLock = new();
    private FaultSettings _fault = new();
    private long _toolCalls;

    public WorkloadTarget()
    {
        foreach (var (id, env) in new[] { ("staging-payments", "staging"), ("staging-inventory", "staging"), ("staging-ledger", "staging"), ("prod-payments", "production") })
        {
            _workloads[id] = new Workload(id, env, "running", 0);
        }
    }

    public Workload? Get(string id) => _workloads.TryGetValue(id, out var w) ? w : null;

    public void MarkReceived(string operationKey, string workloadId) =>
        _receipts.TryAdd(operationKey, new Receipt(operationKey, workloadId, true, false, DateTimeOffset.UtcNow));

    // Non-idempotent: every call restarts again. Receipts let reconciliation see what actually happened.
    public Workload Restart(string id, string operationKey)
    {
        var updated = _workloads.AddOrUpdate(id, _ => throw new KeyNotFoundException(), (_, w) => w with { Status = "running", RestartCount = w.RestartCount + 1 });
        _receipts[operationKey] = new Receipt(operationKey, id, true, true, DateTimeOffset.UtcNow);
        return updated;
    }

    public Receipt? GetReceipt(string operationKey) => _receipts.TryGetValue(operationKey, out var r) ? r : null;

    public void CountCall() => Interlocked.Increment(ref _toolCalls);

    public FaultSettings TakeFault()
    {
        lock (_faultLock)
        {
            var current = new FaultSettings { Mode = _fault.Mode, DelaySeconds = _fault.DelaySeconds, RemainingUses = _fault.RemainingUses };
            if (_fault.Mode is not ("none" or "drift") && _fault.RemainingUses > 0 && --_fault.RemainingUses == 0)
            {
                _fault = new FaultSettings();
            }
            return current;
        }
    }

    public string CurrentFaultMode
    {
        get { lock (_faultLock) { return _fault.Mode; } }
    }

    public void SetFault(FaultSettings fault)
    {
        lock (_faultLock)
        {
            _fault = fault;
        }
    }

    public object Snapshot() => new
    {
        toolCalls = Interlocked.Read(ref _toolCalls),
        workloads = _workloads.Values.OrderBy(w => w.Id).Select(w => new { w.Id, w.RestartCount, w.Status }),
        receipts = _receipts.Values.OrderBy(r => r.At).Select(r => new { r.OperationKey, r.WorkloadId, r.Received, r.Applied }),
        fault = CurrentFaultMode,
    };
}
