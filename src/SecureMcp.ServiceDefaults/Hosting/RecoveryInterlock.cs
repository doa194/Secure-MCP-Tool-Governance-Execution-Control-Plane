// External recovery interlock (ADR-10.04 §4, ADR-11.03 §5). The operator tooling keeps a small state file
// OUTSIDE the PostgreSQL volume, mounted read-only into Governance and Broker. Restoring an older database
// cannot roll this file back, so after a restore it stays in "recovery" mode and both services refuse new
// authority admission and protected dispatch until the operator completes the recovery workflow.
// A missing, unreadable or inconsistent file is treated as "blocked" (fail closed).
using System.Text.Json;

namespace SecureMcp.ServiceDefaults.Hosting;

public sealed record InterlockState(bool AllowsProtectedProgression, string Mode, string? Epoch, string Reason);

public sealed class RecoveryInterlock(string path, TimeProvider time)
{
    private InterlockState? _cached;
    private DateTimeOffset _cachedAt;

    public InterlockState Current()
    {
        var now = time.GetUtcNow();
        if (_cached is not null && now - _cachedAt < TimeSpan.FromSeconds(2))
        {
            return _cached;
        }
        _cached = Read();
        _cachedAt = now;
        return _cached;
    }

    private InterlockState Read()
    {
        try
        {
            if (!File.Exists(path))
            {
                return new InterlockState(false, "missing", null, "INTERLOCK_MISSING");
            }
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var mode = doc.RootElement.GetProperty("mode").GetString();
            var epoch = doc.RootElement.TryGetProperty("epoch", out var e) ? e.GetString() : null;
            return mode == "normal" && !string.IsNullOrEmpty(epoch)
                ? new InterlockState(true, mode, epoch, "OK")
                : new InterlockState(false, mode ?? "unknown", epoch, "RECOVERY_MODE");
        }
        catch (Exception ex) when (ex is IOException or JsonException or KeyNotFoundException or InvalidOperationException or UnauthorizedAccessException)
        {
            return new InterlockState(false, "unreadable", null, "INTERLOCK_UNREADABLE");
        }
    }
}
