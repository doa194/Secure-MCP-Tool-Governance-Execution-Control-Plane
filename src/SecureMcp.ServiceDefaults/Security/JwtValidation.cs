// Strict local JWT validation for every receiving boundary (ADR-06.04).
// Accepts only signed Keycloak ACCESS tokens (payload typ "Bearer") issued by the canonical issuer
// for this service's audience. ID tokens, refresh tokens, unsigned tokens and unexpected algorithms
// are rejected. Signing keys come only from the configured internal discovery document.
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace SecureMcp.ServiceDefaults.Security;

public static class JwtValidation
{
    public static readonly string[] AllowedAlgorithms = [SecurityAlgorithms.RsaSha256, SecurityAlgorithms.EcdsaSha256, SecurityAlgorithms.RsaSsaPssSha256];

    public static IServiceCollection AddSecureJwtBearer(this IServiceCollection services, IdentityOptions identity, LocalCaTrust trust, string scheme = JwtBearerDefaults.AuthenticationScheme, string? audienceOverride = null)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(scheme, options => Configure(options, identity, trust, audienceOverride ?? identity.Audience));
        return services;
    }

    public static void Configure(JwtBearerOptions options, IdentityOptions identity, LocalCaTrust trust, string audience)
    {
        options.MetadataAddress = identity.MetadataAddress;
        options.RequireHttpsMetadata = true;
        options.BackchannelHttpHandler = trust.CreateHandler();
        options.MapInboundClaims = false;
        options.SaveToken = false;
        options.RefreshOnIssuerKeyNotFound = true;
        options.AutomaticRefreshInterval = TimeSpan.FromMinutes(10);
        options.RefreshInterval = TimeSpan.FromSeconds(30);
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = identity.Issuer,
            ValidAudience = audience,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidAlgorithms = AllowedAlgorithms,
            ClockSkew = TimeSpan.FromSeconds(identity.ClockSkewSeconds),
            NameClaimType = "preferred_username",
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                // Only access tokens may call APIs; Keycloak marks them with typ "Bearer".
                if (context.SecurityToken is not JsonWebToken jwt || !jwt.TryGetPayloadValue<string>("typ", out var typ) || typ != "Bearer")
                {
                    context.Fail("Only access tokens are accepted.");
                    return Task.CompletedTask;
                }
                if (string.IsNullOrEmpty(jwt.Subject))
                {
                    context.Fail("Token has no subject.");
                }
                return Task.CompletedTask;
            },
        };
    }
}

// Normalized view of a validated token. Built only from claims that passed JwtValidation.
public sealed record VerifiedPrincipal(
    string Issuer,
    string Subject,
    string PrincipalType,
    string? ClientId,
    IReadOnlySet<string> Roles,
    string? SessionId,
    string? Username)
{
    public bool IsHuman => PrincipalType == "human";
    public bool IsWorkload => PrincipalType == "workload";

    public static VerifiedPrincipal? FromClaims(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return null;
        }
        var iss = user.FindFirst("iss")?.Value;
        var sub = user.FindFirst("sub")?.Value;
        if (iss is null || sub is null)
        {
            return null;
        }
        // principal_type is a Keycloak user attribute mapped into the token; humans and service
        // accounts are provisioned with different values, so kind is not guessed from names.
        var type = user.FindFirst("principal_type")?.Value ?? "unknown";
        var roles = new HashSet<string>(StringComparer.Ordinal);
        var realmAccess = user.FindFirst("realm_access")?.Value;
        if (realmAccess is not null)
        {
            try
            {
                using var doc = JsonDocument.Parse(realmAccess);
                if (doc.RootElement.TryGetProperty("roles", out var arr) && arr.ValueKind == JsonValueKind.Array)
                {
                    foreach (var r in arr.EnumerateArray())
                    {
                        if (r.GetString() is { } role)
                        {
                            roles.Add(role);
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // Malformed role claim: treat as no roles (least privilege).
            }
        }
        return new VerifiedPrincipal(iss, sub, type, user.FindFirst("azp")?.Value, roles, user.FindFirst("sid")?.Value, user.FindFirst("preferred_username")?.Value);
    }
}
