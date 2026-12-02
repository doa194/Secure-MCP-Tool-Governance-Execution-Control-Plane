// Composition root of the Governance Service.
// Two HTTPS listeners: the internal listener (workload contracts for Gateway and Broker, reachable only on
// internal Docker networks) and the management listener (human reviewers/administrators, published on
// host loopback). Running with the single argument "migrate" applies owner-scoped EF Core migrations with
// the separate migration credential and exits; the normal runtime credential cannot run DDL.
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using SecureMcp.Governance;
using SecureMcp.Governance.Api;
using SecureMcp.Governance.Modules.Administration;
using SecureMcp.Governance.Modules.Approvals;
using SecureMcp.Governance.Modules.Authority;
using SecureMcp.Governance.Modules.Delegation;
using SecureMcp.Governance.Modules.Discovery;
using SecureMcp.Governance.Modules.Execution;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Modules.Identity;
using SecureMcp.Governance.Modules.Operations;
using SecureMcp.Governance.Modules.Policy;
using SecureMcp.Governance.Modules.Registry;
using SecureMcp.Governance.Modules.Resources;
using SecureMcp.Governance.Persistence;
using SecureMcp.Governance.Workers;
using SecureMcp.ServiceDefaults.Hosting;
using SecureMcp.ServiceDefaults.Security;

var builder = WebApplication.CreateBuilder(args);
var migrateOnly = args.Length == 1 && args[0] == "migrate";

builder.Services.AddOptions<IdentityOptions>().BindConfiguration(IdentityOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
var identity = builder.Configuration.GetSection(IdentityOptions.SectionName).Get<IdentityOptions>() ?? throw new InvalidOperationException("Identity configuration missing.");
var trust = new LocalCaTrust(identity.CaCertificateFile);
builder.Services.AddSingleton(identity);
builder.Services.AddSingleton(trust);
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddDbContext<GovernanceDbContext>(o => o.UseNpgsql(BuildConnectionString(builder.Configuration, migrateOnly ? "Migrator" : "Runtime"),
    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "governance")));

if (migrateOnly)
{
    // Migration mode: no listeners, no workers; apply owner-scoped migrations and exit.
    using var migrationHost = builder.Build();
    await using var scope = migrationHost.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<GovernanceDbContext>();
    await db.Database.MigrateAsync();
    Console.WriteLine("Governance migrations applied: " + string.Join(", ", await db.Database.GetAppliedMigrationsAsync()));
    return;
}

builder.AddSecureMcpDefaults(GovernanceMetrics.MeterName, "SecureMcp.Governance", "Npgsql");
builder.UseTlsListeners((8443, "internal"), (9443, "management"));
const string InternalHost = "*:8443";
const string ManagementHost = "*:9443";

builder.Services.Configure<PolicyOptions>(builder.Configuration.GetSection(PolicyOptions.SectionName));
builder.Services.AddSingleton(sp => builder.Configuration.GetSection(PolicyOptions.SectionName).Get<PolicyOptions>()!);
builder.Services.AddSingleton(builder.Configuration.GetSection(KeycloakAdminOptions.SectionName).Get<KeycloakAdminOptions>()!);
builder.Services.AddSingleton(builder.Configuration.GetSection(BrokerOptions.SectionName).Get<BrokerOptions>()!);
builder.Services.AddSingleton(builder.Configuration.GetSection(ApprovalOptions.SectionName).Get<ApprovalOptions>() ?? new ApprovalOptions());
builder.Services.AddSingleton(builder.Configuration.GetSection(AuthorityOptions.SectionName).Get<AuthorityOptions>() ?? new AuthorityOptions());
builder.Services.AddSingleton(builder.Configuration.GetSection(RegistryProvisioningOptions.SectionName).Get<RegistryProvisioningOptions>() ?? new RegistryProvisioningOptions());
builder.Services.AddSingleton(sp => new RecoveryInterlock(builder.Configuration["Recovery:InterlockFile"] ?? "/run/interlock/state.json", sp.GetRequiredService<TimeProvider>()));

// Every outbound client trusts only the local CA and never follows redirects.
builder.Services.AddHttpClient(nameof(WorkloadTokenClient)).ConfigurePrimaryHttpMessageHandler(() => trust.CreateHandler());
// Singleton so recipient-scoped tokens are cached in process memory and renewed before expiry.
builder.Services.AddSingleton(sp => new WorkloadTokenClient(sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(WorkloadTokenClient)), identity, sp.GetRequiredService<TimeProvider>()));
builder.Services.AddHttpClient<OpaPolicyClient>().ConfigurePrimaryHttpMessageHandler(() => trust.CreateHandler());
builder.Services.AddHttpClient<CurrentIdentityClient>().ConfigurePrimaryHttpMessageHandler(() => trust.CreateHandler());
builder.Services.AddHttpClient<BrokerClient>().ConfigurePrimaryHttpMessageHandler(() => trust.CreateHandler());

builder.Services.AddSingleton<GovernanceMetrics>();
builder.Services.AddScoped<GovernanceAudit>();
builder.Services.AddScoped<SecurityGateService>();
builder.Services.AddScoped<RegistryService>();
builder.Services.AddScoped<DelegationService>();
builder.Services.AddScoped<ApprovalService>();
builder.Services.AddScoped<ApplicabilityChecker>();
builder.Services.AddScoped<AuthorityService>();
builder.Services.AddScoped<ClarificationService>();
builder.Services.AddScoped<ExecutionProgression>();
builder.Services.AddScoped<OperationService>();
builder.Services.AddScoped<InvocationCoordinator>();
builder.Services.AddScoped<DiscoveryService>();
builder.Services.AddSingleton<PlatformResources>();
builder.Services.AddScoped<PolicyActivationService>();
builder.Services.AddScoped<RegistryAdministration>();
builder.Services.AddHostedService<LifecycleWorker>();

