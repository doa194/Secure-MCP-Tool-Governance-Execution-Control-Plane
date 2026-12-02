// Trusted Broker configuration (non-secret, version controlled). The Broker accepts protected routes and
// credential profiles ONLY if they appear here, even when Governance's resolution names them: a
// compromised or confused caller still cannot point the Broker at an arbitrary endpoint or secret path.
namespace SecureMcp.Broker.Infrastructure;

public sealed class UpstreamServerOptions
{
    public string Endpoint { get; init; } = "";
    // MCP revision the Broker negotiates with this server; independent of the client-facing boundary.
    public string ProtocolVersion { get; init; } = "2026-07-28";
    public int TimeoutSeconds { get; init; } = 15;
    public int MaxConcurrency { get; init; } = 4;
    // Qualified receipt tool used only for reconciliation of uncertain outcomes (optional per server).
    public string? ReceiptTool { get; init; }
    public string? ReceiptCredentialProfile { get; init; }
}

public sealed class CredentialProfileOptions
{
    // "vault-kv-v2" (static) or "vault-database" (dynamic, leased).
    public string Type { get; init; } = "";
    public string Path { get; init; } = "";
    public string Field { get; init; } = "api_key";
    public string Role { get; init; } = "";
    // Server id that may receive this credential; must equal the verified route.
    public string Recipient { get; init; } = "";
    // "bearer" (Authorization header) or "target-credential" (database credential for the target).
    public string Delivery { get; init; } = "bearer";
}

public sealed class BrokerSettings
{
    public const string SectionName = "Broker";
    public string IntendedRecipient { get; init; } = "execution-broker";
    public string GovernanceBaseUrl { get; init; } = "";
    public string GovernanceScope { get; init; } = "aud-governance-service";
    public string VaultScope { get; init; } = "aud-vault";
    public string VaultAddress { get; init; } = "";
    public string VaultRole { get; init; } = "execution-broker";
    public string OpaUrl { get; init; } = "";
    public string OpaTokenFile { get; init; } = "";
    public string KeycloakAdminBaseUrl { get; init; } = "";
    public string KeycloakRealm { get; init; } = "secure-mcp";
    public string KeycloakReadScope { get; init; } = "keycloak-user-read kc-admin-api";
    public int MaxConcurrentExecutions { get; init; } = 8;
    public int LeaseSeconds { get; init; } = 60;
    public int MaxRetryAttempts { get; init; } = 1;
    public Dictionary<string, UpstreamServerOptions> Upstreams { get; init; } = [];
    public Dictionary<string, CredentialProfileOptions> CredentialProfiles { get; init; } = [];
}
