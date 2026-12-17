# 1. Accounts and cases

[KYC V1 build plan](../build-plan.md) · [Participant rules](../README.md#who-participates)

### 01. Replace owner sign-ups

Offer Business Account instead of Factory Admin, Wholesaler and Retailer for owner registration. Keep Farmer and independent collector as distinct paths. Resolve applicant permissions from current assignments on the server.

**Depends on** No prerequisite.

- [x] Register and sign in through each path. Reject the three old owner sign-ups. A Factory Admin staff role alone cannot establish ownership or select a unit type.
- [x] Verify that a collector can apply for Personal KYC but cannot use Business KYC. Applicants cannot review cases, and a Local Admin assignment alone grants no applicant rights.
- [x] Exercise the [fresh start for owners](../README.md#owner-approval-and-corrections) with existing data. No old account, draft, approval or grant becomes a Business Account automatically. Check email and contact uniqueness before switching registrations.

### 02. Save the right case for each applicant

Extend the [case model](../domain-model.md#relationships), draft reads and write locks. Business Account holders and Farmers have two sections. An independent collector has only Personal KYC under [ADR-0011](../../adr/0011-verify-independent-collector-identity.md), which remains provisional.

**Depends on** [P01](#01-replace-owner-sign-ups)

- [ ] Save incomplete fields, sign in again and resume the same case. Race first saves and confirm one personal application and one case. A collector never gets a placeholder business.
- [ ] Reject attempts to read or change another applicant’s case, change the account path through form data or add a second business.
- [ ] Discard an unsubmitted business draft, including its unit data and evidence. Keep the personal draft and files. Deny discard after submission.

### 03. Reuse personal evidence and preserve the farm path

Apply the same [Personal KYC form](../forms-and-documents.md#personal-form) and private upload checks to all three paths. Keep the [first farm](../forms-and-documents.md#farm-form) separate from Business Unit types.

**Depends on** [P02](#02-save-the-right-case-for-each-applicant)

- [ ] Start with a citizenship upload, retry it and resume. Verify one case, separate front, back and photo slots, and no business documents on the collector path.
- [ ] Exercise [file types and size boundaries](../acceptance-scenarios.md#drafts-values-and-uploads), failed replacements, removal and ownership checks. Invalid first uploads must not create an apparent success.
- [ ] Accept a farm name, address, free-text type and exactly one ownership document or lease. A failed switch of proof keeps the previous file and kind. A farm requires no unit types or business certificates.
