// Composition root of the Secure Execution Broker. One HTTPS listener on internal networks only.
// The Broker is the only workload configured with a Vault role and with routes to protected MCP servers;
// it accepts calls only from the Governance workload identity. "migrate" applies Broker-owned migrations
// with the separate migration credential and exits.
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using SecureMcp.Broker;
using SecureMcp.Broker.Api;
using SecureMcp.Broker.Credentials;
using SecureMcp.Broker.Execution;
using SecureMcp.Broker.Infrastructure;
using SecureMcp.Broker.Persistence;
using SecureMcp.Broker.Upstream;
using SecureMcp.ServiceDefaults.Hosting;
using SecureMcp.ServiceDefaults.Security;

var builder = WebApplication.CreateBuilder(args);
var migrateOnly = args.Length == 1 && args[0] == "migrate";

builder.Services.AddOptions<IdentityOptions>().BindConfiguration(IdentityOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
var identity = builder.Configuration.GetSection(IdentityOptions.SectionName).Get<IdentityOptions>() ?? throw new InvalidOperationException("Identity configuration missing.");
var trust = new LocalCaTrust(identity.CaCertificateFile);
var settings = builder.Configuration.GetSection(BrokerSettings.SectionName).Get<BrokerSettings>() ?? throw new InvalidOperationException("Broker configuration missing.");
builder.Services.AddSingleton(identity);
builder.Services.AddSingleton(trust);
builder.Services.AddSingleton(settings);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<BrokerDbContext>(o => o.UseNpgsql(ConnectionString(builder.Configuration, migrateOnly ? "Migrator" : "Runtime"),
    n => n.MigrationsHistoryTable("__ef_migrations_history", "execution")));

if (migrateOnly)
{
    using var host = builder.Build();
    await using var scope = host.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<BrokerDbContext>();
    await db.Database.MigrateAsync();
    Console.WriteLine("Broker migrations applied: " + string.Join(", ", await db.Database.GetAppliedMigrationsAsync()));
    return;
}

builder.AddSecureMcpDefaults(BrokerMetrics.MeterName, "SecureMcp.Broker", "Npgsql");
builder.UseTlsListeners((8443, "internal"));
builder.Services.AddSingleton(sp => new RecoveryInterlock(builder.Configuration["Recovery:InterlockFile"] ?? "/run/interlock/state.json", sp.GetRequiredService<TimeProvider>()));

builder.Services.AddHttpClient(nameof(WorkloadTokenClient)).ConfigurePrimaryHttpMessageHandler(() => trust.CreateHandler());
builder.Services.AddHttpClient<GovernanceAuthorityClient>().ConfigurePrimaryHttpMessageHandler(() => trust.CreateHandler());
builder.Services.AddHttpClient<BrokerIdentityClient>().ConfigurePrimaryHttpMessageHandler(() => trust.CreateHandler());
builder.Services.AddHttpClient<DispatchPolicyClient>().ConfigurePrimaryHttpMessageHandler(() => trust.CreateHandler());
builder.Services.AddHttpClient(nameof(VaultCredentialProvider)).ConfigurePrimaryHttpMessageHandler(() => trust.CreateHandler());
// Upstream MCP connections: pooled transport only; credentials are attached per client context.
builder.Services.AddHttpClient(ProtectedMcpInvoker.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => trust.CreateHandler());
builder.Services.AddSingleton<VaultCredentialProvider>(sp => new VaultCredentialProvider(
    sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(VaultCredentialProvider)), sp.GetRequiredService<WorkloadTokenClient>(),
    settings, sp.GetRequiredService<TimeProvider>(), sp.GetRequiredService<ILogger<VaultCredentialProvider>>()));
builder.Services.AddSingleton<WorkloadTokenClient>(sp => new WorkloadTokenClient(
    sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(WorkloadTokenClient)), identity, sp.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton<ProtectedMcpInvoker>();
builder.Services.AddSingleton<ExecutionCapacity>();
builder.Services.AddSingleton<BrokerMetrics>();
builder.Services.AddScoped<BrokerAudit>();
builder.Services.AddScoped<ExecutionPipeline>();
builder.Services.AddScoped<EvidenceServices>();
builder.Services.AddHostedService<RecoveryWorker>();

builder.Services.AddSecureJwtBearer(identity, trust);
builder.Services.AddSingleton<IAuthorizationHandler, WorkloadCallerHandler>();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(BrokerEndpoints.GovernancePolicy, p => p.RequireAuthenticatedUser().AddRequirements(new WorkloadCallerRequirement("governance-service")));

builder.Services.AddHealthChecks()
    .AddCheck<BrokerDatabaseHealthCheck>("database", tags: [HealthTags.Operational])
    .AddCheck<VaultHealthCheck>("vault", tags: [HealthTags.Security])
    .AddCheck("recovery-worker", () => RecoveryWorker.Healthy ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("worker not healthy yet"), tags: [HealthTags.Security])
    .AddCheck<BrokerInterlockHealthCheck>("interlock", tags: [HealthTags.Security]);

var app = builder.Build();
app.UseSafeExceptionHandling();
app.UseAuthentication();
app.UseAuthorization();
app.MapSecureMcpHealth();
app.MapBrokerEndpoints();
app.Run();

static string ConnectionString(IConfiguration config, string purpose)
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
        csb.Options = "-c role=broker_owner";
    }
    return csb.ConnectionString;
}

internal sealed class BrokerDatabaseHealthCheck(IServiceScopeFactory scopes) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var scope = scopes.CreateAsyncScope();
        try
        {
            return await scope.ServiceProvider.GetRequiredService<BrokerDbContext>().Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("database unreachable");
        }
        catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException)
        {
            return HealthCheckResult.Unhealthy("database unreachable");
        }
    }
}

// Credential-dependent dispatch is security-ready only while Vault is initialized, unsealed and active.
internal sealed class VaultHealthCheck(VaultCredentialProvider vault) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await vault.IsReadyAsync(cancellationToken) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("vault sealed or unavailable");
}

internal sealed class BrokerInterlockHealthCheck(RecoveryInterlock interlock) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var state = interlock.Current();
        return Task.FromResult(state.AllowsProtectedProgression ? HealthCheckResult.Healthy("normal") : HealthCheckResult.Unhealthy(state.Reason));
    }
}

public partial class Program;