// Three bearer schemes: workload callers on the internal listener, the separate subject-evidence token,
// and human callers on the management listener. Each validates a different audience.
builder.Services.AddAuthentication(InternalEndpoints.GatewayPolicy)
    .AddJwtBearer(InternalEndpoints.GatewayPolicy, o => JwtValidation.Configure(o, identity, trust, "governance-service"))
    .AddJwtBearer(InternalEndpoints.SubjectEvidenceScheme, o =>
    {
        JwtValidation.Configure(o, identity, trust, "governance-service");
        o.Events.OnMessageReceived = ctx =>
        {
            ctx.Token = ctx.Request.Headers["X-Subject-Token"].FirstOrDefault();
            return Task.CompletedTask;
        };
    })
    .AddJwtBearer(ManagementEndpoints.HumanScheme, o => JwtValidation.Configure(o, identity, trust, "governance-api"));

builder.Services.AddSingleton<IAuthorizationHandler, WorkloadCallerHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, HumanCallerHandler>();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(InternalEndpoints.GatewayPolicy, p => p.AddAuthenticationSchemes(InternalEndpoints.GatewayPolicy).RequireAuthenticatedUser().AddRequirements(new WorkloadCallerRequirement("mcp-gateway")))
    .AddPolicy(InternalEndpoints.BrokerPolicy, p => p.AddAuthenticationSchemes(InternalEndpoints.GatewayPolicy).RequireAuthenticatedUser().AddRequirements(new WorkloadCallerRequirement("execution-broker")));
foreach (var role in new[] { "requester", "approver", "governance-admin", "platform-operator" })
{
    builder.Services.AddAuthorizationBuilder().AddPolicy("role:" + role, p => p.AddAuthenticationSchemes(ManagementEndpoints.HumanScheme)
        .RequireAuthenticatedUser().AddRequirements(new HumanCallerRequirement())
        .RequireAssertion(ctx => VerifiedPrincipal.FromClaims(ctx.User)?.Roles.Contains(role) == true));
}

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: [HealthTags.Operational])
    .AddCheck<PolicyGateHealthCheck>("policy-gate", tags: [HealthTags.Security])
    .AddCheck("lifecycle-worker", () => LifecycleWorker.Healthy ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("worker not healthy yet"), tags: [HealthTags.Security])
    .AddCheck<InterlockHealthCheck>("interlock", tags: [HealthTags.Security]);

var app = builder.Build();
app.UseSafeExceptionHandling();
app.UseAuthentication();
app.UseAuthorization();
app.MapSecureMcpHealth();
app.MapInternalEndpoints(InternalHost);
app.MapManagementEndpoints(ManagementHost);
app.Run();

static string BuildConnectionString(IConfiguration config, string purpose)
{
    var section = config.GetSection("Database");
    var csb = new NpgsqlConnectionStringBuilder(section["ConnectionString"])
    {
        Username = section[$"{purpose}User"],
        Password = SecretFiles.ReadRequired(section[$"{purpose}PasswordFile"], $"database {purpose} password"),
        SslMode = SslMode.VerifyFull,
        RootCertificate = section["CaCertificateFile"],
        MaxPoolSize = 20,
        Timeout = 5,
        CommandTimeout = 15,
    };
    if (purpose == "Migrator")
    {
        // Objects are created as the NOLOGIN owner role, never as the login identity.
        csb.Options = "-c role=governance_owner";
    }
    return csb.ConnectionString;
}

internal sealed class DatabaseHealthCheck(IServiceScopeFactory scopes) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GovernanceDbContext>();
        try
        {
            return await db.Database.CanConnectAsync(cancellationToken) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("database unreachable");
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException)
        {
            return HealthCheckResult.Unhealthy("database unreachable");
        }
    }
}

// Security readiness: the gate is open AND OPA reports exactly the revision the gate requires.
internal sealed class PolicyGateHealthCheck(IServiceScopeFactory scopes) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        try
        {
            var gate = await scope.ServiceProvider.GetRequiredService<SecurityGateService>().GetAsync(cancellationToken);
            if (!gate.IsOpen)
            {
                return HealthCheckResult.Unhealthy("security gate closed");
            }
            var (status, _, revision) = await scope.ServiceProvider.GetRequiredService<OpaPolicyClient>().QueryAsync("securemcp/meta/ready", new JsonObject { ["contract_version"] = 1 }, cancellationToken);
            return status == PolicyStatus.Decided && revision == gate.RequiredPolicyRevision
                ? HealthCheckResult.Healthy($"policy {revision}")
                : HealthCheckResult.Unhealthy("active policy revision not verified");
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException)
        {
            return HealthCheckResult.Unhealthy("gate state unavailable");
        }
    }
}

internal sealed class InterlockHealthCheck(RecoveryInterlock interlock) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var state = interlock.Current();
        return Task.FromResult(state.AllowsProtectedProgression ? HealthCheckResult.Healthy("normal") : HealthCheckResult.Unhealthy(state.Reason));
    }
}

public partial class Program;
