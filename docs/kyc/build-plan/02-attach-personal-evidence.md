# B. Attach personal evidence

[Build plan and verification instructions](../build-plan.md) · P08–P16

Use sample files with distinct contents so a reviewer can tell whether an old or replacement file is being served.

<a name="phase-08"></a>
### 08. Give the three personal files distinct slots

Add document metadata for citizenship front, citizenship back and personal photo. Associate each slot with one application and one current file reference.

- [x] **Verify** Persist three document references and reload them by slot. A write to the back slot cannot become a second current front image or change the personal photo.

  **Result** On disposable PostgreSQL 18, a fresh connection read Hari’s three slots after his back reference changed from `Hari/back-v1` to `Hari/back-v2`. His front and photo still pointed to `Hari/front-v1` and `Hari/photo-v1`. PostgreSQL rejected a second front for Hari with `23505` and allowed Maya’s separate `Maya/front-v1`.

**Depends on** [P02](01-save-and-reopen-a-collector-draft.md#phase-02)

**Read** [Related records · KycDocument row](../domain-model.md#rule-owned-file) · [Scenario · Three valid personal uploads](../acceptance-scenarios.md#scenario-personal-files)

<a name="phase-09"></a>
### 09. Validate the personal file type

Add the shared slot policy for JPEG and PNG. Validate server-side file content and extension.

- [x] **Verify** Use representative JPG, JPEG and PNG files. They pass for each personal slot. An actual PDF and a PDF renamed as a JPG fail the same check.

  **Result** [File policy tests](../../../tests/PTS.Application.Tests/KycDocumentFilePolicyTests.cs) passed for all three slots. JPEG bytes passed with both `.jpg` and `.JPEG`; PNG bytes passed with `.png`. The policy rejected PDF bytes with either `.pdf` or `.jpg`, swapped JPEG/PNG extensions, and an image without an extension.

**Depends on** [P08](#phase-08)

**Read** [File handling · server-side type check](../forms-and-documents.md#rule-true-type) · [Scenario · PDF in an identity slot](../acceptance-scenarios.md#scenario-identity-pdf)

<a name="phase-10"></a>
### 10. Enforce the image size boundary

Use one configured maximum corresponding to 5 MB per image. Reuse the same byte count in later UI and API checks.

- [x] **Verify** At the validator boundary submit valid-image fixtures at the maximum and one byte above. Only the former passes. Three individually valid images do not share a cumulative 5 MB limit.

  **Result** The [file policy tests](../../../tests/PTS.Application.Tests/KycDocumentFilePolicyTests.cs) accepted a 5,000,000-byte JPEG in each of the three slots. Each slot rejected a 5,000,001-byte JPEG with `kyc.file_too_large`. The limit applies to each image separately.

**Depends on** [P09](#phase-09)

**Read** [File slots · limit and units sentences](../forms-and-documents.md#rule-limits) · [Scenario · Exact file-size boundaries](../acceptance-scenarios.md#scenario-size-boundary)

<a name="phase-11"></a>
### 11. Upload to an existing draft

Connect UploadKycDocument to private storage and the current slot. Bind it to an owned editable draft and publish the reference only after the bytes are available.

- [x] **Verify** Upload a front image, close the page, and retrieve its metadata from GetMyKyc. Simulate a failed storage write and confirm no successful reference is returned or saved.

  **Result** Hari posted a JPEG as multipart fields `Slot=CitizenshipFront` and `File` to `POST /api/kyc/cases/{caseId}/documents`. The private file matched the original bytes, and a fresh login returned the same document ID through `GET /api/kyc/me`. Maya received 404 for Hari’s case. With the configured storage directory unavailable, a back upload returned `kyc.storage_failed`; PostgreSQL retained only the front reference.

**Depends on** [P08](#phase-08), [P09](#phase-09), [P10](#phase-10)

**Read** [File handling · private storage paragraph](../forms-and-documents.md#rule-storage) · [Scenario · First upload fails](../acceptance-scenarios.md#scenario-failed-first-upload) · [Related records · KycDocument row](../domain-model.md#rule-owned-file)

<a name="phase-12"></a>
### 12. Read an applicant’s own file

Serve uploaded bytes using the document ID and application-level access checks.

- [x] **Verify** Download Hari’s front image as Hari and compare it with the input. Try the same ID as Maya and as an unsigned requester. Neither receives file bytes.

  **Result** Hari downloaded document `9d27f96d-6383-40e2-88d5-c6c97400bd9b` through `GET /api/kyc/documents/{documentId}`. The response was HTTP 200 and its SHA-256 matched the uploaded JPEG. Maya received a JSON 404 for the same ID. The unsigned request received an empty 401 response.

**Depends on** [P11](#phase-11)

**Read** [Queries · open document row](../implementation.md#rule-file-read) · [HTTP surface · authenticated actor paragraph](../implementation.md#rule-authority)

<a name="phase-13"></a>
### 13. Create the draft on the first successful upload

Allow the first upload before the client has a case ID. Reuse the same correlation and draft logic as first save.

- [x] **Verify** Start with a new Collector, upload only the front image, then retry. Reopen to find one case with that slot populated. Repeat with a failed upload and confirm no usable file or success response.

  **Result** Two concurrent requests to `POST /api/kyc/drafts/documents` and a later retry returned identical responses. Hari reopened one draft and downloaded the original front image. PostgreSQL contained one case, one personal application and one document; private storage contained one file. Maya’s invalid first upload returned 400. A storage failure on her valid first upload returned 500, and her draft lookup still returned 404.

**Depends on** [P05](01-save-and-reopen-a-collector-draft.md#phase-05), [P11](#phase-11)

**Read** [Saving files · step 1, first successful upload](../forms-and-documents.md#rule-first-save) · [Scenario · First action is a successful upload](../acceptance-scenarios.md#scenario-upload-first) · [Scenario · First upload fails](../acceptance-scenarios.md#scenario-failed-first-upload)

<a name="phase-14"></a>
### 14. Replace one current file safely

Switch a slot to the new reference after the replacement is available. Handle a failure before the reference change.

- [x] **Verify** Upload front A and back B. Fail a replacement of B and download the original B. Retry successfully with C. The back now returns C and the front still returns A.

  **Result** A disposable PostgreSQL trigger rejected the back-slot update after C was written. The API returned 500, discarded the unpublished file, and still served B. After removing the trigger, the retry returned 200. Downloads matched C at the original back document ID and A at the front document ID. Two document rows remained.

**Depends on** [P11](#phase-11), [P12](#phase-12)

**Read** [Concurrent writes · upload replacement row](../implementation.md#rule-replace) · [Scenario · Failed file replacement](../acceptance-scenarios.md#scenario-failed-replacement)

<a name="phase-15"></a>
### 15. Remove a document from a draft

Expose RemoveKycDocument for an owned editable slot while permitting an empty draft slot.

- [x] **Verify** Remove the back image and resume the draft. The back slot is empty and the front and photo IDs are unchanged.

  **Result** With three document rows in a disposable PostgreSQL 18 database, another Collector's DELETE returned 404. The owner's DELETE returned 204. Reopening the draft returned only the original front and photo IDs. Downloading the removed document and repeating the DELETE both returned 404.

**Depends on** [P11](#phase-11)

**Read** [Commands · RemoveKycDocument row](../implementation.md#rule-remove) · [Saving files · step 2, empty slot](../forms-and-documents.md#rule-wrong-slot) · [Scenario · Empty slot after removing a file](../acceptance-scenarios.md#scenario-remove-file)

<a name="phase-16"></a>
### 16. Show saved files on the personal form

Wire the three labeled controls to immediate upload, replacement, and removal. Show a successful saved state only after the upload completes.

- [ ] **Verify** Upload front and back without pressing Save, refresh, then remove the back. Refresh again. Only front remains. Upload an oversized image and confirm the UI identifies the affected slot and size limit.

**Depends on** [P07](01-save-and-reopen-a-collector-draft.md#phase-07), [P12](#phase-12), [P13](#phase-13), [P14](#phase-14), [P15](#phase-15)

**Read** [Saving files · step 1, first successful upload](../forms-and-documents.md#rule-first-save) · [Scenario · Empty slot after removing a file](../acceptance-scenarios.md#scenario-remove-file) · [Scenario · Exact file-size boundaries](../acceptance-scenarios.md#scenario-size-boundary)

## Milestone check

An applicant can build up the three required images over several visits.

[Previous milestone](01-save-and-reopen-a-collector-draft.md) · [Plan index](../build-plan.md) · [Next milestone](03-submit-a-collector-application.md)
