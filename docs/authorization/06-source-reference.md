# 06 — Source reference

[Handbook home](README.md) · [Lifecycle](02-request-lifecycle.md) · [All usages](05-application-usage.md)

This chapter is the file map and method reference. “Used by” describes current source call paths. Classes that are adjacent to authorization but are not part of the authorization decision are marked accordingly.

## Authorization declarations and evaluator

| File | Why it exists; important members; relationships |
|---|---|
| [`Authorization/AccessAttributes.cs`](../../src/PTS.Application/Authorization/AccessAttributes.cs#L6) | Defines class-only, non-inherited attributes `PublicAccessAttribute`, `DenyAccessAttribute`, `RequirePermissionAttribute(name)`, and `RequirePolicyAttribute(name, resourceIdProperty?)`. `AccessDeclaration(Type)` reflects those attributes, validates mutually exclusive modes, known permissions, nonblank policy names and resource-property shape, and records the public `Guid` property. It does not check policy registration until evaluation. `AccessFor<TRequest>` caches one declaration per request type. Used by `RequestAuthentication` and `AuthorizationService`. |
| [`Authorization/AuthorizationService.cs`](../../src/PTS.Application/Authorization/AuthorizationService.cs#L8) | Central application check. `AuthorizeAsync<TRequest>` rejects a wrong runtime request type, invalid or disabled declaration; allows valid public access; requires complete identity; queries current role names; checks `RoleGrants`; then optionally resolves and evaluates a policy. It catches lookup/evaluation exceptions unless the cancellation token is cancelled, logs the failure, and returns `auth.unavailable`. `Denied()` is a private 403 helper. |
| [`Authorization/Permissions.cs`](../../src/PTS.Application/Authorization/Permissions.cs#L5) | Public nested constant catalogue. `All` reflects string constants once for declaration validation. Does not grant permissions. |
| [`Authorization/RoleGrants.cs`](../../src/PTS.Application/Authorization/RoleGrants.cs#L3) | Explicit static role-to-permission switch. `Allows(role, permission)` uses exact role strings and has a deny-by-default fallback. Called by `AuthorizationService` and by the document handler's branch selection. |
| [`Authorization/IPolicy.cs`](../../src/PTS.Application/Authorization/IPolicy.cs#L3) | Internal `AuthorizationContext(UserId, ResourceId)` plus `IPolicy.Name` and `EvaluateAsync`. Context deliberately carries only the actor and optional resource ID. |
| [`Authorization/IAuthorizationRule.cs`](../../src/PTS.Application/Authorization/IAuthorizationRule.cs#L3) | Internal rule contract `IsSatisfiedAsync(context, ct)`. Implemented by named policy conditions, not ASP.NET handlers. |
| [`Authorization/PolicyRegistration.cs`](../../src/PTS.Application/Authorization/PolicyRegistration.cs#L6) | `PolicyRules.Require<TRule>()` accumulates rules. `ToArray()` snapshots them. `AddPolicy` validates name/nonempty requirements, registers scoped rules, then a scoped `IPolicy` factory. Called from `AddApplication()`. |
| [`Authorization/CompositePolicy.cs`](../../src/PTS.Application/Authorization/CompositePolicy.cs#L3) | Stores the required rules as an array. `Name` returns its name. `EvaluateAsync` evaluates sequentially with short-circuit AND and returns false if no rules exist. |
| [`Authorization/PolicyProvider.cs`](../../src/PTS.Application/Authorization/PolicyProvider.cs#L3) | Builds a dictionary from registered policies and resolves an exact name with `Find`. An unknown name returns null; duplicate names fail dictionary construction. |
| [`Authorization/Policies/Kyc/KycPolicyNames.cs`](../../src/PTS.Application/Authorization/Policies/Kyc/KycPolicyNames.cs#L3) | Central constant `Kyc.Review`; avoids string drift between review commands and registration. |
| [`Authorization/Policies/Kyc/AssignedToApplication.cs`](../../src/PTS.Application/Authorization/Policies/Kyc/AssignedToApplication.cs#L5) | Implements `IAuthorizationRule`. Returns false when no resource ID exists; otherwise delegates actor/application assignment to `IKycReviewReader`. |

## Decorators and dispatch

| File | Important functions and flow |
|---|---|
| [`Behaviours/Common/RequestAuthentication.cs`](../../src/PTS.Application/Abstractions/Behaviours/Common/RequestAuthentication.cs#L7) | Caches whether `TRequest` has `[PublicAccess]`. `IsAuthenticated()` returns true for public requests or when `IAuthenticatedCurrentUser.HasCompleteIdentity` is true. |
| [`Behaviours/Commands/AuthenticationCommandDecorator.cs`](../../src/PTS.Application/Abstractions/Behaviours/Commands/AuthenticationCommandDecorator.cs#L7) | `Handle` calls `RequestAuthentication.IsAuthenticated()`. Passes through when true; otherwise returns `auth.unauthenticated` as an unauthorized result without calling authorization, validation, or the handler. |
| [`Behaviours/Queries/AuthenticationQueryDecorator.cs`](../../src/PTS.Application/Abstractions/Behaviours/Queries/AuthenticationQueryDecorator.cs#L7) | Query equivalent of the command authentication decorator. |
| [`Behaviours/Commands/AuthorizationCommandDecorator.cs`](../../src/PTS.Application/Abstractions/Behaviours/Commands/AuthorizationCommandDecorator.cs#L7) | `Handle` awaits `AuthorizationService.AuthorizeAsync(command, ct)`. Returns its error or calls the inner decorator/handler. |
| [`Behaviours/Queries/AuthorizationQueryDecorator.cs`](../../src/PTS.Application/Abstractions/Behaviours/Queries/AuthorizationQueryDecorator.cs#L7) | Query equivalent of the command authorization decorator. |
| [`Behaviours/Commands/ValidationCommandDecorator.cs`](../../src/PTS.Application/Abstractions/Behaviours/Commands/ValidationCommandDecorator.cs#L7) | Validates only after authentication and authorization pass, then calls the inner handler. |
| [`Behaviours/Queries/ValidationQueryDecorator.cs`](../../src/PTS.Application/Abstractions/Behaviours/Queries/ValidationQueryDecorator.cs#L7) | Query equivalent. |
| [`Common/Messaging/Dispatcher.cs`](../../src/PTS.Application/Common/Messaging/Dispatcher.cs#L7) | `DispatchQuery`/`DispatchCommand` resolves the decorated `IQueryHandler`/`ICommandHandler` from DI and calls `Handle`. Controllers use `IDispatcher`; direct handler construction would bypass wrappers. |
| [`Abstractions/Messaging/IRequest.cs`](../../src/PTS.Application/Abstractions/Messaging/IRequest.cs#L3) | Generic marker `IRequest<TResponse>` used by the dispatch contracts and the declaration-invariant test. |
| [`Abstractions/Messaging/IRequestHandler.cs`](../../src/PTS.Application/Abstractions/Messaging/IRequestHandler.cs#L3), [`ICommandHandler.cs`](../../src/PTS.Application/Abstractions/Messaging/ICommandHandler.cs#L3), [`IQueryHandler.cs`](../../src/PTS.Application/Abstractions/Messaging/IQueryHandler.cs#L3), [`IDispatcher.cs`](../../src/PTS.Application/Abstractions/Messaging/IDispatcher.cs#L5) | Request/handler contracts that the dispatcher resolves and `AddApplication()` decorates. These make the application authorization boundary apply to typed commands and queries. |
| [`DependencyInjection.cs`](../../src/PTS.Application/DependencyInjection.cs#L18) | `AddApplication` scans handlers and validators, registers `IDispatcher`, current-user abstractions, `AuthorizationService`, `PolicyProvider`, named KYC policies, then decorates commands and queries. |
| [`PTS.Infrastructure/DependencyInjection.cs`](../../src/PTS.Infrastructure/DependencyInjection.cs#L15) | `AddInfrastructure` registers EF and concrete identity/KYC persistence implementations, including `IUserRoleRepository`, `IKycReviewReader`, and `IKycReviewWriter`. |
| [`Persistence/AppDbContext.cs`](../../src/PTS.Infrastructure/Persistence/AppDbContext.cs#L7) | Exposes role/user/KYC sets and applies all EF configurations from the Infrastructure assembly. This is how role assignments and KYC reviewer scope reach the persistence layer. |

## Current identity and role data

| File | Why it matters |
|---|---|
| [`Abstractions/Security/ICurrentUser.cs`](../../src/PTS.Application/Abstractions/Security/ICurrentUser.cs#L3) | API-facing user abstraction: authentication flag, nullable ID/email, role claims, and `IsInRole`. |
| [`Abstractions/Security/IAuthenticatedCurrentUser.cs`](../../src/PTS.Application/Abstractions/Security/IAuthenticatedCurrentUser.cs#L3) | Stronger application contract: `HasCompleteIdentity`, required `Id`/`Email`, roles, and `IsInRole`. |
| [`Common/Security/AuthenticatedCurrentUser.cs`](../../src/PTS.Application/Common/Security/AuthenticatedCurrentUser.cs#L5) | Builds an immutable identity only when the principal is authenticated, the ID is present, and email is nonblank. Accessing `Id`/`Email` without completeness throws `InvalidOperationException`. `Roles` and `IsInRole` delegate to `ICurrentUser`; `AuthorizationService` does not use those role claims to grant permission. |
| [`PTS.API/Services/CurrentUser.cs`](../../src/PTS.API/Services/CurrentUser.cs#L7) | Reads `sub`, `email`, and repeated `role` claims from the current `ClaimsPrincipal`. Parses `sub` as a GUID; invalid values become null. |
| [`PTS.Infrastructure/Security/JwtTokenService.cs`](../../src/PTS.Infrastructure/Security/JwtTokenService.cs#L11) | `GenerateAccessToken` emits `sub`, `email`, `jti`, and `role` claims, signs the JWT, and returns token plus expiry. |
| [`Abstractions/Security/IJwtTokenService.cs`](../../src/PTS.Application/Abstractions/Security/IJwtTokenService.cs#L3) | Application-facing token-generation abstraction used by login; the Infrastructure implementation creates the signed JWT. |
| [`Features/Authentication/Commands/Login/LoginCommandHandler.cs`](../../src/PTS.Application/Features/Authentication/Commands/Login/LoginCommandHandler.cs#L19) | Verifies account/password; on success obtains role names through the user entity's role assignments and asks `IJwtTokenService` to issue the token. Invalid email/contact or password returns `invalid_credentials`. |
| [`Features/Authentication/Commands/Register/RegisterCommand.cs`](../../src/PTS.Application/Features/Authentication/Commands/Register/RegisterCommand.cs#L6), [`RegisterCommandHandler.cs`](../../src/PTS.Application/Features/Authentication/Commands/Register/RegisterCommandHandler.cs#L41), [`RegisterCommandValidator.cs`](../../src/PTS.Application/Features/Authentication/Commands/Register/RegisterCommandValidator.cs#L13) | Public registration request, role lookup/user creation/assignment/save, and FluentValidation rules. Public access skips identity authorization, not validation. Registration's accepted role names are validated separately from permission grants. |
| [`Abstractions/Persistence/IUserRoleRepository.cs`](../../src/PTS.Application/Abstractions/Persistence/IUserRoleRepository.cs#L1) | Application port for loading role names by user ID. |
| [`Persistence/Repositories/UserRoleRepository.cs`](../../src/PTS.Infrastructure/Persistence/Repositories/UserRoleRepository.cs#L7) | EF implementation selects `assignment.Role.NameEn` for matching `UserId`. This current database lookup, not the JWT role claim, feeds `AuthorizationService`. |
| [`Persistence/Seedings/Seeders/RoleSeeder.cs`](../../src/PTS.Infrastructure/Persistence/Seedings/Seeders/RoleSeeder.cs#L7) | Seeds available role records, including `SuperAdmin`, `LocalAdmin`, applicant roles, and `Collector`. It does not seed active permission grants. |
| [`Abstractions/Persistence/Kyc/Reviews/IKycReviewReader.cs`](../../src/PTS.Application/Abstractions/Persistence/Kyc/Reviews/IKycReviewReader.cs#L6), [`IKycReviewWriter.cs`](../../src/PTS.Application/Abstractions/Persistence/Kyc/Reviews/IKycReviewWriter.cs#L7) | Application ports for reviewer assignment/file/queue/detail reads and transactional approve/reject writes. Infrastructure implements both and DI connects them to the application rules/handlers. |

### Identity/permission model

These are real persistence/model files but **not** the current runtime permission mapping:

| File | Current role |
|---|---|
| [`Domain/Entities/Identities/Role.cs`](../../src/PTS.Domain/Entities/Identities/Role.cs#L1) | Role identity, bilingual names, users and role-permission navigation. |
| [`Domain/Entities/Identities/UserRole.cs`](../../src/PTS.Domain/Entities/Identities/UserRole.cs#L1) | Join entity associating users to role IDs. |
| [`Infrastructure/Persistence/Configurations/UserRoleConfiguration.cs`](../../src/PTS.Infrastructure/Persistence/Configurations/UserRoleConfiguration.cs#L8) | Composite user/role key and EF relationships. |
| [`Domain/Entities/Identities/Permission.cs`](../../src/PTS.Domain/Entities/Identities/Permission.cs#L3) | Persisted permission name entity. |
| [`Domain/Entities/Identities/RolePermission.cs`](../../src/PTS.Domain/Entities/Identities/RolePermission.cs#L3) | Join entity for role and permission IDs. |
| [`Infrastructure/Persistence/Configurations/PermissionConfiguration.cs`](../../src/PTS.Infrastructure/Persistence/Configurations/PermissionConfiguration.cs#L7) | Unique, required permission name configuration. |
| [`Infrastructure/Persistence/Configurations/RolePermissionConfiguration.cs`](../../src/PTS.Infrastructure/Persistence/Configurations/RolePermissionConfiguration.cs#L7) | Composite key and relationships for the join entity. |
| [`Infrastructure/Persistence/Configurations/RoleConfiguration.cs`](../../src/PTS.Infrastructure/Persistence/Configurations/RoleConfiguration.cs#L8) | Unique bilingual role names. |

## HTTP host and controllers

| File | Authorization contribution |
|---|---|
| [`PTS.API/Program.cs`](../../src/PTS.API/Program.cs#L32) | Adds JWT bearer authentication; validates issuer, audience, key, lifetime; maps `role` and `sub`; calls `AddAuthorization`, `UseAuthentication`, and `UseAuthorization`; registers API current user. |
| [`Controllers/AuthController.cs`](../../src/PTS.API/Controllers/AuthController.cs#L11) | `[AllowAnonymous]`; dispatches public Login and Register commands. |
| [`Controllers/KycController.cs`](../../src/PTS.API/Controllers/KycController.cs#L19) | `[Authorize]`; routes KYC applicant operations, file open, approved business, and location reads through `IDispatcher`. |
| [`Controllers/KycReviewController.cs`](../../src/PTS.API/Controllers/KycReviewController.cs#L11) | `[Authorize]`; dispatches review commands and queue/detail queries. |
| [`Controllers/ApiControllerBase.cs`](../../src/PTS.API/Controllers/ApiControllerBase.cs#L11) | Maps successful `Result` values to 200/204/201 and errors by `ErrorType` to 400/401/403/404/409/500. |

The other API controllers dispatch to the same application pipeline; current source does not mark them with `[Authorize]`, so application decorators are still the relevant command/query gate.

## KYC feature resource checks

| File | Responsibility and authorization connection |
|---|---|
| [`Features/Kyc/Queries/GetMyBusiness/GetMyBusinessQuery.cs`](../../src/PTS.Application/Features/Kyc/Queries/GetMyBusiness/GetMyBusinessQuery.cs#L10) | Declares `business.operate` and `Kyc.ApprovedOwner`. The `ApprovedOwner` rule asks `IApprovedBusinessReader` for the actor's business. The handler reads and returns it or returns `kyc.not_approved`. |
| [`Features/Kyc/Queries/OpenKycDocument/OpenKycDocumentQueryHandler.cs`](../../src/PTS.Application/Features/Kyc/Queries/OpenKycDocument/OpenKycDocumentQueryHandler.cs#L18) | `Handle` selects owner-scoped or reviewer-scoped file-key lookup according to database roles, opens a private stream if found, otherwise returns not found. |
| [`Authorization/Policies/Kyc/AssignedToApplication.cs`](../../src/PTS.Application/Authorization/Policies/Kyc/AssignedToApplication.cs#L5) | Policy rule for review command resource assignment. |
| [`Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs`](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L10) | Private `EligibleCase` carries the personal application, business application, and case ID. `AssignedCases` derives case scope from reviewer municipality; `EligibleCases` adds pending status; `IsAssignedToApplicationAsync` supports policy checks; queue/detail/file-key methods enforce scope. |
| [`Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs`](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs#L11) | `ApproveAsync` and `RejectAsync` funnel to `DecideAsync`. The latter locks rows, verifies assignment/version/status, performs domain transition, writes history, and commits atomically. |
| [`Features/Kyc/Queries/GetReviewQueue/GetReviewQueueHandler.cs`](../../src/PTS.Application/Features/Kyc/Queries/GetReviewQueue/GetReviewQueueHandler.cs#L9) | Sends current actor ID to the scoped reader; declaration itself is `kyc.approve`. |
| [`Features/Kyc/Queries/GetApplicantReview/GetApplicantReviewHandler.cs`](../../src/PTS.Application/Features/Kyc/Queries/GetApplicantReview/GetApplicantReviewHandler.cs#L9) | Sends current actor and requested applicant ID to scoped reader; null becomes `kyc.review_not_found`. |
| [`Abstractions/Persistence/Kyc/Reviews/IKycReviewReader.cs`](../../src/PTS.Application/Abstractions/Persistence/Kyc/Reviews/IKycReviewReader.cs#L6), [`IKycReviewWriter.cs`](../../src/PTS.Application/Abstractions/Persistence/Kyc/Reviews/IKycReviewWriter.cs#L7) | Application ports for reviewer assignment/file/queue/detail reads and transactional approve/reject writes. Infrastructure implements both and DI connects them to the application rules/handlers. |
| [`Abstractions/Persistence/IKycDraftRepository.cs`](../../src/PTS.Application/Abstractions/Persistence/IKycDraftRepository.cs#L1), [`Persistence/Repositories/KycDraftRepository.cs`](../../src/PTS.Infrastructure/Persistence/Repositories/KycDraftRepository.cs#L8) | Owner-scoped KYC draft/document access port and implementation. They are feature authorization boundaries after the broad `kyc.apply` grant. |
| [`Persistence/Repositories/ApprovedBusinessReader.cs`](../../src/PTS.Infrastructure/Persistence/Repositories/ApprovedBusinessReader.cs#L1) | Infrastructure implementation used by the `Kyc.ApprovedOwner` rule and business query handler. |
| [`Features/Kyc/Policies/KycApplicantRequirements.cs`](../../src/PTS.Application/Features/Kyc/Policies/KycApplicantRequirements.cs#L5) | Adjacent role-to-business-kind mapping. It is not an `IAuthorizationRule`; called by persistence repositories. |
| [`Features/Kyc/BusinessKycRequirements.cs`](../../src/PTS.Application/Features/Kyc/Policies/BusinessKycRequirements.cs#L5) | Adjacent business document slot/completeness validation; not an authorization policy. |
| [`Domain/Entities/Kyc/KycDocument.cs`](../../src/PTS.Domain/Entities/Kyc/KycDocument.cs#L3) | Records personal application and optional business application IDs for each document, plus slot and file reference. |
| [`Infrastructure/Persistence/Configurations/KycDocumentConfiguration.cs`](../../src/PTS.Infrastructure/Persistence/Configurations/KycDocumentConfiguration.cs#L7) | Configures both parent relationships and document-type constraints. Current reviewer lookup scopes by the shared personal application ID; revisit the additional business ID if future features allow multiple business applications in one case. |

## Function-by-function execution notes

### `AuthorizationService.AuthorizeAsync<TRequest>`

1. Reads `AccessFor<TRequest>.Declaration`.
2. Denies if the object is null/wrong runtime type, declaration invalid, or explicitly disabled.
3. Allows a valid `PublicAccess` declaration without role lookup.
4. Requires complete actor identity; otherwise returns 401.
5. Loads current role names for `actor.Id`.
6. Requires at least one role for which `RoleGrants.Allows(role, permission)` is true.
7. If there is no policy, returns no error.
8. Otherwise resolves `Policy.Name`; missing policy denies.
9. Reads the validated Guid resource property. Empty Guid denies; omitted property yields null.
10. Evaluates with `AuthorizationContext(actor.Id, resourceId)`. True means allow; false means 403.
11. Any non-cancellation exception is logged and becomes `auth.unavailable`; a requested cancellation is not swallowed.

The public method is at [AuthorizationService.cs:15](../../src/PTS.Application/Authorization/AuthorizationService.cs#L15).

### `AccessDeclaration(Type)`

Reads only non-inherited class attributes. Public or disabled modes are valid only when exactly one is present and neither permission nor policy is also present. Otherwise it requires a permission in `Permissions.All`, a nonblank policy name if present, and a valid public Guid resource property if named. If any validation fails, `IsValid` remains false and the service denies. See [AccessAttributes.cs:25](../../src/PTS.Application/Authorization/AccessAttributes.cs#L25).

### `RoleGrants.Allows`

Evaluates a role string using a switch expression. A case returns true only for the permission constants explicitly listed in that role's pattern; there is no role inheritance or wildcard. Unknown roles/permissions return false. See [RoleGrants.cs:5](../../src/PTS.Application/Authorization/RoleGrants.cs#L5).

### `PolicyRules.Require` / `AddPolicy`

`Require<TRule>()` appends a rule type and returns the same builder, enabling fluent calls. `AddPolicy` validates inputs, registers required rules scoped, and registers an `IPolicy` factory. Empty policies throw at registration time, not during a request. See [PolicyRegistration.cs:10](../../src/PTS.Application/Authorization/PolicyRegistration.cs#L10) and [line 21](../../src/PTS.Application/Authorization/PolicyRegistration.cs#L21).

### `PolicyProvider.Find` / `CompositePolicy.EvaluateAsync`

Provider construction indexes registered policy objects by exact name. `Find` returns one match or null. Composite evaluation is sequential AND with short-circuit: the first false rule ends evaluation; all true rules pass. Empty composites return false defensively. See [PolicyProvider.cs:3](../../src/PTS.Application/Authorization/PolicyProvider.cs#L3) and [CompositePolicy.cs:9](../../src/PTS.Application/Authorization/CompositePolicy.cs#L9).

### `AssignedToApplication.IsSatisfiedAsync`

Requires `context.ResourceId` to contain a Guid; otherwise returns false without calling persistence. If present, passes the actor and application IDs to `IKycReviewReader.IsAssignedToApplicationAsync`. The infrastructure reader requires a submitted case whose review municipality matches the actor's Local Admin assignment. See [the rule](../../src/PTS.Application/Authorization/Policies/Kyc/AssignedToApplication.cs#L7) and [reader method](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L40).

### `KycReviewReader`

- `AssignedCases(reviewerId)` joins Local Admin assignment → case → personal KYC and requires a submitted case with business section.
- `EligibleCases(reviewerId)` adds “personal pending OR business pending.”
- `IsAssignedToApplicationAsync` checks that the application ID is either personal or business in the caller's assigned cases.
- `GetQueueAsync` returns actionable section summaries ordered by ready timestamp and then user ID.
- `GetApplicantAsync` filters by assigned case and applicant ID; returns null outside scope.
- `GetReviewDocumentKeyAsync` joins by the personal application ID shared by personal and business documents for the assigned case; see [the usage walkthrough](05-application-usage.md#business-document-access).

Details: [KycReviewReader.cs](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L19).

### `KycReviewWriter`

- `ApproveAsync` passes an Approved decision to `DecideAsync`.
- `RejectAsync` trims the reason and passes a Rejected decision.
- `DecideAsync` starts a transaction, locks the personal application and reviewer-assignment row, loads the case/business, checks assignment and expected version, then checks the specific personal/business transition. It can activate a waiting business after personal approval, create one approved-business record on business approval, or reassess a transferred personal approval. It appends review history and commits only after `SaveChangesAsync`.
- Assignment/state/version failures do not perform a decision; expected-version/state failures return `kyc.review_changed`.

Details: [KycReviewWriter.cs](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs#L13).

## Related documentation

The KYC guide describes the business reason for applicant/reviewer roles and the intended workflow: [KYC overview](../kyc/README.md), [implementation guide](../kyc/implementation.md), [lifecycle](../kyc/application-lifecycle.md), and [acceptance scenarios](../kyc/acceptance-scenarios.md). Where that prose describes behavior not reflected by the source paths above, treat it as design intent and check the implementation before copying the claim.
