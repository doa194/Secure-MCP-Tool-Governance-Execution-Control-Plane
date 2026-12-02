// Human-facing management API (management listener, published on host loopback only). Every endpoint
// requires a validated human access token for the governance-api audience plus a coarse role; the
// handlers then apply their own contextual checks (ownership, reviewer eligibility, current identity).
// Roles are separate duties: an administrator is not a reviewer, and neither may execute tools.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using SecureMcp.Governance.Modules.Administration;
using SecureMcp.Governance.Modules.Approvals;
using SecureMcp.Governance.Modules.Delegation;
using SecureMcp.Governance.Modules.Execution;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Modules.Operations;
using SecureMcp.Governance.Modules.Registry;
using SecureMcp.Governance.Persistence;
using SecureMcp.ServiceDefaults.Security;

namespace SecureMcp.Governance.Api;

public sealed record ReviewDecisionRequest(string? Reason);
public sealed record ToolStateRequest(string? Reason);
public sealed record TrustRequest(int Revision, string? Reason);
public sealed record ActivateRequest(string Revision);
public sealed record CloseGateRequest(string Reason);

public static class ManagementEndpoints
{
    public const string HumanScheme = "Human";

    public static void MapManagementEndpoints(this WebApplication app, string host)
    {
        var api = app.MapGroup("/api/v1").RequireHost(host);

        // ---- Delegation (requester) ----
        var delegations = api.MapGroup("/delegations").RequireAuthorization("role:requester");
        delegations.MapPost("", async (CreateDelegationRequest request, HttpContext ctx, DelegationService service, CancellationToken ct) =>
            await Guarded(async () => Results.Ok(await service.CreateAsync(Me(ctx), request, ct))));
        delegations.MapGet("", async (HttpContext ctx, DelegationService service, CancellationToken ct) => Results.Ok(await service.ListAsync(Me(ctx), ct)));
        delegations.MapPost("/{grantId:guid}/revoke", async (Guid grantId, HttpContext ctx, DelegationService service, CancellationToken ct) =>
            await Guarded(async () => { await service.RevokeAsync(grantId, Me(ctx), ct); return Results.NoContent(); }));

        // ---- Human review (approver) ----
        var approvals = api.MapGroup("/approvals").RequireAuthorization("role:approver");
        approvals.MapGet("/pending", async (HttpContext ctx, ApprovalService service, CancellationToken ct) =>
            await Guarded(async () => Results.Ok(await service.ListPendingAsync(Me(ctx), ct))));
        approvals.MapGet("/{approvalId:guid}", async (Guid approvalId, HttpContext ctx, ApprovalService service, CancellationToken ct) =>
            await Guarded(async () => Results.Ok(await service.GetAsync(approvalId, Me(ctx), ct))));
        approvals.MapPost("/{approvalId:guid}/approve", async (Guid approvalId, ReviewDecisionRequest body, HttpContext ctx, ApprovalService service, GovernanceMetrics metrics, CancellationToken ct) =>
            await Guarded(async () => { var r = await service.DecideAsync(approvalId, Me(ctx), approve: true, body.Reason, ct); metrics.ApprovalTransition("approved"); return Results.Ok(r); }));
        approvals.MapPost("/{approvalId:guid}/reject", async (Guid approvalId, ReviewDecisionRequest body, HttpContext ctx, ApprovalService service, GovernanceMetrics metrics, CancellationToken ct) =>
            await Guarded(async () => { var r = await service.DecideAsync(approvalId, Me(ctx), approve: false, body.Reason, ct); metrics.ApprovalTransition("rejected"); return Results.Ok(r); }));

        // ---- Registry administration (governance-admin) ----
        var registry = api.MapGroup("/admin/registry").RequireAuthorization("role:governance-admin");
        registry.MapGet("", async (RegistryAdministration admin, CancellationToken ct) => Results.Ok(await admin.ListRegistryAsync(ct)));
        registry.MapPost("/provision", async (HttpContext ctx, RegistryAdministration admin, CancellationToken ct) =>
            await Guarded(async () => Results.Ok(await admin.ProvisionAsync(Me(ctx).Subject, ct))));
        registry.MapPost("/servers/{serverId}/reconcile", async (string serverId, HttpContext ctx, RegistryAdministration admin, CancellationToken ct) =>
            await Guarded(async () => Results.Ok(await admin.ReconcileAsync(serverId, Me(ctx).Subject, ct))));
        registry.MapPost("/tools/{toolId}/enable", async (string toolId, ToolStateRequest body, HttpContext ctx, RegistryService service, CancellationToken ct) =>
            await Guarded(async () => Results.Ok(new { result = await service.SetEnabledAsync(toolId, true, Me(ctx).Subject, body.Reason, ct) })));
        registry.MapPost("/tools/{toolId}/disable", async (string toolId, ToolStateRequest body, HttpContext ctx, RegistryService service, CancellationToken ct) =>
            await Guarded(async () => Results.Ok(new { result = await service.SetEnabledAsync(toolId, false, Me(ctx).Subject, body.Reason, ct) })));
        registry.MapPost("/tools/{toolId}/trust/{action}", async (string toolId, string action, TrustRequest body, HttpContext ctx, RegistryService service, CancellationToken ct) =>
        {
            if (action is not ("approve" or "reject" or "quarantine" or "restore" or "retire"))
            {
                return Results.BadRequest();
            }
            return await Guarded(async () => Results.Ok(new { result = await service.SetTrustAsync(toolId, body.Revision, action, Me(ctx).Subject, body.Reason, ct) }));
        });

        // ---- Policy activation and evidence (platform-operator) ----
        var operations = api.MapGroup("/admin").RequireAuthorization("role:platform-operator");
        operations.MapPost("/policy/releases", async (RegisterReleaseRequest request, HttpContext ctx, PolicyActivationService service, CancellationToken ct) =>
            await Guarded(async () => { await service.RegisterReleaseAsync(request, Me(ctx).Subject, ct); return Results.NoContent(); }));
        operations.MapPost("/policy/close-gate", async (CloseGateRequest request, HttpContext ctx, PolicyActivationService service, CancellationToken ct) =>
            await Guarded(async () => { await service.CloseGateAsync(Me(ctx).Subject, request.Reason, ct); return Results.NoContent(); }));
        operations.MapPost("/policy/activate", async (ActivateRequest request, HttpContext ctx, PolicyActivationService service, CancellationToken ct) =>
            await Guarded(async () => Results.Ok(await service.ActivateAsync(request.Revision, Me(ctx).Subject, ct))));
        operations.MapGet("/gate", async (SecurityGateService gate, CancellationToken ct) => Results.Ok(await gate.GetAsync(ct)));

        operations.MapGet("/audit/heads", async (GovernanceDbContext db, BrokerClient broker, CancellationToken ct) =>
        {
            var gov = await db.AuditHeads.AsNoTracking().ToListAsync(ct);
            var (status, brokerHead) = await broker.GetAuditHeadAsync(ct);
            return Results.Ok(new
            {
                streams = gov.Select(h => new { h.StreamId, h.Sequence, h.HeadHash }).ToList(),
                broker = status == BrokerCallStatus.Ok ? brokerHead : null,
            });
        });

        // Evidence-based reconciliation of an uncertain operation: the Broker queries the target's receipt for
        // the bound operation key; it never re-sends the operation. Only an established receipt changes the
        // outcome; otherwise the operation stays uncertain.
        operations.MapPost("/operations/{invocationId:guid}/reconcile", async (Guid invocationId, HttpContext ctx, GovernanceDbContext db, BrokerClient broker,
            ExecutionProgression progression, GovernanceAudit audit, CancellationToken ct) =>
        {
            var invocation = await db.Invocations.AsNoTracking().SingleOrDefaultAsync(i => i.InvocationId == invocationId, ct);
            if (invocation?.ExecutionId is not { } executionId)
            {
                return Results.NotFound();
            }
            await audit.AppendStandaloneAsync(new AuditEvent("invocation.reconciliation.requested", "requested", new JsonObject())
            {
                InvocationId = invocationId, ActorType = "human", ActorRef = Me(ctx).Subject,
            }, ct);
            var (status, execution) = await broker.ReconcileAsync(executionId, ct);
            if (status != BrokerCallStatus.Ok || execution is null)
            {
                return Results.Json(new { outcome = "unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
            await progression.ApplyExecutionStatusAsync(invocationId, execution, ct);
            var after = await db.Invocations.AsNoTracking().SingleAsync(i => i.InvocationId == invocationId, ct);
            return Results.Ok(new { invocationId, state = after.State, outcome = after.Outcome, effect = after.Effect });
        });

        // Authorized investigation: reconstructs one governed operation from authoritative records.
        operations.MapGet("/audit/operations/{invocationId:guid}", async (Guid invocationId, HttpContext ctx, GovernanceDbContext db, BrokerClient broker, GovernanceAudit audit, CancellationToken ct) =>
        {
            var invocation = await db.Invocations.AsNoTracking().SingleOrDefaultAsync(i => i.InvocationId == invocationId, ct);
            if (invocation is null)
            {
                return Results.NotFound();
            }
            var idText = invocationId.ToString();
            var events = await db.AuditEvents.FromSqlInterpolated($"SELECT * FROM governance.audit_events WHERE body -> 'operation' ->> 'invocationId' = {idText} ORDER BY sequence")
                .AsNoTracking().Take(200).ToListAsync(ct);
            var authorities = await db.Authorities.AsNoTracking().Where(a => a.InvocationId == invocationId).ToListAsync(ct);
            var approval = await db.Approvals.AsNoTracking().SingleOrDefaultAsync(a => a.InvocationId == invocationId, ct);
            var decision = approval is null ? null : await db.ApprovalDecisions.AsNoTracking().SingleOrDefaultAsync(d => d.ApprovalId == approval.ApprovalId, ct);
            object? execution = null;
            if (invocation.ExecutionId is { } executionId)
            {
                var (status, exec) = await broker.GetAsync(executionId, ct);
                execution = status == BrokerCallStatus.Ok ? exec : new { status = "unavailable" };
            }
            await audit.AppendStandaloneAsync(new AuditEvent("audit.access.granted", "granted", new JsonObject { ["scope"] = "operation" })
            {
                InvocationId = invocationId, ActorType = "human", ActorRef = Me(ctx).Subject,
            }, ct);
            return Results.Ok(new
            {
                invocation = new
                {
                    invocation.InvocationId, invocation.ExposedName, invocation.State, invocation.Outcome, invocation.Effect, invocation.EffectiveRisk,
                    invocation.IntentDigest, invocation.InitiatorSubject, invocation.ClientId, invocation.DelegationId, invocation.ResourceId,
                    invocation.CreatedAt, invocation.UpdatedAt,
                },
                approval = approval is null ? null : new { approval.ApprovalId, approval.State, approval.ReviewDeadline, approval.UsableUntil, reviewer = decision?.ReviewerSubject, decision = decision?.Decision },
                authorities = authorities.Select(a => new { a.AuthorityId, a.State, a.IssuedAt, a.ExpiresAt, a.ConsumedAt, a.ExecutionId, a.PolicyRevision }),
                execution,
                events = events.Select(e => new { e.Sequence, e.EventType, e.OccurredAt, outcome = (string?)e.Body["outcome"], reason = (string?)e.Body["reasonCode"], e.EventHash }),
            });
        });
    }

    private static VerifiedPrincipal Me(HttpContext ctx) => VerifiedPrincipal.FromClaims(ctx.User) ?? throw new UnauthorizedAccessException();

    // Maps expected domain refusals to explicit HTTP results without leaking internals.
    private static async Task<IResult> Guarded(Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (DelegationException ex) when (ex.Code == "NOT_FOUND")
        {
            return Results.NotFound();
        }
        catch (DelegationException ex)
        {
            return Results.Problem(statusCode: ex.Code == "POLICY_UNAVAILABLE" ? 503 : 403, title: ex.Code);
        }
        catch (ApprovalException ex)
        {
            return ex.Code switch
            {
                "NOT_FOUND" => Results.NotFound(),
                "REVIEW_NOT_PENDING" => Results.Problem(statusCode: 409, title: ex.Code),
                "IDENTITY_UNAVAILABLE" or "POLICY_UNAVAILABLE" => Results.Problem(statusCode: 503, title: ex.Code),
                _ => Results.Problem(statusCode: 403, title: ex.Code),
            };
        }
        catch (RegistryException ex)
        {
            return Results.Problem(statusCode: ex.Code is "TOOL_NOT_FOUND" or "REVISION_NOT_FOUND" or "SERVER_NOT_FOUND" ? 404 : 409, title: ex.Code);
        }
        catch (InvalidOperationException ex) when (ex.Message is "INVALID_RELEASE" or "RELEASE_CONTENT_CONFLICT" or "RELEASE_NOT_REGISTERED")
        {
            return Results.Problem(statusCode: 409, title: ex.Message);
        }
    }
}
