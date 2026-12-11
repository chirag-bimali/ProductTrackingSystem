# 03 — Permissions and roles

[Handbook home](README.md) · [Lifecycle](02-request-lifecycle.md) · [All usages](05-application-usage.md)

## Permission is not a role

A **role** is an assigned label, such as `LocalAdmin` or `Farmer`. A **permission** is an action name, such as `kyc.approve`. A grant is the explicit relationship in code between a role and a permission.

```text
request attribute -> permission name -> current actor's roles -> explicit RoleGrants switch -> allow/deny
```

The role lookup is a database query through [`IUserRoleRepository.GetRoleNamesAsync`](../../src/PTS.Infrastructure/Persistence/Repositories/UserRoleRepository.cs#L12). The grant decision is a switch in [`RoleGrants.Allows`](../../src/PTS.Application/Authorization/RoleGrants.cs#L3). It is exact and case-sensitive; the fallback branch returns `false`.

## Current role-to-permission grants

This table transcribes `RoleGrants.Allows` in current source. It lists permissions matched by each role; a role omitted from the switch receives no grants.

| Role | Explicit permissions |
|---|---|
| `LocalAdmin` | `local_admin.access`, `kyc.approve`, `kyc.locations`, `kyc.file.read` |
| `Farmer` | `farmer.access`, `kyc.apply`, `kyc.locations`, `kyc.file.read`, `business.operate` |
| `FactoryAdmin`, `Wholesaler`, `Retailer` | `kyc.apply`, `kyc.locations`, `kyc.file.read`, `business.operate` |
| `SuperAdmin` | `super_admin.access`, `users.create`, `users.read`, `roles.read`, `local_admin.create`, `local_admin.read_all`, `units.create`, `units.update`, `units.delete`, `material_categories.create`, `material_categories.update`, `material_categories.delete`, `materials.create`, `materials.update`, `materials.delete` |
| Other names, including `Collector` | No grants |

Two non-obvious consequences:

- `SuperAdmin` does **not** automatically receive `kyc.approve`; the code's whitelist is the source of truth.
- `KycApplicantRequirements` is a separate role-to-business-kind mapping. It does not add permission grants or act as a named authorization policy.

The seeded role catalogue is in [RoleSeeder.cs](../../src/PTS.Infrastructure/Persistence/Seedings/Seeders/RoleSeeder.cs#L7). Seeding a role name does not grant it permissions; adding a role to the seed list and granting it an operation are distinct changes.

Registration is a separate constraint again: [`RegisterCommandValidator`](../../src/PTS.Application/Features/Authentication/Commands/Register/RegisterCommandValidator.cs#L13) accepts `SystemAdmin`, while [`RoleSeeder`](../../src/PTS.Infrastructure/Persistence/Seedings/Seeders/RoleSeeder.cs#L10) seeds `SuperAdmin` instead. The registration handler still looks up the requested role and returns `role.not_found` if no row exists. Even if a `SystemAdmin` row is added, `RoleGrants` has no `SystemAdmin` case, so that name grants no application permissions. Conversely, `SuperAdmin` is seeded but not accepted by the public registration validator. Never infer authorization from a role being listed in registration validation or role seeding.

## Current permission constants

`Permissions.All` reflects over nested public static classes and collects their public constant string fields. The current namespaces are:

| Group | Values |
|---|---|
| `Permissions.Kyc` | `Operate = business.operate`, `Apply = kyc.apply`, `Locations = kyc.locations`, `ReadFile = kyc.file.read`, `Approve = kyc.approve` |
| `Permissions.Users` | `Create = users.create`, `Read = users.read` |
| `Permissions.Roles` | `Read = roles.read` |
| `Permissions.Units` | `Create = units.create`, `Update = units.update`, `Delete = units.delete` |
| `Permissions.MaterialCategories` | `Create = material_categories.create`, `Update = material_categories.update`, `Delete = material_categories.delete` |
| `Permissions.Materials` | `Create = materials.create`, `Update = materials.update`, `Delete = materials.delete` |
| `Permissions.SuperAdmin` | `Access = super_admin.access` |
| `Permissions.Farmer` | `Access = farmer.access` |
| `Permissions.LocalAdmin` | `Access = local_admin.access`, `Create = local_admin.create`, `ReadAll = local_admin.read_all` |

Defined does not necessarily mean currently used: for example `users.read`, `roles.read`, `super_admin.access`, `farmer.access`, and `local_admin.access` are constants and grants, but no current request declaration in the inventory requires those exact permissions.

See [`Permissions.cs`](../../src/PTS.Application/Authorization/Permissions.cs#L5). The `AccessDeclaration` checks the name against `Permissions.All`; an unknown string makes the declaration invalid and fails closed.

## Where current permissions are enforced

The exhaustive per-request listing is in [05 — Application usage](05-application-usage.md#complete-request-declaration-inventory). Summary:

- Authentication commands (`Login`, `Register`) are explicitly public.
- KYC application commands and owner reads use `kyc.apply`.
- Review queue/detail reads use `kyc.approve`; approve/reject additionally require the assignment policy.
- KYC location lookup uses `kyc.locations`.
- Document open uses `kyc.file.read` plus a scoped file lookup.
- Approved business read uses `business.operate` plus the `Kyc.ApprovedOwner` policy.
- Local-admin creation/listing and material/unit writes use their respective permissions.
- Several older read requests are explicitly disabled with `[DenyAccess]`.

## The database `RolePermission` model is not the active grant source

The domain has [`Permission`](../../src/PTS.Domain/Entities/Identities/Permission.cs#L3), [`RolePermission`](../../src/PTS.Domain/Entities/Identities/RolePermission.cs#L3), and role navigation properties. EF configurations establish relational tables; [`AppDbContext`](../../src/PTS.Infrastructure/Persistence/AppDbContext.cs#L7) applies configurations from its assembly. But [`AuthorizationService`](../../src/PTS.Application/Authorization/AuthorizationService.cs#L15) calls [`GetRoleNamesAsync`](../../src/PTS.Infrastructure/Persistence/Repositories/UserRoleRepository.cs#L12) and [`RoleGrants.Allows`](../../src/PTS.Application/Authorization/RoleGrants.cs#L5); it never queries `Permission` or `RolePermission`.

Therefore:

1. Adding a `RolePermission` row alone has no effect on access.
2. Adding a permission constant alone makes a name valid, but grants nobody access.
3. Add a role grant to `RoleGrants` to make the permission usable.
4. For database-driven grants, replace/extend the grant lookup and tests deliberately; it is an architectural change, not a seed-data-only task.

In this worktree, permission and role-permission seeder files are absent/deleted, which makes the in-code grant table especially important. See [the identity and permission model](06-source-reference.md#identitypermission-model).

## How to add a permission safely

For a new capability `reports.export`:

1. Add a constant under a meaningful nested group in `Permissions`. This causes `Permissions.All` to recognize it.
2. Add explicit role(s) to `RoleGrants.Allows`. Start with least privilege.
3. Put `[RequirePermission(Permissions.Reports.Export)]` on each command/query that performs the protected operation.
4. If access depends on a particular record, also add `[RequirePolicy(...)]` and keep a feature-level ownership/state check.
5. Add a unit test for an allowed role and denied roles, plus a request declaration test and an API test when route wiring matters.

The complete future-feature example is in [the cookbook](07-cookbook.md#recipe-create-and-grant-a-new-permission).
