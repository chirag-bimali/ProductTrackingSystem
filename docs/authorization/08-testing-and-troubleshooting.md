# 08 — Tests and troubleshooting

[Handbook home](README.md) · [Cookbook](07-cookbook.md) · [Usage inventory](05-application-usage.md)

## What the tests establish

| Test file | Evidence |
|---|---|
| [`AuthorizationServiceTests.cs`](../../tests/PTS.Application.Tests/Authorization/AuthorizationServiceTests.cs#L12) | Explicit public access, contradictory/undeclared/disabled requests, role grants, unknown permissions, policy pass/fail, invalid resource IDs, and `auth.unavailable`. |
| [`PolicyRegistrationTests.cs`](../../tests/PTS.Application.Tests/Authorization/PolicyRegistrationTests.cs#L13) | Policy composition evaluates AND and short-circuits after the first failing rule; registration rejects a policy with zero rules. |
| [`RequestAccessDeclarationTests.cs`](../../tests/PTS.Application.Tests/Authorization/RequestAccessDeclarationTests.cs#L8) | Every concrete Application request type implementing `IRequest<>` must have a valid access declaration. |
| [`ApproveKycPostgresTests.cs`](../../tests/PTS.API.Tests/ApproveKycPostgresTests.cs#L29) | Actual API outcomes: anonymous 401, unauthorized role or municipality 403, allowed reviewer 204, stale version 409, assignment recheck, and one winner under concurrent decisions. Requires PostgreSQL test configuration. |
| [`KycDraftIdentityTests.cs`](../../tests/PTS.API.Tests/KycDraftIdentityTests.cs#L22) | Incomplete identities return 401; a valid Farmer can save; Collector is denied; anonymous login reaches validation. |
| [`OnboardingIntegrityTests.cs`](../../tests/PTS.API.Tests/OnboardingIntegrityTests.cs#L1) and [`OwnerOnboardingTests.cs`](../../tests/PTS.API.Tests/OwnerOnboardingTests.cs#L1) | End-to-end KYC ownership, applicant role, review, and feature-specific invariants. Read alongside the focused authorization tests. |

## Run focused tests

From the repository root, run the focused application tests:

```powershell
dotnet test tests/PTS.Application.Tests/PTS.Application.Tests.csproj --filter "FullyQualifiedName~Authorization"
```

To include the request declaration invariant and nearby KYC access tests:

```powershell
dotnet test tests/PTS.Application.Tests/PTS.Application.Tests.csproj --filter "FullyQualifiedName~Authorization|FullyQualifiedName~RequestAccessDeclaration"
```

The API Postgres tests require `PTS_AUTH_TEST_POSTGRES`. Their fixture creates a uniquely named disposable database and explicitly avoids migrating or deleting the server/database provided by the caller; still use a dedicated local test server with permissions appropriate for disposable test databases.

## Failure diagnosis by layer

| Symptom | Likely source | What to inspect |
|---|---|---|
| 401 before action | JWT missing/invalid or controller `[Authorize]` rejected it | `Program.cs` token validation and controller attributes |
| 401 from application route | Principal missing valid GUID `sub`, email, or authenticated state | `CurrentUser`, `AuthenticatedCurrentUser`, `RequestAuthentication` |
| 403 for a logged-in user | Invalid access declaration, `[DenyAccess]`, permission absent, role not in `RoleGrants`, policy missing, or rule false | Request type attribute, `Permissions.All`, current DB role assignments, `RoleGrants`, `AddPolicy` name, rule/repository |
| 500 with `auth.unavailable` | Role lookup or policy evaluation threw | Application logs include `"Authorization lookup failed for {Request}"`; check DB and rule dependencies |
| 404 for a KYC document/review | Scoped lookup intentionally returned no matching resource | Owner or current municipality scope; review file lookup parent join |
| 409 on approve/reject | Expected version or state changed | Refresh the review; writer protects against stale decisions |
| Handler appears to run without expected auth | A direct handler call bypassed DI decoration, or route does not dispatch the expected request | Verify call goes through `IDispatcher` and decorated handler registrations |
| Permission constant is valid but all roles denied | Permission was added to `Permissions`, not to `RoleGrants` | Add a deliberate least-privilege role grant and test it |
| New policy always denies | Policy not registered, attribute and registration names differ, no resource property, `Guid.Empty`, or a required rule returns false | Compare exact ordinal names, inspect `AccessDeclaration`, trace each rule |
| Anonymous endpoint fails despite `[PublicAccess]` | MVC controller/action still has `[Authorize]` | Use `[AllowAnonymous]` on the HTTP endpoint as well |

## Common mistakes

1. **Treating a JWT role claim as the permission source.** Current permission authorization reads role names from `IUserRoleRepository`; the claim is not enough.
2. **Adding a permission constant but no grant.** `Permissions.All` only accepts the name; `RoleGrants` decides which roles may use it.
3. **Adding `[RequirePolicy]` without a permission.** Current `AccessDeclaration` requires a known permission for every protected request.
4. **Assuming policy rules compose with OR.** Current `CompositePolicy` is sequential AND.
5. **Assuming an application policy is an ASP.NET policy.** They are separate interfaces and registration systems.
6. **Trusting a caller-supplied resource ID.** The policy uses it only to identify the resource; the rule must verify the actor-resource relationship.
7. **Relying only on preflight authorization for a write.** Recheck mutable authority/state/version inside the transaction.
8. **Using `[PublicAccess]` on an action under `[Authorize]` without `[AllowAnonymous]`.** The ASP.NET middleware runs before the dispatcher.
9. **Calling a handler directly in production code.** That bypasses the authentication/authorization decorators registered around handler interfaces.
10. **Treating `KycApplicantRequirements` as an authorization rule.** It selects a business kind from roles; it does not implement `IAuthorizationRule`.
11. **Assuming KYC reviewer file lookup scopes by the business application ID.** Current documents share the case's personal application ID, which is how the reviewer lookup scopes them. If future features introduce multiple business applications per case, include the correct business ID in that scope too; see [the current behavior](05-application-usage.md#business-document-access).
12. **Confusing allowed registration roles with granted roles.** Registration validation accepts `SystemAdmin`, but the seeder creates `SuperAdmin` and `RoleGrants` grants no permissions to `SystemAdmin`. See [the role and permission details](03-permissions.md#current-role-to-permission-grants).

## Quick decision tree

```mermaid
flowchart TD
    Start["What is the request?"] --> Anonymous{"Must anonymous callers use it?"}
    Anonymous -->|Yes| Public["Use PublicAccess; ensure HTTP route is AllowAnonymous"]
    Anonymous -->|No| Disabled{"Must it be unavailable to everyone?"}
    Disabled -->|Yes| Deny["Use DenyAccess and keep a denial test"]
    Disabled -->|No| Permission{"Does an existing permission fit?"}
    Permission -->|No| Add["Add Permissions constant and explicit RoleGrants"]
    Permission -->|Yes| Declare["RequirePermission on request type"]
    Add --> Declare
    Declare --> Resource{"Does access depend on one resource/actor relationship?"}
    Resource -->|Yes| Policy["Add RequirePolicy plus registered rule"]
    Resource -->|No| Feature["Keep feature-specific ownership/state checks"]
    Policy --> Feature
    Feature --> Test["Test allow, deny, invalid identity, and resource race"]
```

## Limits of this handbook

This handbook explains current source and identifies behavior differences from KYC plans. It does not modify application code, implement a missing ASP.NET handler, migrate permission grants to the database, or resolve the reviewer/business-document lookup limitation. The cookbook labels architectural extensions separately so future implementation does not mistake a proposal for shipped behavior.
