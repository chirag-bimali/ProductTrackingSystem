# 02 — Request lifecycle

[Handbook home](README.md) · [Architecture](01-architecture.md) · [Policies](04-policies.md) · [KYC examples](05-application-usage.md#kyc-review-and-resource-scoping)

## End-to-end flow

This sequence follows a protected KYC approval from HTTP request to decision. The controller has ASP.NET `[Authorize]`; the command also declares an application permission and a resource policy.

```mermaid
sequenceDiagram
    actor Client
    participant Jwt as JWT middleware
    participant MVC as KycReviewController
    participant D as Dispatcher
    participant A as Authentication decorator
    participant Z as Authorization decorator
    participant S as AuthorizationService
    participant R as UserRoleRepository
    participant P as PolicyProvider
    participant Q as KycReviewReader
    participant H as ApproveKycHandler
    participant W as KycReviewWriter

    Client->>Jwt: POST approve with bearer token
    alt Token invalid or absent
        Jwt-->>Client: HTTP 401 before controller
    else Token accepted
        Jwt->>MVC: authenticated ClaimsPrincipal
        MVC->>D: DispatchCommand(ApproveKycCommand)
        D->>A: resolve decorated handler
        A->>A: require complete actor identity
        alt Missing subject GUID or email
            A-->>MVC: Unauthorized Result
        else Complete identity
            A->>Z: continue
            Z->>S: AuthorizeAsync(command)
            S->>R: GetRoleNamesAsync(actorId)
            R-->>S: current database role names
            S->>S: RoleGrants.Allows(role, kyc.approve)
            alt No matching permission grant
                S-->>MVC: Forbidden Result
            else Permission granted
                S->>P: Find(Kyc.Review)
                P-->>S: CompositePolicy
                S->>Q: IsAssignedToApplicationAsync(actorId, applicationId)
                Q-->>S: assigned to this municipality?
                alt Policy missing, no assignment, or empty resource ID
                    S-->>MVC: Forbidden Result
                else Assigned
                    S-->>Z: allow
                    Z->>H: Handle(command)
                    H->>W: ApproveAsync(actorId, command)
                    W->>W: lock, recheck assignment and version/status
                    alt State changed or reviewer no longer assigned
                        W-->>MVC: Conflict or not-found Result
                    else Decision is valid
                        W-->>MVC: success Result
                    end
                end
            end
        end
    end
    MVC-->>Client: map Result to HTTP status
```

Source checkpoints: the host middleware is in [Program.cs](../../src/PTS.API/Program.cs#L32); the review route is in [KycReviewController.cs](../../src/PTS.API/Controllers/KycReviewController.cs#L11); the command declaration is in [ApproveKycCommand.cs](../../src/PTS.Application/Features/Kyc/Commands/ApproveKyc/ApproveKycCommand.cs#L7); and the transactional second check is in [KycReviewWriter.cs](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs#L43).

## Decorator order

`AddApplication()` decorates command handlers in this order:

1. `ValidationCommandDecorator` around the original handler.
2. `AuthorizationCommandDecorator` around that pair.
3. `AuthenticationCommandDecorator` around the resulting pair.

Queries use the equivalent three query decorators. Scrutor's successive decoration means the last decorator is outermost. So the observable order is:

```text
Authentication -> Authorization -> Validation -> Feature handler
```

This matters for outcomes: an unauthenticated non-public request gets an authentication error before permission checks or validation. A valid user with `[DenyAccess]`, an unknown permission, or a failed policy is rejected before validation/handler execution. A public request skips the application identity requirement, then its declaration is checked by `AuthorizationService`.

The registration is in [DependencyInjection.cs](../../src/PTS.Application/DependencyInjection.cs#L59). Each command wrapper's `Handle` method short-circuits on its error; see [AuthenticationCommandDecorator.cs](../../src/PTS.Application/Abstractions/Behaviours/Commands/AuthenticationCommandDecorator.cs#L13), [AuthorizationCommandDecorator.cs](../../src/PTS.Application/Abstractions/Behaviours/Commands/AuthorizationCommandDecorator.cs#L13), and [ValidationCommandDecorator.cs](../../src/PTS.Application/Abstractions/Behaviours/Commands/ValidationCommandDecorator.cs#L13). Query equivalents are listed in [the source reference](06-source-reference.md#decorators-and-dispatch).

## Declaration decision order

`AccessDeclaration` reads attributes from the **request type**, not the handler or controller. The static generic `AccessFor<TRequest>` caches this declaration per compile-time request type.

```mermaid
flowchart TD
    Start["Authorize request"] --> Exact{"Runtime type exactly TRequest?"}
    Exact -->|No| Forbidden["403 forbidden"]
    Exact -->|Yes| Valid{"Declaration valid?"}
    Valid -->|No| Forbidden
    Valid -->|Yes| Disabled{"DenyAccess?"}
    Disabled -->|Yes| Forbidden
    Disabled -->|No| Public{"PublicAccess?"}
    Public -->|Yes| Pass["Allow without role/policy lookup"]
    Public -->|No| Identity{"Complete identity?"}
    Identity -->|No| Unauthorized["401 unauthorized"]
    Identity -->|Yes| Permission{"Permission grant passes?"}
    Permission -->|No| Forbidden
    Permission -->|Yes| HasPolicy{"Named policy present?"}
    HasPolicy -->|No| Pass
    HasPolicy -->|Yes| Policy{"Policy resolves and all rules pass?"}
    Policy -->|No| Forbidden
    Policy -->|Yes| Pass
```

`PublicAccess` and `DenyAccess` are mutually exclusive single modes; neither can be combined with a permission or policy. A protected request must have a permission in `Permissions.All`. A policy may be added to that protected declaration, but cannot stand alone.

## Identity and role lookup are not the same thing

1. `JwtTokenService` issues `sub`, `email`, and `role` claims.
2. `CurrentUser` reads those claims from `HttpContext.User`.
3. `AuthenticatedCurrentUser` considers the identity complete only if the principal is authenticated, `sub` parses as a GUID, and email is not blank.
4. [`AuthorizationService`](../../src/PTS.Application/Authorization/AuthorizationService.cs#L15) uses the actor ID to query [`IUserRoleRepository`](../../src/PTS.Application/Abstractions/Persistence/IUserRoleRepository.cs#L5) on each authorization check. It evaluates those database roles through [`RoleGrants`](../../src/PTS.Application/Authorization/RoleGrants.cs#L3); it does not use `IAuthenticatedCurrentUser.Roles` or `IsInRole`.
5. KYC handlers and repositories can perform additional actor/resource checks after the declarative check.

Consequently, a `role` claim alone is not enough to grant an application permission. The API integration test deliberately shows that a signed `LocalAdmin` claim is denied when the current database role assignment does not grant the command in the relevant context: [ApproveKycPostgresTests.cs](../../tests/PTS.API.Tests/ApproveKycPostgresTests.cs#L31).

## Success and failure mapping

`ApiControllerBase` translates an application `Result` into HTTP status codes:

| Condition | Application result | HTTP mapping |
|---|---|---|
| Invalid/missing JWT on an `[Authorize]` controller | ASP.NET challenge | 401 |
| Missing complete identity in application decorator/service | `Unauthorized` | 401 |
| Missing/invalid declaration, role grant, policy, or rule | `Forbidden` | 403 |
| Scoped file/review resource not found | `NotFound` | 404 |
| Version/status conflict in review writer | `Conflict` | 409 |
| Role/policy lookup throws (except cancellation) | `auth.unavailable` failure | 500 |
| Handler succeeds | Success result | 200 or 204 depending on controller action |

The ASP.NET controller gate may reject before the application pipeline. The status mapping is implemented in [ApiControllerBase.cs](../../src/PTS.API/Controllers/ApiControllerBase.cs#L11).
