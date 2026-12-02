// Agent and inference metrics (ADR-12.02 layer "agent/inference"), kept separate from governance latency.
// Exposed through a small pull endpoint that Prometheus scrapes: the agent pushes no telemetry and has no
// route to any telemetry service (its egress filter only allows Gateway, Keycloak and host Ollama).
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace SecureMcp.Agent;

public sealed class AgentMetrics
{
    private static readonly double[] Buckets = [0.5, 1, 2, 5, 10, 20, 40, 80, 160];
    private static readonly HashSet<string> Outcomes = ["completed", "denied", "pending_approval", "accepted", "failed", "uncertain", "unavailable", "rejected", "cancelled", "validation_failed"];
    private readonly ConcurrentDictionary<string, long> _counters = new(StringComparer.Ordinal);
    private readonly long[] _bucketCounts = new long[Buckets.Length + 1];
    private double _inferenceSum;
    private long _inferenceCount;

    private void Inc(string name) => _counters.AddOrUpdate(name, 1, (_, v) => v + 1);

    public void Run() => Inc("agent_runs_total");
    public void Proposal() => Inc("agent_function_proposals_total");
    public void BudgetExhausted() => Inc("agent_budget_exhaustions_total");
    public void FalseSuccessSuppressed() => Inc("agent_false_success_suppressed_total");
    public void InferenceFailure() => Inc("inference_failures_total");
    public void Outcome(string outcome) => Inc($"agent_governed_outcomes_total{{outcome=\"{(Outcomes.Contains(outcome) ? outcome : "other")}\"}}");

    public IDisposable TimeInference() => new Timer(this);

    private sealed class Timer(AgentMetrics owner) : IDisposable
    {
        private readonly long _start = Stopwatch.GetTimestamp();
        public void Dispose()
        {
            var seconds = Stopwatch.GetElapsedTime(_start).TotalSeconds;
            lock (owner._bucketCounts)
            {
                owner._inferenceSum += seconds;
                owner._inferenceCount++;
                for (var i = 0; i < Buckets.Length; i++)
                {
                    if (seconds <= Buckets[i])
                    {
                        owner._bucketCounts[i]++;
                    }
                }
                owner._bucketCounts[^1]++;
            }
            owner.Inc("inference_requests_total");
        }
    }

    public string Exposition()
    {
        var sb = new StringBuilder();
        foreach (var (name, value) in _counters.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            sb.Append(name).Append(' ').Append(value.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }
        lock (_bucketCounts)
        {
            sb.Append("# TYPE inference_duration_seconds histogram\n");
            for (var i = 0; i < Buckets.Length; i++)
            {
                sb.Append(CultureInfo.InvariantCulture, $"inference_duration_seconds_bucket{{le=\"{Buckets[i]}\"}} {_bucketCounts[i]}\n");
            }
            sb.Append(CultureInfo.InvariantCulture, $"inference_duration_seconds_bucket{{le=\"+Inf\"}} {_bucketCounts[^1]}\n");
            sb.Append(CultureInfo.InvariantCulture, $"inference_duration_seconds_sum {_inferenceSum}\ninference_duration_seconds_count {_inferenceCount}\n");
        }
        return sb.ToString();
    }

}
