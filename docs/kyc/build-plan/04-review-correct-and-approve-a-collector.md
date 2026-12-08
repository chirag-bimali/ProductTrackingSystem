# D. Review, correct, and approve a Collector

[Build plan and verification instructions](../build-plan.md) · P23–P37

Use two local admins assigned to Kathmandu and one assigned to Lalitpur. Save the review version returned on each detail read.

<a name="phase-23"></a>
### 23. Read a municipality’s pending queue

Implement the first GetReviewQueue projection for Collectors. Resolve the reviewer municipality from the signed-in LocalAdmin assignment.

- [x] **Verify** Create a pending Collector in each municipality and a draft in Kathmandu. Kathmandu’s admin sees only the Kathmandu pending person. An applicant account cannot read the queue.

  **Result** On disposable PostgreSQL 18, the Kathmandu and Lalitpur queues each returned only their own pending Collector. The Kathmandu draft was absent, and a Collector received HTTP 403.

**Depends on** [P19](03-submit-a-collector-application.md#phase-19)

**Read** [Queue · step 1, eligibility](../local-admin-review.md#rule-queue-filter) · [Queue · step 5, read scope](../local-admin-review.md#rule-queue-access) · [HTTP surface · authenticated actor paragraph](../implementation.md#rule-authority)

<a name="phase-24"></a>
### 24. Open a Collector without claiming the review

Return GetApplicantReview with editable-action eligibility, current version, and allowed file references. Opening it is a read.

- [x] **Verify** Two Kathmandu admins open the same Collector. Both receive the same pending version and no history row is created. A Lalitpur admin cannot read those details by supplying Hari’s ID.

  **Result** Two Kathmandu admins received identical details, action flags, document IDs and the current PostgreSQL row version. The reads made no changes to the case, application or documents and did not create a review decision. The Lalitpur admin received 404 for Hari; a Collector received 403. File storage keys were not returned.

**Depends on** [P23](#phase-23)

**Read** [Queries · GetApplicantReview row](../implementation.md#rule-detail-read) · [Scenario · Two admins open the same application](../acceptance-scenarios.md#scenario-opening-review) · [Common fields · Version row](../domain-model.md#rule-version)

<a name="phase-25"></a>
### 25. Read original evidence as the assigned reviewer

Add the reviewer branch to the protected document read. Scope it to the case assigned for personal review.

- [x] **Verify** Kathmandu’s admin opens Hari’s front image. Another municipality and an unrelated owner request the same file ID and receive no bytes.

  **Result** On disposable PostgreSQL 18, Hari and the Kathmandu LocalAdmin downloaded the original JPEG byte for byte. The Lalitpur admin and an unrelated Collector received 404 for the same ID, and an unsigned request received 401. The reviewer also received 404 when the application was Draft, Approved, or Rejected; Hari retained access.

**Depends on** [P12](02-attach-personal-evidence.md#phase-12), [P24](#phase-24)

**Read** [Queries · open document row](../implementation.md#rule-file-read) · [Queue · step 5, read scope](../local-admin-review.md#rule-queue-access)

<a name="phase-26"></a>
### 26. Render the person-first Collector queue

Display each eligible Collector once with an Open review action. Opening a Collector shows the personal panel only.

- [ ] **Verify** Open Hari from the list and return. His row is still pending and the detail screen contains his identity fields with no business panel.

**Depends on** [P23](#phase-23), [P24](#phase-24)

**Read** [Admin review · two-panel wireframe](../local-admin-review.md#one-applicant-two-panels) · [Scenario · Two admins open the same application](../acceptance-scenarios.md#scenario-opening-review)

<a name="phase-27"></a>
### 27. Compare both sides of the card with the form

Show the selected citizenship image alongside the entered name, birth date and number. Keep the person and form selected when switching sides.

- [ ] **Verify** As the assigned admin, switch from front to back. The image changes while Hari’s entered fields remain visible. On a narrow viewport both are readable in the same review.

**Depends on** [P25](#phase-25), [P26](#phase-26)

**Read** [Scenario · Compare citizenship image with personal fields](../acceptance-scenarios.md#scenario-card-compare) · [Admin review · two-panel wireframe](../local-admin-review.md#one-applicant-two-panels)

<a name="phase-28"></a>
### 28. Persist a review decision record

Add the append-only decision record and mapping for an application, decision, reviewer, municipality, reason and timestamp. Validate the reviewed application link.

- [x] **Verify** Round-trip a rejection, then append a later approval for the same personal ID. Read both in order with their distinct reviewers and original municipalities. A history entry with no owning application is refused.

  **Result** On disposable PostgreSQL 18, a rejection and a later approval for one personal application retained their original reviewers, municipalities, reason and dates, even after the first reviewer changed municipality. The database refused missing or nonexistent application links, blank rejection reasons, invalid decisions, and attempts to update, delete or truncate history. The local migration applied, rolled back and reapplied successfully.

**Depends on** [P02](01-save-and-reopen-a-collector-draft.md#phase-02)

**Read** [Related records · KycReviewHistory row](../domain-model.md#rule-history) · [History and retries · same-application rule](../application-lifecycle.md#rule-no-old-files)

<a name="phase-29"></a>
### 29. Reject personal KYC with a reason

Implement RejectKyc for an assigned, pending personal application with an expected version. Save the status, nonblank reason and history together, releasing the number as part of rejection.

- [x] **Verify** Reject a blank reason and a request from the wrong municipality without writing history. Reject as the assigned admin with a reason. Verify one decision, the owner can edit, and another account can now reserve the number.

  **Result** On disposable PostgreSQL 18, a blank reason returned 400, an unrelated municipality 404, a stale version 409, and an applicant 403. None wrote history. A forced history-write failure also left the application pending at its original version. The assigned admin then rejected it (204), recording one decision. A retry returned 409. The owner edited the rejected application, and another owner successfully submitted with the released citizenship number.

**Depends on** [P18](03-submit-a-collector-application.md#phase-18), [P24](#phase-24), [P28](#phase-28)

**Read** [Concurrent writes · review transaction row](../implementation.md#rule-decision-tx) · [Scenario · Release and recheck after rejection](../acceptance-scenarios.md#scenario-released-number)

<a name="phase-30"></a>
### 30. Approve personal KYC for a Collector

Implement the separate ApproveKyc handler. Persist approval and one history entry while maintaining the citizenship reservation.

- [x] **Verify** Approve a pending Collector. Verify the actor, decision time and municipality, one approved personal application, zero businesses, and the same number blocked for a different account.

  **Result** On disposable PostgreSQL 18, the assigned LocalAdmin received 204. The Collector left the pending queue with one approved personal application, no business link, and one approval history entry with the admin, municipality and decision time. Another owner's submission with the same citizenship number returned 409. Wrong-role, wrong-municipality, stale-version and repeated approval requests created no additional decision.

**Depends on** [P18](03-submit-a-collector-application.md#phase-18), [P24](#phase-24), [P28](#phase-28)

**Read** [Scenario · Collector’s home municipality](../acceptance-scenarios.md#scenario-collector-submit) · [Scenario · Reservation after approval](../acceptance-scenarios.md#scenario-approved-number) · [Concurrent writes · review transaction row](../implementation.md#rule-decision-tx)

<a name="phase-31"></a>
### 31. Settle competing reviews once

Condition both decision writes on the current version, municipality and pending state. Return the winning outcome or a refresh conflict to the losing caller.

- [x] **Verify** Load one version in two admin sessions. Race approval and rejection from a synchronization point. Either outcome may win. Exactly one status transition and one decision entry commit.

  **Result** On disposable PostgreSQL 18, two Kathmandu admins opened the same pending version. A third transaction held the application row until both HTTP decision requests were waiting on the lock. After release, approval returned 204 and rejection returned 409 (`kyc.review_changed`). A database trigger counted exactly one transition from PendingReview to Approved. Review history contained only the winning approval, with its reviewer, municipality and application ID.

**Depends on** [P29](#phase-29), [P30](#phase-30)

**Read** [Scenario · Two admins try to decide](../acceptance-scenarios.md#scenario-review-race) · [Common fields · Version row](../domain-model.md#rule-version) · [Concurrent writes · review transaction row](../implementation.md#rule-decision-tx)

<a name="phase-32"></a>
### 32. Correct and resubmit personal KYC

Reuse SubmitKyc on a rejected personal application. Revalidate fields and citizenship availability, update routing on submission, and append future decisions to the same application.

- [x] **Verify** Reject Hari’s identity, move his home municipality, replace one photo and save. Only after Resubmit does the case enter the new queue. IDs and the first decision stay intact. Repeat with a number someone else has since reserved and confirm resubmission fails.

  **Result** On disposable PostgreSQL 18, Hari corrected his home municipality and replaced his photo after rejection. Neither edit returned him to a queue. Resubmission rejected a mismatched ward (400) and another owner’s reserved number (409), without changing the rejection, routing, or submission times. After correction, Submit returned 204 and placed the same application in Lalitpur’s queue. The case, application and document IDs and first case submission time stayed unchanged; the personal submission and ready times advanced. The Lalitpur admin downloaded the replacement photo and approved the application, appending a second decision without modifying the Kathmandu rejection.

**Depends on** [P14](02-attach-personal-evidence.md#phase-14), [P19](03-submit-a-collector-application.md#phase-19), [P29](#phase-29)

**Read** [Corrections · Collector and owner routing paragraph](../application-lifecycle.md#rule-collector-correction) · [Scenario · Release and recheck after rejection](../acceptance-scenarios.md#scenario-released-number) · [History and retries · same-application rule](../application-lifecycle.md#rule-no-old-files)

<a name="phase-33"></a>
### 33. Reject a stale decision after resubmission

Carry the expected review version across the API boundary and advance it before a corrected application re-enters review.

- [x] **Verify** Ram opens version 1. Sita rejects it. Hari resubmits to the same municipality. Ram’s version 1 approval fails even though the application is pending again. Reloading lets Ram decide the corrected version.

  **Result** On PostgreSQL 18, Ram opened version 770. Sita rejected it, then Hari corrected his address and resubmitted to the same municipality. Ram’s approval using 770 returned 409 (`kyc.review_changed`); the rejection remained the only history entry. Reloading showed the corrected address, pending status and version 776. Approval using 776 returned 204 and added the second history entry. These version numbers are specific to this run.

**Depends on** [P31](#phase-31), [P32](#phase-32)

**Read** [Scenario · Stale action after resubmission](../acceptance-scenarios.md#scenario-stale-resubmission) · [Common fields · Version row](../domain-model.md#rule-version)

<a name="phase-34"></a>
### 34. Wire the admin’s two decision controls

Add independent Approve and Reject actions on the personal panel. Reject prompts for a reason. Refresh the queue and show a stale-result message when needed.

- [ ] **Verify** Save a rejection with a reason from the browser. Hari leaves the queue. A second browser showing the old version displays the saved outcome or requests reload without adding history.

**Depends on** [P26](#phase-26), [P29](#phase-29), [P30](#phase-30), [P31](#phase-31)

**Read** [Scenario · Two admins try to decide](../acceptance-scenarios.md#scenario-review-race) · [Scenario · Last review for a person](../acceptance-scenarios.md#scenario-empty-queue)

<a name="phase-35"></a>
### 35. Show the applicant their correction path

Display the saved rejection reason, reopen the rejected application, and bind Resubmit to the same submit handler.

Backend: `GET /api/kyc/me` includes `rejectionReason` for a rejected personal application. It returns the most recent rejection reason for that application and returns null for other statuses. Corrections use the existing edit, document and submit endpoints. The browser check remains open.

- [ ] **Verify** From the applicant UI, fix only the citizenship back. Save and refresh, then resubmit. The front and photo survive, the personal ID is unchanged, and the form becomes read-only again.

**Depends on** [P22](03-submit-a-collector-application.md#phase-22), [P32](#phase-32)

**Read** [Corrections · step 2, when saving becomes resubmission](../application-lifecycle.md#rule-resubmit) · [History and retries · same-application rule](../application-lifecycle.md#rule-no-old-files) · [Scenario · Empty slot after removing a file](../acceptance-scenarios.md#scenario-remove-file)

<a name="phase-36"></a>
### 36. Show the prior reason to the next reviewer

In a resubmitted detail view, place the last rejection reason next to the current evidence.

Backend: `GET /api/kycreview/applicants/{userId}` returns `previousRejectionReason` alongside the current document list. It is null on the first review. After resubmission, the currently assigned reviewer can read the last rejection reason even if a different admin recorded it. Reading the detail does not change history.

- [ ] **Verify** As a different assigned admin, open Hari’s corrected application and see the old reason beside the new back image. Reading history still returns the original reviewer and time.

**Depends on** [P27](#phase-27), [P32](#phase-32)

**Read** [Correction review · step 4, previous reason](../local-admin-review.md#rule-reason-display) · [Scenario · Previous reason beside current files](../acceptance-scenarios.md#scenario-previous-reason)

<a name="phase-37"></a>
### 37. Apply the Collector access rule

Use approved personal KYC when checking a Collector’s access to a feature requiring approval. Keep authentication, the profile and KYC available while pending.

- [ ] **Verify** Exercise the same protected operation or its authorization policy before and after approval as Hari. Access changes only after approval. Recheck a Customer’s existing role-appropriate access without creating a KYC case.

**Depends on** [P30](#phase-30)

**Read** [Ownership · sign-in and access paragraph](../README.md#rule-kyc-gate) · [Routing · Customer exemption sentence](../README.md#rule-exempt)

## Milestone check

Run the Collector journey in the applicant and admin UIs. Reject once, replace the back, resubmit, and approve. Keep the same case ID, three current files, two decisions, and zero businesses.

[Previous milestone](03-submit-a-collector-application.md) · [Plan index](../build-plan.md) · [Next milestone](05-onboard-one-retail-business.md)
