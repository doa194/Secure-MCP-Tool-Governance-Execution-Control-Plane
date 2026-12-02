// Validated, non-secret agent configuration: inference settings (ADR-05.02 starting profile), the single
// configured Gateway destination and the run budgets enforced by the controller (ADR-05.05 #6).
namespace SecureMcp.Agent;

public sealed class AgentSettings
{
    public const string SectionName = "Agent";
    public string GatewayEndpoint { get; init; } = "https://gateway:8443/mcp";
    public string TokenEndpoint { get; init; } = "";
    public string DeviceEndpoint { get; init; } = "";
    public string ClientId { get; init; } = "demo-agent";
    public string ClientSecretFile { get; init; } = "/run/secrets/agent_client_secret";
    public string CaCertificateFile { get; init; } = "/run/ca/ca.crt";
    public InferenceSettings Inference { get; init; } = new();
    public RunBudgets Budgets { get; init; } = new();
}

public sealed class InferenceSettings
{
    public string BaseUrl { get; init; } = "http://host.docker.internal:11434";
    public string Model { get; init; } = "gemma4:e4b";
    public string? ExpectedDigest { get; init; }
    public int MaxOutputTokens { get; init; } = 1024;
    public float Temperature { get; init; } = 0.2f;
    public int TimeoutSeconds { get; init; } = 180;
}

public sealed class RunBudgets
{
    public int MaxModelCalls { get; init; } = 6;
    public int MaxToolSubmissions { get; init; } = 3;
    public int MaxCorrections { get; init; } = 2;
    public int MaxRunSeconds { get; init; } = 600;
    public int MaxHistoryMessages { get; init; } = 12;
    public int MaxToolResultChars { get; init; } = 2000;
    public int MaxTaskPolls { get; init; } = 10;
}
