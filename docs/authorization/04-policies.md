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
    Composite --> Conditions["PolicyCondition: Rule, All, Any, Not"]
    Conditions --> Rule["Resolve each required IAuthorizationRule as needed"]
    Rule --> And{"All top-level conditions true?"}
    And -->|Yes| Allow["Policy passes"]
    And -->|No| Deny["Policy fails closed"]
    Registration["AddPolicy(... Require<T> ...)"] --> Provider
    Registration --> Composite
    Scope["DI scope"] --> Rule
```

See [`AuthorizationContext` and `IPolicy`](../../src/PTS.Application/Authorization/IPolicy.cs#L3), [`IAuthorizationRule`](../../src/PTS.Application/Authorization/IAuthorizationRule.cs#L3), [`CompositePolicy`](../../src/PTS.Application/Authorization/CompositePolicy.cs#L5), [`PolicyProvider`](../../src/PTS.Application/Authorization/PolicyProvider.cs#L3) and [`PolicyRegistration`](../../src/PTS.Application/Authorization/PolicyRegistration.cs#L26).

## Registration and execution

`PolicyRegistration.AddPolicy(name, configure)`:

1. Rejects a blank name.
2. Runs the configuration callback to collect conditions.
3. Rejects a policy with no conditions.
4. Registers each distinct rule type as scoped if not already registered.
5. Registers a scoped `IPolicy` factory that passes the conditions and service provider to `CompositePolicy`.

`PolicyProvider` builds a name-keyed dictionary from the registered `IPolicy` objects. `Find(name)` returns the exact ordinal match or `null`. Duplicate names are not merged; dictionary construction fails if duplicate policies have the same name.

`CompositePolicy.EvaluateAsync` checks the top-level conditions in order and stops at the first failure. It resolves a rule only when evaluation reaches it, passing the same context and cancellation token.

## Combining conditions

Chaining `Require<RuleA>().Require<RuleB>()` requires both rules to pass. For alternatives or nested checks, pass a [`PolicyCondition`](../../src/PTS.Application/Authorization/PolicyCondition.cs#L3) to `Require(...)`.

| Condition | When it passes |
|---|---|
| `Rule<T>()` | The rule returns true. |
| `All(...)` | Every child passes. Stop at the first failure. |
| `Any(...)` | At least one child passes. Stop at the first success. |
| `Not(child)` | The child returns false. |

`All` and `Any` reject empty groups. See the [composition recipe](07-cookbook.md#recipe-combine-policy-conditions) and [nested condition tests](../../tests/PTS.Application.Tests/Authorization/PolicyRegistrationTests.cs#L55).

## Resource IDs in declarations

`RequirePolicyAttribute` accepts a policy name and an optional request property name. For example, the [approval command](05-application-usage.md#approval-and-rejection) specifies `nameof(ApplicationId)`.

`AccessDeclaration` looks up that property using public instance reflection and accepts it only when:

- it exists on the request type;
- its type is exactly `Guid`;
- it has a public getter; and
- it is not an indexer.

An absent property, nullable `Guid?`, non-public getter, or indexer leaves the declaration invalid. At authorization time, an empty `Guid` is denied. With no resource property, `AuthorizationContext.ResourceId` remains `null`; rules must handle that intentionally.

The complete extraction/validation is in [`AccessDeclaration`](../../src/PTS.Application/Authorization/AccessAttributes.cs#L25), and the KYC declaration is in [`ApproveKycCommand`](../../src/PTS.Application/Features/Kyc/Commands/ApproveKyc/ApproveKycCommand.cs#L7).

## Named policies in this application

### `Kyc.ApplicationReview`

- [Registered](../../src/PTS.Application/DependencyInjection.cs#L60) with the [`ReviewerAssignedToApplication` rule](../../src/PTS.Application/Authorization/Policies/Kyc/ReviewerAssignedToApplication.cs#L5).
- Used by both `ApproveKycCommand` and `RejectKycCommand`.
- Passes `ApplicationId` as `AuthorizationContext.ResourceId`. The rule denies access if the ID is missing.
- Calls `IKycReviewReader.IsAssignedToApplicationAsync(actorId, applicationId)`.
- The reader derives the reviewer’s municipality from the `LocalAdmins` row and matches it to the case's current review municipality.
- The policy preflight confirms assignment, not final decision eligibility. The writer rechecks current assignment, status, and expected version inside a transaction before persisting a decision.

Source: [assigned cases](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L19) and [transactional writer](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs#L43).

### `Kyc.BusinessAccess`

- [Registered](../../src/PTS.Application/DependencyInjection.cs#L56) with the [`CurrentUserOwnsApprovedBusiness` rule](../../src/PTS.Application/Authorization/Policies/Kyc/CurrentUserOwnsApprovedBusiness.cs#L6).
- Used by [`GetMyBusinessQuery`](../../src/PTS.Application/Features/Kyc/Queries/GetMyBusiness/GetMyBusinessQuery.cs#L8) alongside `business.operate`.
- Does not declare a resource property; the policy context resource is `null`.
- The [reader](../../src/PTS.Infrastructure/Persistence/Repositories/ApprovedBusinessReader.cs#L9) checks that the actor owns the business and both KYC sections are approved.
- The [query handler](../../src/PTS.Application/Features/Kyc/Queries/GetMyBusiness/GetMyBusinessHandler.cs#L12) reads the business again to return it, and returns `kyc.not_approved` if the business is absent at that later point.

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
