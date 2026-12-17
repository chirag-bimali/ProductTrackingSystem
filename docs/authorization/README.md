# Authorization system handbook

This handbook follows authorization from the HTTP request to the database. It describes the [existing owner portal](../kyc/implementation.md). For the planned Business Account and staff workflows, see [KYC V1](../kyc/README.md) and [ADR-0012](../adr/0012-scope-staff-roles-to-business-and-location.md).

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

`KycApplicantRequirements` [selects the applicant path](05-application-usage.md#role-to-business-mapping-is-adjacent-not-a-policy) from current assignments. The two [named KYC policies](04-policies.md#named-policies-in-this-application) check reviewer assignment and approved business ownership.

## Current-source boundaries

The dispatcher uses [`PolicyCondition` and `CompositePolicy`](04-policies.md#combining-conditions) to combine rules. The [ASP.NET Core handler recipe](07-cookbook.md#recipe-add-an-aspnet-core-authorization-handler) describes a possible extension at the HTTP boundary.

The domain model includes `Permission` and `RolePermission` entities, but the live application permission decision uses `RoleGrants`, not those tables. Do not treat stored role-permission rows as effective grants without changing and testing the authorization service.
