// Strongly typed identity settings shared by every receiving boundary.
// Issuer is the single canonical Keycloak issuer (identical for host and containers); MetadataAddress is
// the internal discovery URL used to fetch signing keys. Invalid values stop the service at startup.
using System.ComponentModel.DataAnnotations;

namespace SecureMcp.ServiceDefaults.Security;

public sealed class IdentityOptions
{
    public const string SectionName = "Identity";

    [Required, Url]
    public string Issuer { get; init; } = "";

    [Required, Url]
    public string MetadataAddress { get; init; } = "";

    [Required]
    public string TokenEndpoint { get; init; } = "";

    // Audience this service accepts as a recipient.
    [Required]
    public string Audience { get; init; } = "";

    // Workload client id used for outbound client-credentials calls (empty when the service never calls out).
    public string? ClientId { get; init; }

    public string? ClientSecretFile { get; init; }

    [Required]
    public string CaCertificateFile { get; init; } = "";

    public int ClockSkewSeconds { get; init; } = 30;
}
