# Authorization system handbook

This handbook teaches the authorization system from the request boundary inward. It describes the checked-out source, not a planned target architecture. The worktree contains uncommitted changes; code links below refer to the current files.

## Reading path

| Chapter | What you will learn |
|---|---|
| [01 — Architecture](01-architecture.md) | Components, responsibilities, and how they connect |
| [02 — Request lifecycle](02-request-lifecycle.md) | How a request moves through JWT authentication, application decorators, authorization, and the handler |
| [03 — Permissions and roles](03-permissions.md) | Permission names, role grants, identity lookup, and every permission declaration |
| [04 — Policies and resource scope](04-policies.md) | Named policies, rules, resource IDs, composition, and KYC review checks |
| [05 — Application usage](05-application-usage.md) | Every existing access declaration and its feature-level success/failure behavior |
| [06 — Source reference](06-source-reference.md) | File-by-file and function-by-function guide to the implementation |
| [07 — Cookbook](07-cookbook.md) | Supported recipes for future features, with clearly marked hypothetical code |
| [08 — Tests and troubleshooting](08-testing-and-troubleshooting.md) | What the tests prove, how to add cases, and how to diagnose failures |

## How to use this handbook

1. Start with [the architecture diagram](01-architecture.md#system-map).
2. Follow [the request lifecycle](02-request-lifecycle.md#end-to-end-flow) for the execution order.
3. Use [the complete usage inventory](05-application-usage.md) to find an existing example.
4. Open [the source reference](06-source-reference.md) while navigating the code. Each listed file links to its current implementation.
5. Use [the cookbook](07-cookbook.md) only after learning which checks the current implementation actually performs.

Source links use paths relative to this chapter and include source line anchors. Treat the application and test code as authoritative when it differs from design notes.

## Important distinctions

- **Authentication** establishes an actor identity from a validated JWT. It does not by itself grant a permission.
- **Permission authorization** checks the actor's current database role names against the explicit, in-code `RoleGrants` mapping.
- **Policy authorization** adds named rule checks, normally for a particular resource. A policy declaration in this application also requires a permission.
- **Feature-level checks** such as ownership, editable status, assigned municipality, and review version remain necessary after a permission or policy passes.
- ASP.NET Core `[Authorize]` protects selected controllers at the HTTP boundary. The application decorators protect dispatched commands and queries. These are separate layers.

The KYC notes are useful context: [KYC overview](../kyc/README.md), [KYC implementation guide](../kyc/implementation.md), [KYC lifecycle](../kyc/application-lifecycle.md), and [acceptance scenarios](../kyc/acceptance-scenarios.md). Some KYC plans call `KycApplicantRequirements` a policy; current source uses it to map roles to a business kind, not as an `IAuthorizationRule`. See [the verified policy details](04-policies.md#named-policies-in-this-application).

## Current-source boundaries

The current implementation does **not** contain a `PolicyCondition` abstraction or a custom ASP.NET Core `IAuthorizationHandler`. Policy conjunction is implemented by `CompositePolicy` and `PolicyRules.Require<T>()`. The cookbook explains how to add an ASP.NET Core handler as a separate HTTP authorization mechanism; it is not part of the existing dispatcher pipeline.

The domain model includes `Permission` and `RolePermission` entities, but the live application permission decision uses `RoleGrants`, not those tables. Do not treat stored role-permission rows as effective grants without changing and testing the authorization service.
