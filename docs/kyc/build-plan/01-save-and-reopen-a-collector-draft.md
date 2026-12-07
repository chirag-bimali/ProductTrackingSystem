# A. Save and reopen a Collector draft

[Build plan and verification instructions](../build-plan.md) · P01–P07

Start with the smallest usable record. The first two checks use persistence directly. The next three use authenticated API requests.

<a name="phase-01"></a>
### 01. Store one personal draft

Add the personal record, its Draft state, owner link, nullable draft details, and a unique owner constraint. Apply this small migration to a disposable database.

- [x] **Verify** Save a record with only the owner, restart the context, and read it back. Attempt a second personal record for the same owner and confirm the database rejects it.

  **Result** On disposable PostgreSQL 18 with `20261207064058_InitialCreate`, draft `7b6cce3b-d848-4068-a024-2c4c31f2adf7` (created `2026-12-07T06:41:35.1748070Z`) reopened with the same ID, Draft status, and all six personal details null. PostgreSQL rejected the duplicate owner with `23505`, leaving one row for that owner.

**Depends on** Existing PTS solution only.

**Read** [Domain · application records](../domain-model.md#application-records) · [Constraints · one personal application per user](../domain-model.md#rule-one-personal)

<a name="phase-02"></a>
### 02. Attach a personal-only case

Persist a Collector case linked to the personal application, with empty business and review municipality fields.

- [x] **Verify** Reload the case. Its personal ID matches phase 01 and both optional links are empty. A second Collector case for the same identity must resolve to the existing one or be refused.

  **Result** On disposable PostgreSQL 18 with `20261207070904_AttachCollectorCase`, a fresh connection read case `a923e1d8-f840-44a9-ab1c-7cfd68ef732a` linked to personal draft `3f372435-7d7f-4113-9423-7075d8f6316f`. Both optional links were null. PostgreSQL rejected a duplicate with `23505`, leaving one case.

**Depends on** [P01](#phase-01)

**Read** [Relationships · case ownership paragraph](../domain-model.md#rule-case-shape) · [Constraints · one personal application per user](../domain-model.md#rule-one-personal)

<a name="phase-03"></a>
### 03. Save the first draft through the API

Expose the first-save operation through the dispatcher and SaveKycDraft. Derive the owner from the signed-in account and accept partial input.

- [x] **Verify** As Hari, save only a legal name. Capture the returned case and application IDs. Read the database as an observer and confirm one draft for Hari and no municipality assignment. An unsigned request cannot create one.

  **Result** Hari signed in with the Collector role and posted only `legalName` to `/api/kyc/drafts`. The API returned HTTP 200 with case `07c0522f-b95b-42f1-8931-dd50350b8cf5` and application `6a598053-15c8-4f5f-9a4f-2fc70b1ece5e`. A separate PostgreSQL connection found one case and one personal draft, owned by Hari, with no business or review municipality. An unsigned request returned 401. Maya, signed in as a Farmer, received 403 even when her request body claimed the Collector role.

**Depends on** [P02](#phase-02)

**Read** [Commands · SaveKycDraft row](../implementation.md#rule-draft) · [HTTP surface · authenticated actor paragraph](../implementation.md#rule-authority) · [Implementation · example HTTP surface](../implementation.md#example-http-surface)

<a name="phase-04"></a>
### 04. Edit an existing draft

Update only the selected owner’s editable application through the existing-case save operation.

- [x] **Verify** Save a date of birth to Hari’s draft and confirm both original IDs and his existing name survive. Try the same case with Maya’s session and confirm the data stays unchanged.

  **Result** Hari sent only `dateOfBirth: 1995-04-12` to the draft edit endpoint. HTTP 200 returned the original case ID `0bbf456e-1987-40db-81ad-4fc73c31b264` and application ID `01c980fe-acb1-4d6c-a1e8-8cbe362e3e49`. Maya signed in as another Collector and received HTTP 404 for the same case. A fresh PostgreSQL connection confirmed one case and one application, still owned by Hari, with his original name and the date he saved.

**Depends on** [P03](#phase-03)

**Read** [First onboarding · Save again row](../application-lifecycle.md#rule-save-again) · [Commands · SaveKycDraft row](../implementation.md#rule-draft)

<a name="phase-05"></a>
### 05. Retry the first save

Correlate two deliveries of the same first-save request to one draft, including concurrent deliveries.

- [x] **Verify** Send the same request twice concurrently as Hari. Both responses identify the same draft, or the second resolves to it on reload. Count one case and one personal application.

  **Result** Two concurrent first saves from Hari returned HTTP 200 with the same case ID `e8d34ba9-52ac-47d8-92bb-1f8b11b51c48` and application ID `19e00d7e-c54c-4463-a967-4175d1023b46`. PostgreSQL rejected one competing insert. After Hari edited his name, replaying the first save returned the original IDs and preserved the edited name. A separate connection counted one case and one personal application.

**Depends on** [P03](#phase-03)

**Read** [Concurrent writes · first draft or upload row](../implementation.md#rule-retry) · [Constraints · one personal application per user](../domain-model.md#rule-one-personal)

<a name="phase-06"></a>
### 06. Resume the signed-in owner’s draft

Implement GetMyKyc for a Collector and expose it through the applicant read endpoint.

- [x] **Verify** Open a fresh session as Hari and retrieve the name, date of birth, status and IDs from phase 04. Maya’s own response contains none of Hari’s details.

  **Result** After a fresh login, Hari called `GET /api/kyc/me` and received his saved name, birth date `1995-04-12`, status `Draft`, and the same case and application IDs returned by the first save. Maya received 404 before saving and only her own draft afterward, even when she supplied Hari’s case ID in the query string. An unsigned request received 401.

**Depends on** [P04](#phase-04)

**Read** [Queries · GetMyKyc row](../implementation.md#rule-personal-read) · [Implementation · example HTTP surface](../implementation.md#example-http-surface)

<a name="phase-07"></a>
### 07. Show Save and Resume on the personal form

Add a Collector entry from the profile and a personal-details step backed by the save and resume operations. Use the project’s English and Nepali labels.

- [ ] **Verify** Enter only a Devanagari legal name, save, close and reopen. The same value reappears and the incomplete form can still be edited. Opening a new form alone leaves the database empty for that owner.

**Depends on** [P06](#phase-06)

**Read** [Applicant UI · multi-step form sentence](../implementation.md#rule-wizard) · [Applicant UI · localization sentence](../implementation.md#rule-locale) · [Saving files · step 1, first successful upload](../forms-and-documents.md#rule-first-save)

## Milestone check

A Collector can leave a half-filled form and return to the same case.

[Plan index](../build-plan.md) · [Next milestone](02-attach-personal-evidence.md)
