# 04 — Policies and resource scope

[Handbook home](README.md) · [Architecture](01-architecture.md) · [Permissions](03-permissions.md) · [KYC execution example](05-application-usage.md#kyc-review-and-resource-scoping)

## What a policy adds

A permission answers a broad question: “May this role perform this category of action?” A policy answers a more specific question using the actor and optional resource ID: “May this actor perform that action on this resource?”

In this application, `[RequirePolicy]` is an additional check after a permission check. It is not a replacement for a permission. The `AuthorizationContext` contains only `UserId` and nullable `ResourceId`; a rule can use injected repositories to look up other facts.

## Current policy components

```mermaid
flowchart LR
    Attribute["RequirePolicy(name, resource property)"] --> Access["AccessDeclaration"]
    Access --> Service["AuthorizationService"]
    Service --> Provider["PolicyProvider.Find(name)"]
    Provider --> Composite["CompositePolicy"]
    Composite --> R1["IAuthorizationRule A"]
    Composite --> R2["IAuthorizationRule B"]
    R1 --> And{"All required rules true?"}
    R2 --> And
    And -->|Yes| Allow["Policy passes"]
    And -->|No| Deny["Policy fails closed"]
    Registration["AddPolicy(... Require<T> ...)"] --> Provider
    Registration --> Composite
    Scope["DI scope"] --> R1
    Scope --> R2
```

The actual abstractions are [`AuthorizationContext` and `IPolicy`](../../src/PTS.Application/Authorization/IPolicy.cs#L3), [`IAuthorizationRule`](../../src/PTS.Application/Authorization/IAuthorizationRule.cs#L3), [`CompositePolicy`](../../src/PTS.Application/Authorization/CompositePolicy.cs#L3), [`PolicyProvider`](../../src/PTS.Application/Authorization/PolicyProvider.cs#L3), and [`PolicyRegistration`](../../src/PTS.Application/Authorization/PolicyRegistration.cs#L6).

## Registration and execution

`PolicyRegistration.AddPolicy(name, configure)`:

1. Rejects a blank name.
2. Runs the configuration callback to collect rule types.
3. Rejects an empty rule list.
4. Registers each rule type as scoped if not already registered.
5. Registers one scoped `IPolicy` factory that resolves those rules and builds a `CompositePolicy`.

`PolicyProvider` builds a name-keyed dictionary from the registered `IPolicy` objects. `Find(name)` returns the exact ordinal match or `null`. Duplicate names are not merged; dictionary construction fails if duplicate policies have the same name.

`CompositePolicy.EvaluateAsync` calls rules sequentially and stops at the first false result. The return is true only after every rule passes and at least one rule exists. A `CancellationToken` is passed to every rule.

## Combining conditions

`PolicyRules.Require<RuleA>().Require<RuleB>()` creates **AND** behavior: both rules must return true. There is no `PolicyCondition`, `AndCondition`, or `OrCondition` abstraction in the source.

For OR behavior, put the disjunction inside one `IAuthorizationRule` implementation (or add a new composition abstraction). A rule that returns `true` when either sub-check succeeds can be registered as one required rule. Do not assume adding two `Require<T>()` calls means “either”; it means “both.”

See [the composition recipe](07-cookbook.md#recipe-combine-policy-conditions) for complete future examples.

## Resource IDs in declarations

`RequirePolicyAttribute` accepts a policy name and an optional request property name:

```csharp
[RequirePermission(Permissions.Kyc.Approve)]
[RequirePolicy(KycPolicyNames.Review, nameof(ApplicationId))]
public sealed record ApproveKycCommand(Guid ApplicationId, uint ExpectedVersion, bool Business = false) : ICommand;
```

`AccessDeclaration` looks up that property using public instance reflection and accepts it only when:

- it exists on the request type;
- its type is exactly `Guid`;
- it has a public getter; and
- it is not an indexer.

An absent property, nullable `Guid?`, non-public getter, or indexer leaves the declaration invalid. At authorization time, an empty `Guid` is denied. With no resource property, `AuthorizationContext.ResourceId` remains `null`; rules must handle that intentionally.

The complete extraction/validation is in [`AccessDeclaration`](../../src/PTS.Application/Authorization/AccessAttributes.cs#L25), and the KYC declaration is in [`ApproveKycCommand`](../../src/PTS.Application/Features/Kyc/Commands/ApproveKyc/ApproveKycCommand.cs#L7).

## Named policies in this application

### `Kyc.Review`

- Registered in `AddApplication()` with the single `AssignedToApplication` rule.
- Used by both `ApproveKycCommand` and `RejectKycCommand`.
- Passes `ApplicationId` as `AuthorizationContext.ResourceId`.
- Calls `IKycReviewReader.IsAssignedToApplicationAsync(actorId, applicationId)`.
- The reader derives the reviewer’s municipality from the `LocalAdmins` row and matches it to the case's current review municipality.
- The policy preflight confirms assignment, not final decision eligibility. The writer rechecks current assignment, status, and expected version inside a transaction before persisting a decision.

Source: [registration](../../src/PTS.Application/DependencyInjection.cs#L55), [rule](../../src/PTS.Application/Authorization/Policies/Kyc/AssignedToApplication.cs#L5), [reader](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L19), and [transactional writer](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs#L43).

The rule's complete current implementation is intentionally small:

```csharp
internal sealed class AssignedToApplication(IKycReviewReader reviews) : IAuthorizationRule
{
    public Task<bool> IsSatisfiedAsync(AuthorizationContext context, CancellationToken ct)
    {
        if (context.ResourceId is not Guid applicationId)
            return Task.FromResult(false);

        return reviews.IsAssignedToApplicationAsync(context.UserId, applicationId, ct);
    }
}
```

Source: [AssignedToApplication.cs](../../src/PTS.Application/Authorization/Policies/Kyc/AssignedToApplication.cs#L5). The missing-resource branch is a deny, not a “no extra condition” shortcut.

### `Kyc.ApprovedOwner`

- Registered with `GetMyBusinessQuery.ApprovedOwner`.
- Used only by the `GetMyBusinessQuery`, alongside `business.operate`.
- Does not declare a resource property; the policy context resource is `null`.
- Checks for an approved business belonging to the authenticated actor by calling `IApprovedBusinessReader.FindAsync(context.UserId)`.
- The query handler reads the business again to return it, and returns `kyc.not_approved` if the business is absent at that later point.

Source: [query and rule](../../src/PTS.Application/Features/Kyc/Queries/GetMyBusiness/GetMyBusinessQuery.cs#L10) and [policy registration](../../src/PTS.Application/DependencyInjection.cs#L55).

## Policy and transaction checks solve different problems

The application authorization service runs before the handler. Between that check and the write, a role assignment, municipality assignment, or application state could change. KYC decisions therefore repeat critical facts in `KycReviewWriter.DecideAsync` under a database transaction and row locks.

This gives two checks with distinct jobs:

```text
Policy: Is this actor assigned to this submitted case right now?
Writer: Is the actor still assigned, is this section in the allowed state, and is the opened version still current?
```

The writer returns `kyc.review_not_found` when it cannot find an assigned review and `kyc.review_changed` when status/version changed. These errors are not interchangeable with `auth.forbidden`.

## Not an ASP.NET Core policy

`IPolicy` is an **application-layer interface**, not `Microsoft.AspNetCore.Authorization.IAuthorizationPolicyProvider` and not an MVC authorization policy. The project calls `AddAuthorization()` in `Program.cs`, but there is no custom ASP.NET `IAuthorizationHandler` implementation. The `[Authorize]` attributes on the KYC controllers use the default authenticated-user requirement, not these named application policies.

If a future HTTP endpoint needs an ASP.NET policy, register `IAuthorizationRequirement`/`AuthorizationHandler<TRequirement>` with the ASP.NET authorization services and attach `[Authorize(Policy = "...")]`. That remains separate from command/query declarations; see [the integration recipe](07-cookbook.md#recipe-add-an-aspnet-core-authorization-handler).
