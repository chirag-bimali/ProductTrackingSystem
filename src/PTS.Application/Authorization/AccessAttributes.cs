using System.Reflection;

namespace PTS.Application.Authorization;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class PublicAccessAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class DenyAccessAttribute : Attribute;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RequirePermissionAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RequirePolicyAttribute(string name, string? resourceIdProperty = null)
    : Attribute
{
    public string Name { get; } = name;
    public string? ResourceIdProperty { get; } = resourceIdProperty;
}

internal sealed class AccessDeclaration
{
    public bool IsPublic { get; }
    public bool IsDisabled { get; }
    public string? Permission { get; }
    public RequirePolicyAttribute? Policy { get; }
    public PropertyInfo? ResourceId { get; }
    public bool IsValid { get; }

    public AccessDeclaration(Type requestType)
    {
        IsPublic = requestType.IsDefined(typeof(PublicAccessAttribute), false);

        IsDisabled = requestType.IsDefined(typeof(DenyAccessAttribute), false);

        var grant = requestType.GetCustomAttribute<RequirePermissionAttribute>(false);
        Permission = grant?.Name;

        Policy = requestType.GetCustomAttribute<RequirePolicyAttribute>(false);

        if (IsPublic || IsDisabled)
        {
            IsValid = IsPublic != IsDisabled && grant is null && Policy is null;
            return;
        }

        if (Permission is null || !Permissions.All.Contains(Permission))
            return;

        if (Policy is not null && string.IsNullOrWhiteSpace(Policy.Name))
            return;

        if (Policy?.ResourceIdProperty is string name)
        {
            ResourceId = requestType.GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            if (
                ResourceId?.PropertyType != typeof(Guid)
                || ResourceId.GetMethod?.IsPublic != true
                || ResourceId.GetIndexParameters().Length != 0
            )
                return;
        }
        IsValid = true;
    }
}

internal static class AccessFor<TRequest>
{
    internal static readonly AccessDeclaration Declaration = new(typeof(TRequest));
}
