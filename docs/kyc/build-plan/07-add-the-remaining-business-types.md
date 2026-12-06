# G. Add the remaining business types

[Build plan and verification instructions](../build-plan.md) · P66–P73

Each role uses the same business review flow. Only the applicable fields, documents, and the existing factory integration differ.

<a name="phase-66"></a>
### 66. Supply the Wholesaler role on upgrade

Seed the Wholesaler role for new and already-populated installations and map it to Wholesale.

- [ ] **Verify** Run the seed upgrade twice on a database already containing Retailer and LocalAdmin. Confirm exactly one Wholesaler exists and existing user-role assignments are intact. Resolve a Wholesaler to Wholesale.

**Depends on** [P38](05-onboard-one-retail-business.md#phase-38)

**Read** [Project structure · role seeding paragraph](../implementation.md#rule-seed) · [Business form · Wholesale row](../forms-and-documents.md#rule-wholesale) · [Constraints · server-side role mapping](../domain-model.md#rule-role-check)

<a name="phase-67"></a>
### 67. Implement the Wholesale form contract

Give Wholesale its own requirement definition and use it in the applicant form, validation, and business submission. Reuse the established approval path.

- [ ] **Verify** Submit name, address, PAN, registration number and the two certificates as a Wholesaler. Omit either certificate and observe the specific error. Restore it, approve, and trace the new Business to its Wholesale source application.

**Depends on** [P42](05-onboard-one-retail-business.md#phase-42), [P43](05-onboard-one-retail-business.md#phase-43), [P44](05-onboard-one-retail-business.md#phase-44), [P46](05-onboard-one-retail-business.md#phase-46), [P50](05-onboard-one-retail-business.md#phase-50), [P66](#phase-66)

**Read** [Business form · Wholesale row](../forms-and-documents.md#rule-wholesale) · [Forms · business field matrix](../forms-and-documents.md#business-form)

<a name="phase-68"></a>
### 68. Implement the Farm form contract

Map Farmer to Farm. Collect farm name, address, and free-text farm type. Select the land ownership slot in place of the retail certificates.

- [ ] **Verify** Enter an arbitrary farm type, save and reopen. Clear the type and confirm the validator flags it. A complete farm form has a land ownership slot and does not ask for retail PAN or registration certificates.

**Depends on** [P39](05-onboard-one-retail-business.md#phase-39), [P42](05-onboard-one-retail-business.md#phase-42)

**Read** [Business form · Farm row](../forms-and-documents.md#rule-farm) · [Scenario · Missing farm or factory type](../acceptance-scenarios.md#scenario-business-type-missing)

<a name="phase-69"></a>
### 69. Accept land ownership evidence

Apply the one-page image and multi-page PDF rules to the land ownership slot.

- [ ] **Verify** Use a valid JPG and then one PDF containing multiple pages. Test each maximum and one byte over. Confirm the result matches the image and PDF rules and that replacement affects only the land slot.

**Depends on** [P43](05-onboard-one-retail-business.md#phase-43), [P44](05-onboard-one-retail-business.md#phase-44), [P68](#phase-68)

**Read** [Scenario · Single-page business evidence](../acceptance-scenarios.md#scenario-one-page) · [Scenario · Multi-page business evidence](../acceptance-scenarios.md#scenario-multi-page) · [Scenario · Exact file-size boundaries](../acceptance-scenarios.md#scenario-size-boundary)

<a name="phase-70"></a>
### 70. Verify the farmer’s routing through the UI

Connect the Farmer form to owner submission and municipal review. Exercise different home and farm addresses through approval.

- [ ] **Verify** Submit a Kathmandu resident’s Lalitpur farm. Only Lalitpur can review the identity and then the farm. Approve both and confirm one business linked to the farm application.

**Depends on** [P46](05-onboard-one-retail-business.md#phase-46), [P55](05-onboard-one-retail-business.md#phase-55), [P68](#phase-68), [P69](#phase-69)

**Read** [Scenario · Farmer living outside the farm municipality](../acceptance-scenarios.md#scenario-farmer-route) · [Guide · routing by role](../README.md#which-municipality-reviews-whom)

<a name="phase-71"></a>
### 71. Implement the Factory form contract

Map FactoryAdmin to Factory. Collect retail-equivalent fields and certificates plus a free-text factory type. Expose the same form contract on save and submit.

- [ ] **Verify** Submit without factory type and see the specific error. Supply a free-text type, PAN and registration certificates. The application can wait for personal approval and then become ready for business review.

**Depends on** [P39](05-onboard-one-retail-business.md#phase-39), [P42](05-onboard-one-retail-business.md#phase-42), [P43](05-onboard-one-retail-business.md#phase-43), [P44](05-onboard-one-retail-business.md#phase-44)

**Read** [Business form · Factory row](../forms-and-documents.md#rule-factory) · [Scenario · Missing farm or factory type](../acceptance-scenarios.md#scenario-business-type-missing)

<a name="phase-72"></a>
### 72. Decide how Factory and approved Business relate

Record the factory integration choice against the existing Factory entity, including what happens for an existing factory and where any additional required data originates.

- [ ] **Verify** Trace one existing factory and one new factory approval on paper with IDs and required fields. The mapping explains how both cases have one unambiguous source business, and how a retry avoids a duplicate. Leave factory-specific approval open until this is resolved.

**Depends on** [P71](#phase-71)

**Read** [Open decisions · existing Factory data row](../README.md#rule-factory-decision) · [Related records · Business row](../domain-model.md#rule-business-entity)

<a name="phase-73"></a>
### 73. Implement the chosen factory approval mapping

Apply the recorded mapping when a factory business is approved. Preserve the approval transaction and source-application uniqueness.

- [ ] **Verify** Replay both examples from phase 72 against a disposable database. Verify the agreed Factory relationship, one approved Business, one review decision and safe retry after a controlled failure.

**Depends on** [P50](05-onboard-one-retail-business.md#phase-50), [P51](05-onboard-one-retail-business.md#phase-51), [P71](#phase-71), [P72](#phase-72)

**Read** [Open decisions · existing Factory data row](../README.md#rule-factory-decision) · [Concurrent writes · business creation row](../implementation.md#rule-create-tx) · [Scenario · Business creation failure and retry](../acceptance-scenarios.md#scenario-rollback)

## Milestone check

Run the Retail, Wholesale, Farm and Factory examples with their own role, address, field set and document slots.

[Previous milestone](06-review-multiple-businesses-independently.md) · [Plan index](../build-plan.md) · [Next milestone](08-verify-the-complete-build.md)
