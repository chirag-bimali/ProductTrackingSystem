# 2. Business and first unit

[KYC V1 build plan](../build-plan.md) · [Business form](../forms-and-documents.md#business-form) · [ADR-0013](../../adr/0013-register-business-and-first-unit.md)

### 04. Check the business identity before continuing

After Personal KYC details, check the PAN and registration number before enabling the rest of Business KYC. Use the [same comparison rules](../forms-and-documents.md#business-identifier-conflicts) for this check and submission. Store the business name, registered address and identifiers once per application.

**Depends on** [P02](01-account-paths.md#02-save-the-right-case-for-each-applicant)

- [ ] Store lowercase values. Check each identifier independently across owners, municipalities and unit types. `REG-001` matches `reg-001`; `reg-01` remains distinct.
- [ ] Return both conflicting fields together without disclosing the other applicant or case. Exclude only the authenticated applicant’s own application. A successful check or draft save reserves nothing.

### 05. Draft exactly one establishment

Save the [first Business Unit](../forms-and-documents.md#first-business-unit) inside the business section. Load Factory, Wholesale and Retail from the database. Keep the registered address separate from the operating address.

**Depends on** [P04](#04-check-the-business-identity-before-continuing)

- [ ] Seed the type catalogue twice without duplicates. Round-trip all seven nonempty type combinations. Prevent duplicate assignments and reject unknown types, Farm and a second unit.
- [ ] Resume a partial draft with the unit name, operating municipality, ward, detailed address and GPS pin. No approved Business, unit or factory details exist yet.
- [ ] Require a factory type whenever Factory is selected. Changing the selection preserves common fields, location and uploads. Without Factory, no factory description is required or carried into approval.

### 06. Attach certificates and establishment proof

Extend the document slots, file validation and draft reads for [business evidence](../forms-and-documents.md#which-file-goes-in-which-slot). Keep the proof kind with its file.

**Depends on** [P03](01-account-paths.md#03-reuse-personal-evidence-and-preserve-the-farm-path), [P05](#05-draft-exactly-one-establishment)

- [ ] Accept a PAN certificate, registration certificate and one establishment proof for the whole unit. Exercise factory registration, property ownership and rental or lease proof. Neither business certificate fills the proof slot.
- [ ] Verify all three slots survive a type change and a failed replacement. Removing a file clears only its own slot. Reject business evidence on the collector and farm paths.

### 07. Let applicants register and resume in the portal

Update the applicant screens to follow the server’s account path. Show personal details first, then the relevant business or farm form. Show only Personal KYC for an independent collector.

**Depends on** [P03](01-account-paths.md#03-reuse-personal-evidence-and-preserve-the-farm-path), [P06](#06-attach-certificates-and-establishment-proof)

- [ ] Register a Business Account without choosing a unit type. Show both identifier conflicts before continuing. Let the owner select several types on one unit and confirm before discarding a completed factory description.
- [ ] Verify **Same as registered business address** follows edits only while checked. Allow device location or manual map selection, including when device permission is denied. Neither option changes the selected municipality.
- [ ] Resume each path in a new session with the correct fields and file previews. Exercise both languages, keyboard navigation and a narrow screen.
