namespace PTS.Application.Authorization;

internal readonly record struct AuthorizationContext(Guid UserId, Guid? ResourceId);

internal interface IPolicy
{
    string Name { get; }
    Task<bool> EvaluateAsync(AuthorizationContext context, CancellationToken ct);
}
