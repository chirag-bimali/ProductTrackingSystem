namespace PTS.Application.Authorization;

internal sealed class CompositePolicy(string name, IEnumerable<IAuthorizationRule> rules) : IPolicy
{
    private readonly IAuthorizationRule[] requiredRules = [.. rules];

    public string Name => name;

    public async Task<bool> EvaluateAsync(AuthorizationContext context, CancellationToken ct)
    {
        foreach (var rule in requiredRules)
        {
            if (!await rule.IsSatisfiedAsync(context, ct))
                return false;
        }

        return requiredRules.Length > 0;
    }
}
