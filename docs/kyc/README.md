# KYC V1: initial verification

**Agreed scope · 17 December 2026.** A Business Account registers one [Business and its first Business Unit](domain-model.md#business-and-business-units). One physical establishment can declare **Factory, Wholesale, Retail or any combination** on a single form.

**Implementation status:** The [existing portal](#open-the-portal) still uses the earlier owner flow. The [V1 build plan](build-plan.md) lists the changes needed.

## Who participates?

| Participant | V1 verification |
|---|---|
| Farmer | Personal KYC and the first farm, with one Land Ownership Document or Land Lease Agreement. [Additional farms](forms-and-documents.md#add-farm-planned) have their own planned review. |
| Business Account holder | The sole owner or one authorized co-owner submits Personal and Business KYC together. Select all applicable types for the first establishment. Dealers distributing goods to other businesses select Wholesale. |
| Independent collector | [Provisional decision](../adr/0011-verify-independent-collector-identity.md): Personal KYC only, reviewed in the home municipality. Approval activates collection, batch creation and dispatch. |
| Employee acting for a verified business | **Provisional:** the employer vouches for the employee’s identity. No separate Personal KYC for that work. The employee still needs permission to act. |
| Local Admin | Reviews assigned cases. Local Admin onboarding is outside this scope. |
| Customer | No KYC. |

Farmers, collectors and transport-only carriers can [supply or deliver goods without registering](../adr/0006-scope-qr-printing-to-packaged-products.md). Transporter KYC is deferred.

## Owner approval and corrections

1. **Create a Business Account** and fill in [Personal KYC](forms-and-documents.md#personal-form). Other co-owners need not register. The owner chooses unit types on the form, not at account creation.
2. **Check the PAN and registration number** [before continuing](forms-and-documents.md#business-identifier-conflicts). Complete the business name, registered address and both certificate uploads.
3. **Add the first Business Unit.** Enter its [location, types and proof](forms-and-documents.md#first-business-unit) once. A unit registered as Factory also needs a factory type.
4. **Submit both sections together.** The Local Admin for the unit’s operating municipality reviews Personal KYC first, then [Business KYC](local-admin-review.md#business-verification). Unit information is part of Business KYC, with no separate approval.
5. **Approve Business KYC.** Create the `Business` and its first `BusinessUnit` together. Personal approval alone creates neither. If a section is rejected, only that section reopens for [one successful correction](application-lifecycle.md#correcting-and-resubmitting).

**Example.** Sita’s registered office is in Kathmandu. She processes ginger and sells it to shops and consumers at the same establishment in Bhaktapur. She selects Factory, Wholesale and Retail, enters “ginger processing” and supplies one establishment proof. Bhaktapur reviews both sections. Approval creates one Business Unit with three types.

**Account transition.** Business Accounts replace the previous Factory Admin, Wholesaler and Retailer sign-ups for owners. Owners start fresh; existing owner accounts and onboarding progress are not migrated. The [Factory Admin staff role](../adr/0012-scope-staff-roles-to-business-and-location.md) is separate from ownership.

## Example: a farm changes reviewing municipality

A farmer lives in Kathmandu and submits a farm address in Lalitpur. Lalitpur approves Personal KYC but rejects the farm paperwork. The farmer corrects the document and the farm address and resubmits to Kathmandu.

Kathmandu can read both sections, their current files and the full decision history. It can [keep or reassess the earlier personal approval](application-lifecycle.md#reassessment-after-transfer). This is a correction to the same initial farm, not a request to add a farm.

## Open the portal

With the PTS API running, open **/kyc/** on the API host. Sign in with an existing owner or Local Admin account. The portal supports English and Nepali; drafts persist on the server across sessions. See the [implementation guide](implementation.md#local-run-and-verification) for setup and the [acceptance scenarios](acceptance-scenarios.md) for V1 expectations.

## Read by task

| Task | Guide |
|---|---|
| Fill out a form or attach evidence | [Forms and documents](forms-and-documents.md) |
| Determine who can edit or decide next | [Application lifecycle](application-lifecycle.md) |
| Store cases, evidence and decisions | [Domain model](domain-model.md) |
| Review a case or handle a transfer | [Local Admin review](local-admin-review.md) |
| Check V1 requirements | [Acceptance scenarios](acceptance-scenarios.md) |
| Build KYC V1 | [Milestones and verification checks](build-plan.md) |
| Run the existing owner flow | [Implementation guide](implementation.md) |

## Outside this release

- **More units and businesses:** A Business can own multiple units under the same identifiers. Registering additional units, verifying units separately and adding a second Business under one owner come later.
- **Operations:** Business Activities and Events, inventory, transfers between units, consolidated reporting and operational permissions are outside this KYC milestone.
- **People:** Staff management, access for other co-owners and company collectors are deferred. Who confirms and submits an assisted registration remains open.
- **Reservations:** The policy for PAN and registration numbers during temporary rejection is deferred.
- **Review:** Physical inspections are outside V1. Revisit approval validity, revocation, post-approval changes and document retention later. Defer new status and notification features, including email and SMS.

**Discussion note · 15 December 2026 · Farmer KYC — deferred, very low priority.** A farmer working family-owned land may have neither an ownership document in their name nor a lease. Revisit written authorization from the landowner as a possible third form of proof in the distant future. For now, [Proof of Land Use](forms-and-documents.md#rule-farm) still requires exactly one Land Ownership Document or Land Lease Agreement.
