// Common composition helpers for first-party ASP.NET Core workloads:
// structured Serilog logging (compact JSON stdout + bounded asynchronous Loki export),
// OpenTelemetry traces/metrics exported directly over OTLP, Kestrel TLS from mounted PEM files,
// safe exception handling and the three readiness levels (process, operational, security).
using System.Diagnostics;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Serilog.Sinks.Grafana.Loki;

namespace SecureMcp.ServiceDefaults.Hosting;

public sealed class TelemetryOptions
{
    public const string SectionName = "Telemetry";
    public string ServiceName { get; init; } = "secure-mcp";
    public string DeploymentContext { get; init; } = "development";
    public string? OtlpTracesEndpoint { get; init; }
    public string? OtlpMetricsEndpoint { get; init; }
    public string? LokiUrl { get; init; }
    public double TraceSamplingRatio { get; init; } = 1.0;
}

public static class HealthTags
{
    public const string Operational = "operational";
    public const string Security = "security";
}

public static class ServiceHosting
{
    public static readonly string Version = typeof(ServiceHosting).Assembly.GetName().Version?.ToString() ?? "0.0.0";

    public static TelemetryOptions AddSecureMcpDefaults(this WebApplicationBuilder builder, params string[] activitySources)
    {
        var telemetry = builder.Configuration.GetSection(TelemetryOptions.SectionName).Get<TelemetryOptions>() ?? new TelemetryOptions();

        builder.Services.AddSerilog((services, logger) =>
        {
            logger.ReadFrom.Configuration(builder.Configuration)
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.With(new ActivityEnricher())
                .Enrich.WithProperty("service", telemetry.ServiceName)
                .Enrich.WithProperty("service_version", Version)
                .WriteTo.Console(new CompactJsonFormatter());
            if (!string.IsNullOrWhiteSpace(telemetry.LokiUrl))
            {
                // Bounded asynchronous export: if Loki is down events are dropped after the queue limit,
                // which is acceptable for diagnostics. Mandatory security evidence never travels this way.
                logger.WriteTo.GrafanaLoki(
                    telemetry.LokiUrl,
                    labels: [new LokiLabel { Key = "service", Value = telemetry.ServiceName }, new LokiLabel { Key = "context", Value = telemetry.DeploymentContext }],
                    propertiesAsLabels: [],
                    textFormatter: new LokiJsonTextFormatter(),
                    queueLimit: 2000,
                    batchSizeLimit: 200,
                    retryTimeLimit: TimeSpan.FromSeconds(30),
                    period: TimeSpan.FromSeconds(2));
            }
        });

        var resource = ResourceBuilder.CreateDefault().AddService(telemetry.ServiceName, serviceVersion: Version)
            .AddAttributes([new("deployment.environment", telemetry.DeploymentContext)]);

        builder.Services.AddOpenTelemetry()
            .WithTracing(t =>
            {
                t.SetResourceBuilder(resource)
                    .SetSampler(new ParentBasedSampler(new TraceIdRatioBasedSampler(telemetry.TraceSamplingRatio)))
                    .AddAspNetCoreInstrumentation(o =>
                    {
                        // Health probes create noise without diagnostic value.
                        o.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/health");
                    })
                    .AddHttpClientInstrumentation(o =>
                    {
                        // Never record query strings: they could carry codes or identifiers.
                        o.EnrichWithHttpRequestMessage = (activity, req) => activity.SetTag("url.full", req.RequestUri?.GetLeftPart(UriPartial.Path));
                    })
                    .AddSource(activitySources);
                if (!string.IsNullOrWhiteSpace(telemetry.OtlpTracesEndpoint))
                {
                    t.AddOtlpExporter(o =>
                    {
                        o.Endpoint = new Uri(telemetry.OtlpTracesEndpoint);
                        o.Protocol = OpenTelemetry.Exporter.OtlpExportProtocol.HttpProtobuf;
                        o.TimeoutMilliseconds = 3000;
                        o.BatchExportProcessorOptions.MaxQueueSize = 2048;
                    });
                }
            })
            .WithMetrics(m =>
            {
                m.SetResourceBuilder(resource)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter(activitySources);
                if (!string.IsNullOrWhiteSpace(telemetry.OtlpMetricsEndpoint))
                {
                    m.AddOtlpExporter((o, reader) =>
                    {
                        o.Endpoint = new Uri(telemetry.OtlpMetricsEndpoint);
                        o.Protocol = OpenTelemetry.Exporter.OtlpExportProtocol.HttpProtobuf;
                        o.TimeoutMilliseconds = 3000;
                        reader.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = 10000;
                        // Prometheus expects cumulative series.
                        reader.TemporalityPreference = MetricReaderTemporalityPreference.Cumulative;
                    });
                }
            });

        builder.Services.AddProblemDetails();
        builder.Services.AddHealthChecks();
        return telemetry;
    }

    // Configures Kestrel HTTPS listeners from PEM files mounted read-only into the container.
    public static void UseTlsListeners(this WebApplicationBuilder builder, params (int Port, string Name)[] listeners)
    {
        var certFile = builder.Configuration["Tls:CertificateFile"];
        var keyFile = builder.Configuration["Tls:KeyFile"];
        if (string.IsNullOrWhiteSpace(certFile) || string.IsNullOrWhiteSpace(keyFile))
        {
            throw new InvalidOperationException("TLS certificate and key files must be configured.");
        }
        var certificate = X509Certificate2.CreateFromPemFile(certFile, keyFile);
        builder.WebHost.ConfigureKestrel(k =>
        {
            k.AddServerHeader = false;
            k.Limits.MaxRequestBodySize = 256 * 1024;
            k.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
            foreach (var (port, _) in listeners)
            {
                k.ListenAnyIP(port, o => o.UseHttps(certificate));
            }
        });
    }

    public static void MapSecureMcpHealth(this WebApplication app)
    {
        // Process health: the process is running. It says nothing about readiness or safety.
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = r => r.Tags.Contains(HealthTags.Operational), ResponseWriter = WriteHealth }).AllowAnonymous();
        app.MapHealthChecks("/health/security", new HealthCheckOptions { Predicate = r => r.Tags.Contains(HealthTags.Security), ResponseWriter = WriteHealth }).AllowAnonymous();
    }

    public static void UseSafeExceptionHandling(this WebApplication app)
    {
        // Unexpected exceptions become a generic 500 problem without stack traces or inner messages.
        app.UseExceptionHandler(errorApp => errorApp.Run(async ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
            ctx.Response.ContentType = "application/problem+json";
            await ctx.Response.WriteAsync("{\"type\":\"about:blank\",\"title\":\"Unexpected internal error\",\"status\":500}");
        }));
    }

    private static Task WriteHealth(HttpContext ctx, HealthReport report)
    {
        ctx.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(e => e.Key, e => new { status = e.Value.Status.ToString(), description = e.Value.Description }),
        };
        return ctx.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}

// Adds the active trace/span identifiers to every log event so logs and traces can be correlated.
internal sealed class ActivityEnricher : Serilog.Core.ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, Serilog.Core.ILogEventPropertyFactory propertyFactory)
    {
        var activity = Activity.Current;
        if (activity is null)
        {
            return;
        }
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("trace_id", activity.TraceId.ToHexString()));
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("span_id", activity.SpanId.ToHexString()));
    }
}
