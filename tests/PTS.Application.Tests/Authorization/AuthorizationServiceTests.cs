using Microsoft.Extensions.Logging.Abstractions;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Authorization;
using PTS.Domain.Entities.Identities;
using Xunit;

namespace PTS.Application.Tests.Authorization;

public sealed class AuthorizationServiceTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Public_access_is_explicit_and_cannot_be_combined_with_other_access()
    {
        var service = Service(false);
        Assert.Null(await service.AuthorizeAsync(new Public(), default));
        Assert.NotNull(await service.AuthorizeAsync(new Contradictory(), default));
        Assert.NotNull(await service.AuthorizeAsync(new Undeclared(), default));
        Assert.NotNull(await service.AuthorizeAsync(new Disabled(), default));
        Assert.NotNull(await service.AuthorizeAsync(new Protected(), default));
    }

    [Theory]
    [InlineData("LocalAdmin", true)]
    [InlineData("SuperAdmin", false)]
    [InlineData("Unknown", false)]
    public async Task Only_explicit_role_grants_allow_a_protected_action(string role, bool allowed)
    {
        var service = Service(true, role);
        Assert.Equal(allowed, await service.AuthorizeAsync(new Protected(), default) is null);
        Assert.NotNull(await service.AuthorizeAsync(new UndefinedPermission(), default));
        Assert.NotNull(await service.AuthorizeAsync(new Undeclared(), default));
        Assert.NotNull(await service.AuthorizeAsync(new Contradictory(), default));
        Assert.False(RoleGrants.Allows(role, "new.permission"));
    }

    [Fact]
    public async Task Missing_rules_invalid_resources_and_failed_evaluations_never_allow_access()
    {
        var resourceId = Guid.NewGuid();
        var request = new Scoped(resourceId);
        Assert.NotNull(await Service(true, "LocalAdmin").AuthorizeAsync(request, default));
        var allow = new TestPolicy(
            "scope",
            (context, _) =>
                Task.FromResult(context == new AuthorizationContext(ActorId, resourceId))
        );
        var service = Service(true, "LocalAdmin", allow);
        Assert.Null(await service.AuthorizeAsync(request, default));
        Assert.NotNull(await service.AuthorizeAsync(new Scoped(Guid.Empty), default));
        Assert.NotNull(await service.AuthorizeAsync(new InvalidResource(), default));
        var failing = new TestPolicy("scope", (_, _) => throw new InvalidOperationException());
        var error = await Service(true, "LocalAdmin", failing).AuthorizeAsync(request, default);
        Assert.Equal("auth.unavailable", error?.Code);
    }

    private sealed record TestPolicy(
        string Name,
        Func<AuthorizationContext, CancellationToken, Task<bool>> Check
    ) : IPolicy
    {
        public Task<bool> EvaluateAsync(AuthorizationContext context, CancellationToken ct) =>
            Check(context, ct);
    }

    private static AuthorizationService Service(
        bool signedIn,
        string role = "",
        params IPolicy[] policies
    ) =>
        new(
            new Actor(signedIn),
            new Assignments(role),
            new PolicyProvider(policies),
            NullLogger<AuthorizationService>.Instance
        );

    [PublicAccess]
    private sealed record Public;

    [DenyAccess]
    private sealed record Disabled;

    private sealed record Undeclared;

    [PublicAccess, RequirePermission(Permissions.Kyc.Approve)]
    private sealed record Contradictory;

    [RequirePermission(Permissions.Kyc.Approve)]
    private sealed record Protected;

    [RequirePermission("missing.permission")]
    private sealed record UndefinedPermission;

    [RequirePermission(Permissions.Kyc.Approve), RequirePolicy("scope", nameof(Id))]
    private sealed record Scoped(Guid Id);

    [RequirePermission(Permissions.Kyc.Approve), RequirePolicy("scope", "Missing")]
    private sealed record InvalidResource;

    private sealed record Actor(bool HasCompleteIdentity) : IAuthenticatedCurrentUser
    {
        public Guid Id => ActorId;
        public string Email => "test@example.test";
        public IReadOnlyCollection<string> Roles => [];

        public bool IsInRole(string role) => false;
    }

    private sealed class Assignments(string role) : IUserRoleRepository
    {
        public Task<List<string>> GetRoleNamesAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult(userId == ActorId ? new List<string> { role } : []);

        public Task<UserRole?> GetByIdAsync(Guid id, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<List<UserRole>> GetAllAsync(CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<List<UserRole>> GetAllAsync(int page, int size, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task AddAsync(UserRole entity, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task AddRangeAsync(IEnumerable<UserRole> entities, CancellationToken ct) =>
            throw new NotSupportedException();

        public void Remove(UserRole entity) => throw new NotSupportedException();
    }
}
