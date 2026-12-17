# Scope staff roles to the business and operating location

**Decided for V1 · Revisable · 15 December 2026**

Use plain role-based access control (RBAC) inside each business. The role determines what a person can do; the assignment determines where. A role granted at one site gives no authority at another. This lets a business explain access by showing the role and its scope, without maintaining conditional rules or tracing chains of relationships.

Each business owns its roles and the permissions it grants through them. Roles are data, not hard-coded. The system seeds only **Factory Admin**, one protected role per business. It can perform every action available to that business within its approved activities. The Factory Admin creates and assigns the other roles, choosing their permissions from the system's defined list of actions.

No one can delete the Factory Admin role or strip its permissions. This prevents lockout through role edits. How to retain access if the last active administrator leaves remains open.

The receiving worker records the quantity that physically arrived. [Receipt alone never makes goods available](0004-track-custody-and-reconcile-transfers.md). Even for a clean delivery, the Factory Admin or someone granted the acceptance permission at that site must explicitly accept the goods. Revisit this rule if stock is delayed because no authorized approver is available at the factory.

## When to reconsider

Both alternatives are deferred, not rejected:

- Revisit **attribute-based access control (ABAC)** when businesses need conditional restrictions such as approval limits or time windows.
- Revisit **relationship-based access control (ReBAC)** when maintaining access across an organizational hierarchy or delegating responsibilities becomes difficult to manage by hand.

See the [comparison of the three approaches](../traceability/access-control-comparison.md) and [remaining Q2 decisions](../traceability/product-requirements.md#q2-remaining-decisions).
