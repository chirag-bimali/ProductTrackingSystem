# 01 — Architecture

[Handbook home](README.md) · [Request lifecycle](02-request-lifecycle.md) · [Permission model](03-permissions.md) · [Policies](04-policies.md)

## System map

The application has two independent gates. The ASP.NET gate authenticates requests and protects controllers marked `[Authorize]`. The application gate runs when a controller dispatches a command or query and checks its access declaration.

```mermaid
flowchart TD
    Browser["HTTP client"] --> Jwt["JWT bearer middleware"]
    Jwt --> Principal["Authenticated or anonymous ClaimsPrincipal"]
    Principal --> AspGate{"Endpoint requires authentication?"}
    AspGate -->|Yes, principal valid| Controller["MVC controller"]
    AspGate -->|No or AllowAnonymous| Controller
    AspGate -->|Yes, principal absent or invalid| Http401["HTTP 401"]
    Controller --> Dispatcher["IDispatcher"]
    Dispatcher --> Decorator["Decorated command or query handler"]
    Decorator --> Authn["Authentication decorator"]
    Authn --> Authz["Authorization decorator"]
    Authn -->|Incomplete identity| App401["Unauthorized Result"]
    Authz --> Declare{"AccessDeclaration valid?"}
    Declare -->|No or DenyAccess| Deny["Forbidden Result"]
    Declare -->|PublicAccess| Validate["Validation decorator"]
    Declare -->|Permission| RoleLookup["IUserRoleRepository"]
    RoleLookup --> Grant{"RoleGrants allows permission?"}
    Grant -->|No| Deny
    Grant -->|Yes, no policy| Validate
    Grant -->|Yes, named policy| Policy["PolicyProvider and policy rules"]
    Policy -->|Rule false or policy absent| Deny
    Policy -->|All rules true| Validate
    Validate --> Handler["Feature handler"]
    Handler -->|Feature checks pass| Success["Success Result"]
    Handler -->|Feature check fails| FeatureError["Feature error Result"]
    Success --> Api["Controller maps Result to HTTP"]
    Deny --> Api
    App401 --> Api
    FeatureError --> Api
```

The map is implemented by [ASP.NET setup](../../src/PTS.API/Program.cs#L32), [application registration](../../src/PTS.Application/DependencyInjection.cs#L18), [the dispatcher](../../src/PTS.Application/Common/Messaging/Dispatcher.cs#L7), and [the authorization service](../../src/PTS.Application/Authorization/AuthorizationService.cs#L15).

## Component relationships

```mermaid
classDiagram
    class Controller {
        +dispatch command or query
    }
    class Dispatcher {
        +DispatchCommand()
        +DispatchQuery()
    }
    class AuthenticationDecorator {
        +Handle()
    }
    class AuthorizationDecorator {
        +Handle()
    }
    class AuthorizationService {
        +AuthorizeAsync()
    }
    class AccessDeclaration {
        +IsPublic
        +IsDisabled
        +Permission
        +Policy
        +ResourceId
    }
    class IUserRoleRepository {
        +GetRoleNamesAsync()
    }
    class RoleGrants {
        +Allows()
    }
    class PolicyProvider {
        +Find()
    }
    class IPolicy {
        +EvaluateAsync()
    }
    class IAuthorizationRule {
        +IsSatisfiedAsync()
    }
    class FeatureHandler {
        +Handle()
    }
    Controller --> Dispatcher : dispatches
    Dispatcher --> AuthenticationDecorator : resolves decorated handler
    AuthenticationDecorator --> AuthorizationDecorator : wraps
    AuthorizationDecorator --> AuthorizationService : calls
    AuthorizationService --> AccessDeclaration : reads
    AuthorizationService --> IUserRoleRepository : reads current roles
    AuthorizationService --> RoleGrants : checks permission
    AuthorizationService --> PolicyProvider : resolves optional policy
    PolicyProvider --> IPolicy : finds by name
    IPolicy --> IAuthorizationRule : evaluates required rules
    AuthorizationDecorator --> FeatureHandler : continues after allow
```

The diagram omits validation decorators for readability. In the actual registration order, the final command/query wrapper is authentication → authorization → validation → feature handler; an earlier rejection prevents later wrappers from running. See [the registration and order explanation](02-request-lifecycle.md#decorator-order).

## Two layers, different questions

| Layer | Question answered | Source mechanism | Typical failure |
|---|---|---|---|
| ASP.NET authentication | Is this request backed by a valid bearer token? | JWT bearer configured in `Program.cs`; `UseAuthentication()` | HTTP 401 before controller action |
| ASP.NET authorization | Is this authenticated principal allowed to enter this controller? | `[Authorize]` on KYC controllers; default authenticated-user policy | HTTP 401/403 before dispatch |
| Application authentication | Does the current principal have a usable GUID subject and nonblank email? | `AuthenticatedCurrentUser` and authentication decorators | `auth.unauthenticated`, mapped to HTTP 401 |
| Application permission | Does one of the actor's current role names grant this request's permission? | `AuthorizationService`, `IUserRoleRepository`, `RoleGrants` | `auth.forbidden`, mapped to HTTP 403 |
| Application policy | Do the registered named rule(s) hold for this actor/resource? | `PolicyProvider`, `CompositePolicy`, `IAuthorizationRule` | `auth.forbidden`, mapped to HTTP 403 |
| Feature/resource checks | Is this actor the owner or assigned reviewer, and is the state still valid? | Feature handler and persistence code | Feature-specific 403/404/409 or validation error |

An authenticated HTTP request can still be denied by the application layer. Conversely, `[PublicAccess]` on a command or query does not cancel an enclosing MVC `[Authorize]`; use `[AllowAnonymous]` on the HTTP route too when that route must allow anonymous callers.

## Reading the permission path

```mermaid
flowchart LR
    Request["Request type attribute"] --> Permission["Permission name"]
    Permission --> Known{"In Permissions.All?"}
    Known -->|No| Closed["Invalid declaration; deny"]
    Known -->|Yes| CurrentRoles["Read UserRole assignments"]
    CurrentRoles --> Roles{"Any role has explicit grant?"}
    Roles -->|No| Closed
    Roles -->|Yes| OptionalPolicy{"RequirePolicy present?"}
    OptionalPolicy -->|No| Allow["Continue to feature handler"]
    OptionalPolicy -->|Yes| RuleSet["Evaluate rules; stop at first false"]
    RuleSet -->|Any false| Closed
    RuleSet -->|All true| Allow
```

The `Permissions.All` check validates that a declared permission exists. It does not grant it. `RoleGrants` makes the role-to-permission decision. Permission names and role grants are documented in [03 — Permissions and roles](03-permissions.md).

## What belongs where?

- Put a feature-wide capability on the command/query type with `[RequirePermission(...)]`.
- Put actor/resource facts in a named policy rule when they are part of access eligibility.
- Keep mutable state, ownership, assignment, and concurrency checks in the feature/persistence operation as well. A policy check is an early gate, not a transactional lock.
- Put HTTP-only authentication requirements on controllers/actions with ASP.NET Core attributes. Do not assume those attributes run when a command is invoked directly through the application dispatcher.
- Do not use a controller-only check as the sole protection for a dispatched request.
