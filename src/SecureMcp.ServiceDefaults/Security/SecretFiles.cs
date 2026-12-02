// Reads bootstrap credentials from restricted files mounted by Docker Compose.
// Secrets never come from appsettings or ordinary environment values; a missing or empty file
// is a startup error so a workload cannot silently run with a default credential.
namespace SecureMcp.ServiceDefaults.Security;

public static class SecretFiles
{
    public static string ReadRequired(string? path, string purpose)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException($"Secret file path for '{purpose}' is not configured.");
        }
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"Secret file for '{purpose}' is missing.");
        }
        var value = File.ReadAllText(path).Trim();
        if (value.Length == 0)
        {
            throw new InvalidOperationException($"Secret file for '{purpose}' is empty.");
        }
        return value;
    }
}
