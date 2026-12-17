# 07 — Future implementation cookbook

[Handbook home](README.md) · [Permissions](03-permissions.md) · [Policies](04-policies.md) · [Testing](08-testing-and-troubleshooting.md)

All examples in this chapter are **hypothetical future code**, except snippets explicitly labeled “existing.” The current system uses application request attributes, `RoleGrants`, and application policies. Do not copy ASP.NET Core policy examples and assume they automatically secure dispatcher calls.

## Recipe: create a publicly accessible feature

Use for a request that must be callable without a signed-in identity, such as login or registration.

### Application request and handler

The following is a small, self-contained example. A real feature would usually read its public data from a repository.

```csharp
using PTS.Application.Common.Response;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.PublicCatalog;

public sealed record PublicNotice(string Text);

[PublicAccess]
public sealed record ListPublicNoticesQuery : IQuery<IReadOnlyList<PublicNotice>>;

public sealed class ListPublicNoticesHandler
    : IQueryHandler<ListPublicNoticesQuery, IReadOnlyList<PublicNotice>>
{
    public Task<Result<IReadOnlyList<PublicNotice>>> Handle(
        ListPublicNoticesQuery query,
        CancellationToken ct)
    {
        IReadOnlyList<PublicNotice> notices = [new("Service information")];
        return Task.FromResult<Result<IReadOnlyList<PublicNotice>>>(notices);
    }
}
```

`PublicAccess` cannot be combined with `DenyAccess`, `RequirePermission`, or `RequirePolicy`. The query still passes through validation and its handler.

### HTTP route

If its controller is marked `[Authorize]`, override that at the endpoint:

```csharp
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Features.PublicCatalog;

namespace PTS.API.Controllers;

[AllowAnonymous]
public sealed class PublicCatalogController(IDispatcher dispatcher) : ApiControllerBase
{
    [HttpGet("notices")]
    public async Task<IActionResult> Notices(CancellationToken ct) =>
        FromResult(
            await dispatcher.DispatchQuery<
                ListPublicNoticesQuery,
                IReadOnlyList<PublicNotice>
            >(new(), ct)
        );
}
```

Otherwise the MVC gate would reject the request before the public application declaration runs. `AuthController` shows the existing pattern: controller `[AllowAnonymous]` plus public Login/Register request types.

### Files and behavior

- Add the query and handler under the Application feature.
- Add/modify the controller only if an HTTP route is needed.
- Do not add a role grant or policy.
- Verify anonymous request succeeds when valid, and malformed input still fails validation.

Success skips identity and permission checks. Failure from validation or handler still returns its normal error.

## Recipe: restrict a feature to a permission that already exists

Use when an existing permission exactly represents the new operation.

