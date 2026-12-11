namespace PTS.Application.Authorization;

internal interface IAuthorizationRule
{
    Task<bool> IsSatisfiedAsync(AuthorizationContext context, CancellationToken ct);
}
