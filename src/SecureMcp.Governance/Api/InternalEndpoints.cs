// Internal v1 HTTP/JSON endpoints (internal listener only, never published to the host).
// Gateway endpoints require BOTH the Gateway workload token (interface authorization) and a separate
// subject-evidence token for the human, obtained by the Gateway through Keycloak token exchange with
// Governance as audience. Governance derives the subject ONLY from that evidence token, so the Gateway
// cannot assert arbitrary users (ADR-06.03 #6). Broker endpoints accept only the Broker workload.
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication;
using SecureMcp.Contracts.V1;
using SecureMcp.Governance.Modules.Authority;
using SecureMcp.Governance.Modules.Discovery;
using SecureMcp.Governance.Modules.Operations;
using SecureMcp.Governance.Modules.Resources;
using SecureMcp.Governance.Persistence;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Governance.Api;

public static class InternalEndpoints
{
    public const string SubjectEvidenceScheme = "SubjectEvidence";
    public const string GatewayPolicy = "gateway-workload";
    public const string BrokerPolicy = "broker-workload";
    public const string GatewayClientId = "mcp-gateway";

    // Gateway evidence is limited to ingress observations; it can never assert decisions or effects.
    private static readonly HashSet<string> AllowedGatewayEvidence =
        ["identity.authentication.failed", "mcp.protocol.rejected", "mcp.version.rejected", "mcp.capability.unsupported"];

    public static void MapInternalEndpoints(this WebApplication app, string host)
    {
        var gateway = app.MapGroup("").RequireHost(host).RequireAuthorization(GatewayPolicy);

        gateway.MapPost(ContractRoutes.Discovery, async (DiscoveryRequest request, HttpContext ctx, DiscoveryService discovery, CancellationToken ct) =>
        {
            if (await SubjectAsync(ctx) is not { } subject)
            {
                return Results.Unauthorized();
            }
            var (status, response) = await discovery.DiscoverAsync(subject, request, ct);
            return status switch
            {
                DiscoveryStatus.Ok => Results.Ok(response),
                DiscoveryStatus.ClientNotEnrolled => Results.Problem(statusCode: 403, title: "CLIENT_NOT_ENROLLED"),
                _ => Results.Problem(statusCode: 503, title: "POLICY_UNAVAILABLE"),
            };
        });

        gateway.MapPost(ContractRoutes.Invocations, async (InvocationRequest request, HttpContext ctx, InvocationCoordinator coordinator, CancellationToken ct) =>
        {
            if (await SubjectAsync(ctx) is not { } subject)
            {
                return Results.Unauthorized();
            }
            if (request.ToolName.Length is 0 or > 128 || request.Context.ClientId.Length is 0 or > 64)
            {
                return Results.BadRequest();
            }
            // The coordinator owns durable state; a dropped Gateway connection must not abort a commit midway.
            var response = await coordinator.HandleAsync(subject, request, ct);
            return Results.Ok(response);
        });

        gateway.MapPost(ContractRoutes.OperationStatus, async (OperationStatusRequest request, HttpContext ctx, OperationService operations, CancellationToken ct) =>
        {
            if (await SubjectAsync(ctx) is not { } subject)
            {
                return Results.Unauthorized();
            }
            var status = await operations.StatusAsync(subject, request, ct);
            return status is null ? Results.NotFound() : Results.Ok(status);
        });

        gateway.MapPost(ContractRoutes.OperationCancel, async (OperationCancelRequest request, HttpContext ctx, OperationService operations, CancellationToken ct) =>
        {
            if (await SubjectAsync(ctx) is not { } subject)
            {
                return Results.Unauthorized();
            }
            var result = await operations.CancelAsync(subject, request, ct);
            return result is null ? Results.NotFound() : Results.Ok(result);
        });

        gateway.MapPost(ContractRoutes.ResourceRead, async (ResourceReadRequest request, HttpContext ctx, PlatformResources resources) =>
        {
            if (await SubjectAsync(ctx) is not { } subject)
            {
                return Results.Unauthorized();
            }
            return Results.Ok(resources.Read(subject, request.Uri));
        });

        gateway.MapPost(ContractRoutes.GatewayEvidence, async (GatewayEvidenceRequest request, GovernanceAudit audit, CancellationToken ct) =>
        {
            if (!AllowedGatewayEvidence.Contains(request.EventType) || request.Outcome.Length > 40 || (request.ReasonCode?.Length ?? 0) > 80)
            {
                return Results.BadRequest();
            }
            await audit.AppendStandaloneAsync(new AuditEvent(request.EventType, request.Outcome, new JsonObject
            {
                ["clientId"] = request.ClientId is { Length: <= 64 } c ? c : null,
                ["protocolVersion"] = request.ProtocolVersion is { Length: <= 20 } p ? p : null,
                ["producer"] = "mcp-gateway",
            }) { ReasonCode = request.ReasonCode, ActorType = "workload", ActorRef = GatewayClientId }, ct);
            return Results.Accepted();
        });

        var brokerApi = app.MapGroup("").RequireHost(host).RequireAuthorization(BrokerPolicy);

        brokerApi.MapPost(ContractRoutes.AuthorityResolve, async (AuthorityResolveRequest request, AuthorityService authorities, CancellationToken ct) =>
        {
            var resolution = await authorities.ResolveAsync(request, ct);
            return resolution is null ? Results.NotFound() : Results.Ok(resolution);
        });

        brokerApi.MapPost(ContractRoutes.AuthorityConsume, async (AuthorityConsumeRequest request, HttpContext ctx, AuthorityService authorities, CancellationToken ct) =>
        {
            var caller = VerifiedPrincipal.FromClaims(ctx.User)!.ClientId!;
            return Results.Ok(await authorities.ConsumeAsync(request, caller, ct));
        });

        brokerApi.MapPost(ContractRoutes.DispatchCommitment, async (DispatchCommitmentRequest request, HttpContext ctx, AuthorityService authorities, CancellationToken ct) =>
        {
            var caller = VerifiedPrincipal.FromClaims(ctx.User)!.ClientId!;
            return Results.Ok(await authorities.CommitAsync(request, caller, ct));
        });
    }

    // Validates the separate subject-evidence token: a human access token issued to the Gateway by token
    // exchange with Governance as audience. Any other shape (machine token, wrong client) is rejected.
    private static async Task<VerifiedPrincipal?> SubjectAsync(HttpContext ctx)
    {
        var result = await ctx.AuthenticateAsync(SubjectEvidenceScheme);
        if (!result.Succeeded || result.Principal is null)
        {
            return null;
        }
        var principal = VerifiedPrincipal.FromClaims(result.Principal);
        return principal is { IsHuman: true, ClientId: GatewayClientId } ? principal : null;
    }
}
