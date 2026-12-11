using Microsoft.Extensions.DependencyInjection;

namespace PTS.Application.Authorization;

internal sealed class CompositePolicy(
    string name,
    IEnumerable<PolicyCondition> conditions,
    IServiceProvider services
) : IPolicy
{
    private readonly PolicyCondition[] conditions = [.. conditions];

    public string Name => name;

    public async Task<bool> EvaluateAsync(AuthorizationContext context, CancellationToken ct)
    {
        foreach (var condition in conditions)
        {
            if (!await EvaluateConditionAsync(condition, context, ct))
                return false;
        }

        return conditions.Length > 0;
    }

    private async Task<bool> EvaluateConditionAsync(
        PolicyCondition condition,
        AuthorizationContext context,
        CancellationToken ct
    )
    {
        switch (condition)
        {
            case PolicyCondition.RuleNode rule:
            {
                var instance = (IAuthorizationRule)services.GetRequiredService(rule.RuleType);
                return await instance.IsSatisfiedAsync(context, ct);
            }

            case PolicyCondition.AllNode all:
                foreach (var child in all.Children)
                {
                    if (!await EvaluateConditionAsync(child, context, ct))
                        return false;
                }

                return true;

            case PolicyCondition.AnyNode any:
                foreach (var child in any.Children)
                {
                    if (await EvaluateConditionAsync(child, context, ct))
                        return true;
                }

                return false;

            case PolicyCondition.NotNode not:
                return !await EvaluateConditionAsync(not.Child, context, ct);

            default:
                throw new InvalidOperationException(
                    $"Unsupported policy condition: {condition.GetType().Name}"
                );
        }
    }
}
