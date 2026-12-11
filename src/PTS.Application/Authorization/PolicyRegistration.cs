using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PTS.Application.Authorization;

internal sealed class PolicyRules
{
    private readonly List<Type> ruleTypes = [];

    public PolicyRules Require<TRule>()
        where TRule : class, IAuthorizationRule
    {
        ruleTypes.Add(typeof(TRule));
        return this;
    }

    internal Type[] ToArray() => ruleTypes.ToArray();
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

        var ruleTypes = rules.ToArray();

        if (ruleTypes.Length == 0)
            throw new ArgumentException(
                $"Policy '{name}' must require at least one rule.",
                nameof(configure)
            );

        foreach (var ruleType in ruleTypes)
            services.TryAddScoped(ruleType);

        services.AddScoped<IPolicy>(scope => new CompositePolicy(
            name,
            ruleTypes.Select(type => (IAuthorizationRule)scope.GetRequiredService(type))
        ));
    }
}
