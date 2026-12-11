using Microsoft.Extensions.Logging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Authorization;

internal sealed class AuthorizationService(
    IAuthenticatedCurrentUser actor,
    IUserRoleRepository assignments,
    PolicyProvider policies,
    ILogger<AuthorizationService> logger
)
{
    public async Task<Error?> AuthorizeAsync<TRequest>(TRequest request, CancellationToken ct)
    {
        var access = AccessFor<TRequest>.Declaration;

        if (request?.GetType() != typeof(TRequest))
            return Denied();

        if (!access.IsValid)
            return Denied();

        if (access.IsDisabled)
            return Denied();

        if (access.IsPublic)
            return null;

        if (!actor.HasCompleteIdentity)
            return Error.Unauthorized("auth.unauthenticated", "Sign in to perform this action.");

        try
        {
            var roles = await assignments.GetRoleNamesAsync(actor.Id, ct);

            if (!roles.Any(role => RoleGrants.Allows(role, access.Permission!)))
                return Denied();

            if (access.Policy is null)
                return null;

            var policy = policies.Find(access.Policy.Name);

            if (policy is null)
                return Denied();

            var resourceId = (Guid?)access.ResourceId?.GetValue(request);

            if (resourceId == Guid.Empty)
                return Denied();

            var context = new AuthorizationContext(actor.Id, resourceId);

            return await policy.EvaluateAsync(context, ct) ? null : Denied();
        }
        catch (Exception error) when (!ct.IsCancellationRequested)
        {
            logger.LogError(
                error,
                "Authorization lookup failed for {Request}",
                typeof(TRequest).Name
            );
            return Error.Failure("auth.unavailable", "Cannot verify access.");
        }
    }

    private static Error Denied() => Error.Forbidden("auth.forbidden", "Access denied.");
}
