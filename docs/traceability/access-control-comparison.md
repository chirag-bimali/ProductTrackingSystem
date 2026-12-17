# Staff access inside a business: three options for V1

**Decided for V1 · Revisable · 15 December 2026 · [ADR-0012](../adr/0012-scope-staff-roles-to-business-and-location.md)**

**V1 decision: use role-based access control (RBAC) scoped to the business and operating location.** The role says what a person can do. The assignment says where they can do it. A factory administrator can explain a decision by showing the employee's role and the site it covers.

## One delivery, three ways to decide

Ram records 100 kg of ginger arriving at Himalayan Foods' Biratnagar factory. Can Sita accept the delivery? In every example, [recording receipt and accepting goods are separate actions](../adr/0004-track-custody-and-reconcile-transfers.md). The ginger becomes usable stock only when someone with permission explicitly accepts it.

The second site in Kathmandu illustrates how permissions would work across locations. [Initial KYC registers one Business Unit](../kyc/README.md#outside-this-release). Adding another site comes later.

| Approach | What determines access? | Main cost in daily use | Cost to switch away later |
|---|---|---|---|
| Roles scoped to business and site (RBAC) | Does an assigned role allow this action here? | Update assignments when staff move. | Low: keep the roles and site assignments while adding rules or team links. |
| Attribute-based access control (ABAC) | Do current facts about the person, delivery and circumstances satisfy a rule? | Keep facts current and explain conflicting rules. | Medium to high: changing limits and shifts are hard to reproduce with fixed assignments. |
| Relationship-based access control (ReBAC) | Is there a permitted chain of connections between the person and the delivery? | Maintain team links and trace every route that could grant access. | High once access depends on several routes: replace inherited rights and preserve how they are withdrawn. |

### Scoped roles: Sita can accept in Biratnagar

The factory admin gives Sita an approver role in Biratnagar and a receipt-only role in Kathmandu. She can accept the ginger in Biratnagar. She cannot use that approval permission in Kathmandu. The **same assignment** has to cover both the action and the site.

### Attribute rules: this delivery exceeds Sita's limit

Suppose approvers can accept a delivery only during their shift and up to their individual weight limit. Sita is on duty in Biratnagar, but her limit is 80 kg. She cannot approve the 100 kg delivery. A 70 kg delivery would pass the same check. Someone has to maintain the limits and shift records.

### Relationships: Sita's team covers this factory

Sita belongs to the regional approval team. That team covers Biratnagar, and the delivery belongs to Biratnagar. A rule granting the team approval rights at all its sites lets Sita accept the delivery. If Kathmandu later joins the team's area, the same rule covers it without assigning each member again. Removing Sita from the team ends that route to access, but a second team could still give her access.

## What V1 decides

- Keep [each legal business separate](product-requirements.md#2-who-participates), even under one owner. A staff role cannot authorize an activity the business lacks approval to perform.
- Only **Factory Admin** is provided by default. This protected role has full authority within its own business and cannot be deleted or stripped of permissions. The admin creates and assigns all other roles using the system's defined actions.
- Permission to record a delivery does not grant permission to accept or reject it. Acceptance is always explicit, even when everything arrives in good condition.

## When to reconsider

Both alternatives are deferred, not rejected.

**Revisit ABAC** when businesses need conditional restrictions such as approval limits or time windows. First identify who can keep each fact current.

**Revisit ReBAC** when managing the organizational hierarchy and delegated access by hand becomes burdensome, for example when team changes routinely lead to missed grants or removals.
