namespace PTS.Application.Authorization;

internal abstract record PolicyCondition
{
    internal abstract IEnumerable<Type> RuleTypes { get; }

    internal static PolicyCondition Rule<TRule>()
        where TRule : class, IAuthorizationRule =>
        new RuleNode(typeof(TRule));

    internal static PolicyCondition All(params PolicyCondition[] children) =>
        new AllNode(ValidateChildren(children));

    internal static PolicyCondition Any(params PolicyCondition[] children) =>
        new AnyNode(ValidateChildren(children));

    internal static PolicyCondition Not(PolicyCondition child) =>
        new NotNode(child ?? throw new ArgumentNullException(nameof(child)));

    private static PolicyCondition[] ValidateChildren(PolicyCondition[] children)
    {
        ArgumentNullException.ThrowIfNull(children);

        if (children.Length == 0)
            throw new ArgumentException(
                "A condition group must contain at least one condition.",
                nameof(children)
            );

        if (children.Any(child => child is null))
            throw new ArgumentException(
                "A condition group cannot contain null conditions.",
                nameof(children)
            );

        return [.. children];
    }

    internal sealed record RuleNode(Type RuleType) : PolicyCondition
    {
        internal override IEnumerable<Type> RuleTypes
        {
            get
            {
                yield return RuleType;
            }
        }
    }

    internal sealed record AllNode(IReadOnlyList<PolicyCondition> Children) : PolicyCondition
    {
        internal override IEnumerable<Type> RuleTypes =>
            Children.SelectMany(child => child.RuleTypes);
    }

    internal sealed record AnyNode(IReadOnlyList<PolicyCondition> Children) : PolicyCondition
    {
        internal override IEnumerable<Type> RuleTypes =>
            Children.SelectMany(child => child.RuleTypes);
    }

    internal sealed record NotNode(PolicyCondition Child) : PolicyCondition
    {
        internal override IEnumerable<Type> RuleTypes => Child.RuleTypes;
    }
}