The existing [`CreateMaterialCommand`](../../src/PTS.Application/Features/Materials/Commands/CreateMaterial/CreateMaterialCommand.cs#L7) is the checked example:

```csharp
[RequirePermission(Permissions.Materials.Create)]
public sealed record CreateMaterialCommand(
    string NameEn,
    string NameNp,
    Guid MaterialCategoryId,
    string? Description,
    IReadOnlyCollection<MaterialUnitInput> Units
) : ICommand<Guid>;
```

Its existing handler is [`CreateMaterialCommandHandler`](../../src/PTS.Application/Features/Materials/Commands/CreateMaterial/CreateMaterialCommandHandler.cs#L8). For a future request, use the same attribute only when that permission accurately represents the operation.

No `RoleGrants` edit is required if the target role already has that permission. The authorization service validates that the constant is in `Permissions.All`, reads current role assignments, and invokes the handler only after a grant.

Files: request type, relevant handler, and possibly a controller route. Add a test proving an allowed role reaches the feature and a disallowed role does not.

## Recipe: create and grant a new permission

Use when no existing permission accurately describes the capability. Example `reports.export` is hypothetical.

### 1. Add the constant

```csharp
public static class Permissions
{
    // Keep the existing groups and add this new nested group.
    public static class Reports
    {
        public const string Export = "reports.export";
    }
}
```

Add it inside the existing `Permissions` class. `Permissions.All` discovers nested public static string constants automatically.

### 2. Grant it explicitly

Add the permission to the least-privileged intended role branch in `RoleGrants.Allows`, for example:

```csharp
internal static class RoleGrants
{
    public static bool Allows(string role, string permission) =>
        role switch
        {
            "LocalAdmin" => permission is
                Permissions.LocalAdmin.Access
                or Permissions.Kyc.Approve
                or Permissions.Kyc.Locations
                or Permissions.Kyc.ReadFile
                or Permissions.Reports.Export,
            _ => false,
        };
}
```

This illustrates one role branch, not a replacement for the existing branches. Add the new permission to the intended existing role case and retain all other cases. This is the active grant source. Adding an entity row to `RolePermission` does not currently change access.

### 3. Declare it on every request type

```csharp
[RequirePermission(Permissions.Reports.Export)]
public sealed record ExportReportQuery(Guid ReportId) : IQuery<Stream>;
```

If the actor must own/ be assigned the `ReportId`, use a policy too; a broad permission is not a resource ownership check.

### 4. Test

Test a role with the new grant, a role without it, an unknown role, and a missing identity. Also run `RequestAccessDeclarationTests`, which scans concrete request types for valid access declarations.

Success requires both a valid permission constant and at least one current role grant. If the constant is valid but no role grants it, the request correctly remains forbidden.

## Recipe: add a custom application policy

Use when a permission is necessary but not sufficient, for example “must own an approved report.”

### Rule and feature port

```csharp
using PTS.Application.Authorization;

namespace PTS.Application.Features.Reports.Authorization;

public interface IReportAuthorizationReader
{
    Task<bool> IsApprovedOwnerAsync(Guid actorId, Guid reportId, CancellationToken ct);
    Task<bool> IsExportEnabledAsync(Guid reportId, CancellationToken ct);
    Task<bool> IsOwnerAsync(Guid actorId, Guid reportId, CancellationToken ct);
    Task<bool> IsAssignedReviewerAsync(Guid actorId, Guid reportId, CancellationToken ct);
}

internal sealed class ApprovedReportOwner(IReportAuthorizationReader reports)
    : IAuthorizationRule
{
    public async Task<bool> IsSatisfiedAsync(AuthorizationContext context, CancellationToken ct) =>
        context.ResourceId is Guid reportId
        && await reports.IsApprovedOwnerAsync(context.UserId, reportId, ct);
}

internal sealed class ReportExportEnabled(IReportAuthorizationReader reports)
    : IAuthorizationRule
{
    public async Task<bool> IsSatisfiedAsync(AuthorizationContext context, CancellationToken ct) =>
        context.ResourceId is Guid reportId
        && await reports.IsExportEnabledAsync(reportId, ct);
}

internal sealed class OwnerOrReviewer(IReportAuthorizationReader reports) : IAuthorizationRule
{
    public async Task<bool> IsSatisfiedAsync(AuthorizationContext context, CancellationToken ct)
    {
        if (context.ResourceId is not Guid reportId)
            return false;

        return await reports.IsOwnerAsync(context.UserId, reportId, ct)
            || await reports.IsAssignedReviewerAsync(context.UserId, reportId, ct);
    }
}
```

The `Report` feature does not exist in this repository. Implement `IReportAuthorizationReader` against the future feature's actual persistence model; do not copy this interface name as if it were already registered.

### Policy and dependency registration

```csharp
// In PTS.Application.DependencyInjection.AddApplication:
services.AddPolicy(
    "Reports.ApprovedOwner",
    rules => rules.Require<ApprovedReportOwner>()
);
services.AddPolicy(
    "Reports.OwnerOrReviewer",
    rules => rules.Require<OwnerOrReviewer>()
);

// In PTS.Infrastructure.DependencyInjection.AddInfrastructure:
services.AddScoped<IReportAuthorizationReader, ReportAuthorizationReader>();
```

`IAuthorizationRule`, `AuthorizationContext`, and `AddPolicy` are internal application types. Implement and register the rule in the Application assembly alongside the current patterns. The port is public so the Infrastructure project can implement it. The concrete reader must be written for the new feature's domain and registered with an appropriate lifetime.

### Request declaration

```csharp
[RequirePermission(Permissions.Reports.Export)]
[RequirePolicy("Reports.ApprovedOwner", nameof(ReportId))]
public sealed record ExportReportQuery(Guid ReportId) : IQuery<Stream>;
```

The request property must be a public, non-indexed `Guid` property with a public getter. The application service checks the permission first and then evaluates the policy. Missing policy, missing resource, or false rule denies.

Keep the handler/repository operation's authorization-sensitive ownership and state checks too. If the operation mutates data, recheck those facts inside the transaction.

## Recipe: combine policy conditions

Use multiple `Require<T>()` calls for **AND**:

```csharp
services.AddPolicy(
    "Reports.Exportable",
    rules => rules
        .Require<ApprovedReportOwner>()
        .Require<ReportExportEnabled>()
);
```

Both rule classes must implement `IAuthorizationRule`, be resolvable in the scope, and return true. `CompositePolicy` stops after the first false result. For a feature without a report domain, the second rule and its port method are future additions; the exact `Require<T>()` composition API is the current one.

The `OwnerOrReviewer` example above checks **OR** inside a single rule. If the checks already exist as separate rules, use `Require(PolicyCondition.Any(...))`. Chaining two `Require<T>()` calls would require both to pass.

See [how conditions combine](04-policies.md#combining-conditions) and the [working example of nested `All`, `Any` and `Not`](../../tests/PTS.Application.Tests/Authorization/PolicyRegistrationTests.cs#L55).

## Recipe: authorize a resource using the existing pattern

KYC review is the existing resource-policy example. For a future report:

1. Put a permission and `[RequirePolicy("Reports.Read", nameof(ReportId))]` on the request.
2. Implement an internal `IAuthorizationRule` that validates `ResourceId` and calls an injected repository with `UserId` and `ResourceId`.
3. Register the named policy in `AddApplication`.
4. Register the repository implementation in Infrastructure DI.
5. Keep operation-time checks in the handler/writer, especially for writes.
6. Test correct owner, another user's report, missing report ID, and assignment change between policy and write.

Success: valid permission and policy rule passes; handler is entered. Failure: no role grant / wrong owner / missing policy / false rule denies before handler. If a race occurs after the policy, the write must still refuse it.

## Recipe: add an ASP.NET Core authorization handler

**This is an extension, not existing application behavior.** Use it when authorization is specifically an HTTP/controller or endpoint concern. It does not run automatically for `IDispatcher` requests.

### Requirement and handler

```csharp
using Microsoft.AspNetCore.Authorization;

public sealed record ExportClaimRequirement(string ClaimType, string ExpectedValue)
    : IAuthorizationRequirement;

public sealed class ExportClaimHandler : AuthorizationHandler<ExportClaimRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ExportClaimRequirement requirement)
    {
        if (context.User.HasClaim(requirement.ClaimType, requirement.ExpectedValue))
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
```

### Registration and use

Add the handler and named ASP.NET policy in the API startup:

```csharp
builder.Services.AddSingleton<IAuthorizationHandler, ExportClaimHandler>();
builder.Services.AddAuthorization(options =>
    options.AddPolicy("CanExport", policy =>
        policy.AddRequirements(new ExportClaimRequirement("export", "allowed"))));
```

Then apply `[Authorize(Policy = "CanExport")]` to an action or controller. For a dispatched command/query, also declare the application-level permission/policy. If an ASP.NET rule must inspect the request resource, use `IAuthorizationService.AuthorizeAsync(User, resource, policyName)` or an endpoint integration designed for that purpose; the application `AuthorizationContext` is not automatically passed into ASP.NET handlers.

Success/failure happens before or at the HTTP action depending on the ASP.NET resource pipeline. Add a controller integration test with allowed and missing claims. Do not treat the claim as an application permission unless the application authorization system explicitly consumes it.

## Recipe: add authorization to a command or query

1. Define a typed `ICommand<T>` or `IQuery<T>` request class.
2. Add exactly one access mode: `[PublicAccess]`, `[DenyAccess]`, or `[RequirePermission(...)]` (optionally with `[RequirePolicy(...)]`).
3. Implement `ICommandHandler<,>` or `IQueryHandler<,>` in Application; existing DI scanning finds it.
4. Dispatch through `IDispatcher`, not by directly invoking a handler from the controller.
5. If it is a protected HTTP route, add the appropriate MVC attribute where the controller boundary requires it.
6. Keep resource and transactional checks near the data operation.
7. Add unit tests for the declaration and service decision, then route/integration tests where host wiring matters.

Missing access metadata is invalid and denied. A concrete request missing a valid declaration also fails the reflection-based request declaration test.

## Recipe: test authorization behavior

Follow the actual test layers:

### Unit: declaration and permission/policy decision

Use `AuthorizationServiceTests` to cover public, disabled, undeclared/contradictory requests, role grants, missing policies, invalid resource IDs, false rules, and lookup exceptions. Use `PolicyRegistrationTests` for empty registration and rule composition/short-circuit behavior.

```csharp
// Example assertions from the existing authorization test fixture:
Assert.Null(await service.AuthorizeAsync(new Public(), default));
Assert.NotNull(await service.AuthorizeAsync(new Undeclared(), default));
Assert.False(RoleGrants.Allows("Unknown", Permissions.Kyc.Approve));
```

This is based on existing tests; test fixture types like `Public` and `Undeclared` are private test-only records.

### Integration: actual API result

`ApproveKycPostgresTests` demonstrates anonymous 401, missing permission/assignment 403, success 204, stale conflict 409, assignment recheck, and concurrent decision behavior. It is skipped unless `PTS_AUTH_TEST_POSTGRES` points to a PostgreSQL server that permits isolated test database creation.

### Every request: declaration invariant

`RequestAccessDeclarationTests` reflects over concrete application `IRequest<>` types and fails if any `AccessDeclaration` is invalid. Add a request type before running this test; do not make a test-only exception to the declaration invariant.

See [08 — Tests and troubleshooting](08-testing-and-troubleshooting.md) for precise commands and limits.
