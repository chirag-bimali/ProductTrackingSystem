namespace PTS.Application.Authorization;

internal sealed class PolicyProvider(IEnumerable<IPolicy> registeredPolicies)
{
    private readonly Dictionary<string, IPolicy> policies =
        registeredPolicies.ToDictionary(policy => policy.Name, StringComparer.Ordinal);

    public IPolicy? Find(string name) => policies.GetValueOrDefault(name);
}
