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
| `BusinessAccount` | `kyc.apply`, `kyc.locations`, `kyc.file.read`, `business.operate` |
| `Collector` | `kyc.apply`, `kyc.locations`, `kyc.file.read` |
| `SuperAdmin` | `super_admin.access`, `users.create`, `users.read`, `roles.read`, `local_admin.create`, `local_admin.read_all`, `units.create`, `units.update`, `units.delete`, `material_categories.create`, `material_categories.update`, `material_categories.delete`, `materials.create`, `materials.update`, `materials.delete` |
| Other names, including `FactoryAdmin`, `Wholesaler` and `Retailer` | No grants |

When a user has several assignments:

- An applicant cannot review cases or open review files, even with `LocalAdmin`. `SuperAdmin` alone has no review permission.
- Exactly one applicant role must select the [account path](05-application-usage.md#role-to-business-mapping-is-adjacent-not-a-policy). A staff assignment cannot supply a business kind or unit type.

The seeded role catalogue is in [RoleSeeder.cs](../../src/PTS.Infrastructure/Persistence/Seedings/Seeders/RoleSeeder.cs#L7). Seeding a role name does not grant it permissions; adding a role to the seed list and granting it an operation are distinct changes.

[Public registration](../../src/PTS.Application/Features/Authentication/Commands/Register/RegisterCommandValidator.cs#L59) accepts only `BusinessAccount`, `Farmer` and `Collector`. The [EF database update](../../src/PTS.Infrastructure/DependencyInjection.cs#L25) adds missing roles without assigning them to existing users.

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
- Approved business read uses `business.operate` plus the [`Kyc.BusinessAccess` policy](04-policies.md#kycbusinessaccess).
- Local-admin creation/listing and material/unit writes use their respective permissions.
- Several older read requests are explicitly disabled with `[DenyAccess]`.

## The database `RolePermission` model is not the active grant source

The [identity and permission model](06-source-reference.md#identitypermission-model) includes `Permission` and `RolePermission`. [`AuthorizationService`](../../src/PTS.Application/Authorization/AuthorizationService.cs#L36) calls [`GetRoleNamesAsync`](../../src/PTS.Infrastructure/Persistence/Repositories/UserRoleRepository.cs#L12) and [`RoleGrants.Allows`](../../src/PTS.Application/Authorization/RoleGrants.cs#L5); it never queries either permission table.

Therefore:

1. Adding a `RolePermission` row alone has no effect on access.
2. Adding a permission constant alone makes a name valid, but grants nobody access.
3. Add a role grant to `RoleGrants` to make the permission usable.
4. For database-driven grants, replace/extend the grant lookup and tests deliberately; it is an architectural change, not a seed-data-only task.

## How to add a permission safely

For a new capability `reports.export`:

1. Add a constant under a meaningful nested group in `Permissions`. This causes `Permissions.All` to recognize it.
2. Add explicit role(s) to `RoleGrants.Allows`. Start with least privilege.
3. Put `[RequirePermission(Permissions.Reports.Export)]` on each command/query that performs the protected operation.
4. If access depends on a particular record, also add `[RequirePolicy(...)]` and keep a feature-level ownership/state check.
5. Add a unit test for an allowed role and denied roles, plus a request declaration test and an API test when route wiring matters.

The complete future-feature example is in [the cookbook](07-cookbook.md#recipe-create-and-grant-a-new-permission).
