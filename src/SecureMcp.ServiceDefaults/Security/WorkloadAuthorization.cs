// Interface-level authorization for internal endpoints: the caller must be an authenticated
// WORKLOAD (service account) whose client id is on the endpoint's allowlist. Passing this check
// only permits calling the interface; operation-level authority is still verified separately.
using Microsoft.AspNetCore.Authorization;

namespace SecureMcp.ServiceDefaults.Security;

public sealed class WorkloadCallerRequirement(params string[] allowedClients) : IAuthorizationRequirement
{
    public IReadOnlySet<string> AllowedClients { get; } = new HashSet<string>(allowedClients, StringComparer.Ordinal);
}

public sealed class WorkloadCallerHandler : AuthorizationHandler<WorkloadCallerRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, WorkloadCallerRequirement requirement)
    {
        var principal = VerifiedPrincipal.FromClaims(context.User);
        if (principal is { IsWorkload: true, ClientId: { } clientId } && requirement.AllowedClients.Contains(clientId))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}

public sealed class HumanCallerRequirement : IAuthorizationRequirement;

public sealed class HumanCallerHandler : AuthorizationHandler<HumanCallerRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, HumanCallerRequirement requirement)
    {
        if (VerifiedPrincipal.FromClaims(context.User) is { IsHuman: true })
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
