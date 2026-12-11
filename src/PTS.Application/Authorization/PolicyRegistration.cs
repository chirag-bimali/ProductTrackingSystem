using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PTS.Application.Authorization;

internal sealed class PolicyRules
{
    private readonly List<PolicyCondition> conditions = [];

    public PolicyRules Require<TRule>()
        where TRule : class, IAuthorizationRule
    {
        return Require(PolicyCondition.Rule<TRule>());
    }

    internal PolicyRules Require(PolicyCondition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        conditions.Add(condition);
        return this;
    }

    internal PolicyCondition[] ToArray() => [.. conditions];
}

internal static class PolicyRegistration
{
    public static void AddPolicy(
        this IServiceCollection services,
        string name,
        Action<PolicyRules> configure
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var rules = new PolicyRules();

        configure(rules);

        var conditions = rules.ToArray();

        if (conditions.Length == 0)
            throw new ArgumentException(
                $"Policy '{name}' must require at least one condition.",
                nameof(configure)
            );

        foreach (var ruleType in conditions.SelectMany(condition => condition.RuleTypes).Distinct())
            services.TryAddScoped(ruleType);

        services.AddScoped<IPolicy>(scope => new CompositePolicy(name, conditions, scope));
    }
}
