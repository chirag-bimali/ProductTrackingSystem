# C. Submit a Collector application

[Build plan and verification instructions](../build-plan.md) · P17–P22

Run the reservation and transaction checks against the relational database used by PTS. A fake repository can hide uniqueness and concurrency failures.

<a name="phase-17"></a>
### 17. Validate a complete personal submission

Validate legal name, date of birth, citizenship number, home municipality and ward, and three personal upload slots. Keep incomplete drafts valid for Save.

- [x] **Verify** Try a missing birth date, a missing back image, and a ward belonging to another municipality. Each fails Submit validation with a field or slot error. A complete form without street or tole passes. Preserve a citizenship number starting with zero.

  **Result** Application tests verified all eight required fields and slots, including separate errors for a missing birth date and back image. A missing or mismatched ward failed validation. A complete personal draft passed without an address line and kept the citizenship number `00123`. Phase 19 will call the [submission validator](../../../src/PTS.Application/Features/Kyc/Commands/SubmitKyc/SavedPersonalKycSubmissionValidator.cs) after loading the owned draft, ward, and document slots. Save Draft does not run it.

**Depends on** [P06](01-save-and-reopen-a-collector-draft.md#phase-06), [P08](02-attach-personal-evidence.md#phase-08)

**Read** [Forms · personal form](../forms-and-documents.md#personal-form) · [Home address · ward membership sentence](../forms-and-documents.md#rule-ward) · [Scenario · Missing field or document](../acceptance-scenarios.md#scenario-incomplete-draft)

<a name="phase-18"></a>
### 18. Reserve a citizenship number only in active states

Add the database-backed uniqueness rule for pending and approved personal applications, with the owner’s own record eligible for reuse.

- [x] **Verify** Using persistence fixtures, store the same number on two drafts. Race their transitions to PendingReview. Exactly one commits. An approved record with that number also blocks a different owner.

  **Result** On disposable PostgreSQL 18, two owners saved drafts with `00123`. Two concurrent transactions attempted to move them to PendingReview. One committed; the other received unique violation `23505` and remained Draft. Updating the winner to Approved preserved its reservation without a self-conflict. The other owner could move to PendingReview only after the winning record was marked Rejected.

**Depends on** [P01](01-save-and-reopen-a-collector-draft.md#phase-01)

**Read** [Forms · citizenship number conflicts](../forms-and-documents.md#citizenship-number-conflicts) · [Scenario · Two accounts submit the same number](../acceptance-scenarios.md#scenario-concurrent-number) · [Scenario · Reservation after approval](../acceptance-scenarios.md#scenario-approved-number)

<a name="phase-19"></a>
### 19. Submit and route a Collector atomically

Connect SubmitKyc to validation, citizenship reservation, home municipality assignment, pending status, submission time and ready time. Commit together.

- [x] **Verify** Submit Hari from Kathmandu Ward 10. One personal case is pending in Kathmandu with timestamps and no business. Submit Maya using Hari’s reserved number. Her case stays editable with no successful submission timestamps.

  **Result** On disposable PostgreSQL 18, the Submit endpoint returned 400 for a missing citizenship back image and 404 for another Collector’s case. The complete Ward 10 application returned 204 and entered PendingReview in Kathmandu, with matching submission and ready times and no business link. A second Collector using the same citizenship number received 409; her draft retained no review assignment or timestamps and accepted a subsequent edit.

**Depends on** [P17](#phase-17), [P18](#phase-18)

**Read** [Scenario · Collector’s home municipality](../acceptance-scenarios.md#scenario-collector-submit) · [Concurrent writes · initial submit row](../implementation.md#rule-first-tx) · [Common fields · ReadyForReviewAt row](../domain-model.md#rule-ready-time)

<a name="phase-20"></a>
### 20. Lock submitted fields and files

Enforce read-only pending and approved state on the existing save, upload and remove operations. Carry the same rule into draft deletion in phase 41.

- [x] **Verify** Send direct edit, replacement and removal requests for Hari’s submitted case. Compare IDs, fields and file references with the original. Repeat on an approved fixture. All original data remains intact.

  **Result** On disposable PostgreSQL 18, both PendingReview and Approved returned 409 (`kyc.not_editable`) for first-save, edit, first-upload, replacement, and removal requests. Before-and-after snapshots of all personal, case, and document rows and stored file bytes matched. The owner could still reopen the case and download the original file.

**Depends on** [P19](#phase-19)

**Read** [Lifecycle · status and editing table](../application-lifecycle.md#status-and-editing) · [Scenario · Editing or deleting after submission](../acceptance-scenarios.md#scenario-locked-submission)

<a name="phase-21"></a>
### 21. Handle a repeated Submit

Make a retry of an already accepted Submit leave the original case, timestamps, and state intact.

- [x] **Verify** Send the same submit operation twice, including a double-click. Count one case, compare both submission and ready times, and verify neither moved on the retry.

  **Result** On disposable PostgreSQL 18, two concurrent Submit requests and a later retry all returned 204. The database recorded one personal application update and one case; the case and application submission times and the ready-for-review time retained their original values. A non-owner received 404. A retry after approval returned 204 without changing the approved record.

**Depends on** [P19](#phase-19)

**Read** [History and retries · repeat Submit sentence](../application-lifecycle.md#rule-retry-time) · [Scenario · Duplicate submit or approval](../acceptance-scenarios.md#scenario-double-submit)

<a name="phase-22"></a>
### 22. Wire applicant Submit and read-only status

Add Submit to the Collector UI, render validation errors beside their fields, and display Pending review after a successful submission.

- [ ] **Verify** With the back missing, click Submit and confirm the other inputs survive. Add the back and submit. After refresh, the pending application can be read and its upload and edit controls are unavailable.

**Depends on** [P16](02-attach-personal-evidence.md#phase-16), [P17](#phase-17), [P19](#phase-19), [P20](#phase-20), [P21](#phase-21)

**Read** [Saving files · step 3, submission validation](../forms-and-documents.md#rule-required) · [Scenario · Missing field or document](../acceptance-scenarios.md#scenario-incomplete-draft) · [Scenario · Editing or deleting after submission](../acceptance-scenarios.md#scenario-locked-submission)

## Milestone check

The Collector can submit successfully, and a failed submission leaves a recoverable draft.

[Previous milestone](02-attach-personal-evidence.md) · [Plan index](../build-plan.md) · [Next milestone](04-review-correct-and-approve-a-collector.md)
