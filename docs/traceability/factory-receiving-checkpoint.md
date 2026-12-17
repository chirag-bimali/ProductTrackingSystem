# Factory receiving before staff management

**Provisional design checkpoint · 15 December 2026 · No change to requirements**

The [ginger prototype](ginger-intake-prototype.html) blocks mixing until acceptance. It keeps `received`, `held` and `mix` in memory, with no permission checks or saved action history.

## What to build in from the first record

1. **Record who did what and when.** Save the signed-in person's stable ID and the time of each action, even for a sole admin. Otherwise a change of admin leaves us guessing who accepted a delivery.
2. **Save the business and site on every intake record.** Verify that the operating site belongs to the approved business. Relying on today's default address makes old deliveries hard to place when a second site opens.
3. **Use one server-side check for reads and writes.** Require a current assignment that permits the action at the record's business and site, within approved activities. Otherwise a grant at one site could be used at another.
4. **Check permissions, never role names.** Even the [protected Factory Admin role](../adr/0012-scope-staff-roles-to-business-and-location.md) goes through that check. Hard-coding its name in screens or handlers would force code changes to let staff do the same work.
5. **Separate receipt from acceptance.** Only [explicit acceptance](../adr/0004-track-custody-and-reconcile-transfers.md) releases stock. The prototype's “Reject 5 kg of B, accept the rest” needs authority for both decisions. Otherwise someone allowed only to record arrivals could release stock.
6. **Save a permission snapshot with each action (proposed).** Keep an immutable copy of the person's effective permissions at that business and site from the check that authorized the action. Otherwise a later role edit could make a past approval impossible to explain.

## Where staff management would plug in

The application's [authorization check](../../src/PTS.Application/Authorization/AuthorizationService.cs) uses [user-wide role names](../../src/PTS.Infrastructure/Persistence/Repositories/UserRoleRepository.cs) and [fixed grants](../../src/PTS.Application/Authorization/RoleGrants.cs). Those alone cannot establish [site-specific authority](access-control-comparison.md#scoped-roles-sita-can-accept-in-biratnagar). For intake, look up current permissions here using the business's admin assignment first. Later, staff assignments can feed the same lookup without changing receiving or rewriting old records.

**Deferred:** Staff onboarding and departures, role creation and editing, staff assignments, multi-site administration and advanced access rules. The [Q2 discussion](product-requirements.md#discussion-note--15-december-2026--q2-operating-locations-staff-accounts-and-permission-history) is provisional. Whether a different person must accept a delivery [remains open](product-requirements.md#q2-remaining-decisions).
