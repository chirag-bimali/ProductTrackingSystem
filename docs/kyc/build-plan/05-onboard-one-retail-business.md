# E. Onboard one retail business

[Build plan and verification instructions](../build-plan.md) · P38–P56

Start with distinct sample PANs. The shared-PAN and shop-location policy is deferred. Use the existing database for seeding and transaction checks.

<a name="phase-38"></a>
### 38. Supply the Retailer role on existing installations

Extend the role catalogue and idempotent seeding for Retailer. Use a fixture with existing seeded roles as well as an empty installation.

- [ ] **Verify** Run seeding twice on each fixture. Both have exactly one Retailer role, and existing roles and assignments are preserved.

**Depends on** Existing PTS solution only.

**Read** [Project structure · role seeding paragraph](../implementation.md#rule-seed) · [Ownership · fixed business role](../README.md#rule-fixed)

<a name="phase-39"></a>
### 39. Derive the allowed business type on the server

Resolve Retail from the authenticated fixed business role. Validate the account’s applicable business role before creating or submitting a business application.

- [ ] **Verify** For a Retailer, try requesting Farm and using a different owner ID. The server cannot create a farm or assign another owner. An ambiguous business-role fixture cannot silently select a type.

**Depends on** [P38](#phase-38)

**Read** [Ownership · fixed business role](../README.md#rule-fixed) · [Constraints · server-side role mapping](../domain-model.md#rule-role-check) · [HTTP surface · authenticated actor paragraph](../implementation.md#rule-authority)

<a name="phase-40"></a>
### 40. Store a business draft owned from the start

Add the business application and case link, then extend SaveKycDraft for one retail business. Use the existing personal application when present.

- [ ] **Verify** Save an incomplete retail draft twice. Get one business ID with Maya as owner, one matching case and one personal application. Try to pair two different owners and confirm persistence or the write path refuses it.

**Depends on** [P02](01-save-and-reopen-a-collector-draft.md#phase-02), [P39](#phase-39)

**Read** [Relationships · case ownership paragraph](../domain-model.md#rule-case-shape) · [Constraints · matching owners](../domain-model.md#rule-ownership-match) · [Commands · SaveKycDraft row](../implementation.md#rule-draft)

<a name="phase-41"></a>
### 41. Discard only an unsubmitted business draft

Implement DiscardKycDraft. Keep the personal record and unrelated drafts and cases. Restrict deletion to an unsubmitted business draft.

- [ ] **Verify** Make two business drafts, discard one, and count one remaining business draft and the original personal record. Directly try deletion on a submitted fixture and confirm the case survives.

**Depends on** [P40](#phase-40)

**Read** [Scenario · Discarding one unsubmitted shop](../acceptance-scenarios.md#scenario-discard-draft) · [Scenario · Editing or deleting after submission](../acceptance-scenarios.md#scenario-locked-submission)

<a name="phase-42"></a>
### 42. Validate the retail form

Add the Retail requirement definition for name, address, PAN and registration number, with PAN and registration document slots. Keep draft fields optional.

- [ ] **Verify** At the validator boundary start with a complete retail form. Remove each required field or file in turn. Submit identifies the specific omission. Save draft still succeeds with it missing.

**Depends on** [P40](#phase-40)

**Read** [Business form · Retail row](../forms-and-documents.md#rule-retail) · [Scenario · Missing field or document](../acceptance-scenarios.md#scenario-incomplete-draft)

<a name="phase-43"></a>
### 43. Accept a single-page business image

Extend the existing upload policy and ownership checks to PAN and registration image slots. Store one current file in each slot.

- [ ] **Verify** Upload a PAN JPG and registration PNG. Each is retrievable under its own slot and business. A file one byte above the image maximum is refused without clearing the other slot.

**Depends on** [P10](02-attach-personal-evidence.md#phase-10), [P11](02-attach-personal-evidence.md#phase-11), [P40](#phase-40)

**Read** [Scenario · Single-page business evidence](../acceptance-scenarios.md#scenario-one-page) · [File slots · limit and units sentences](../forms-and-documents.md#rule-limits) · [Related records · KycDocument row](../domain-model.md#rule-owned-file)

<a name="phase-44"></a>
### 44. Accept a multi-page certificate as one PDF

Extend the slot policy for multi-page business documents. Use one PDF per certificate and the agreed 15 MB maximum.

- [ ] **Verify** Upload an ordered two-page registration PDF at the limit. Retrieve the same file with both pages in order. A PDF one byte over fails. Run the personal-slot PDF check again and confirm it still rejects the file.

**Depends on** [P43](#phase-43)

**Read** [Scenario · Multi-page business evidence](../acceptance-scenarios.md#scenario-multi-page) · [Scenario · Exact file-size boundaries](../acceptance-scenarios.md#scenario-size-boundary) · [Scenario · PDF in an identity slot](../acceptance-scenarios.md#scenario-identity-pdf)

<a name="phase-45"></a>
### 45. Render the business owner’s draft form

Add the retail step to the same onboarding flow and support saving, resuming, uploading and discarding that shop draft through existing commands.

- [ ] **Verify** Maya completes the personal step, enters a shop name and uploads only PAN. Close and reopen to that case. Add the registration PDF. Switching steps preserves the personal values and the correct business documents.

**Depends on** [P07](01-save-and-reopen-a-collector-draft.md#phase-07), [P40](#phase-40), [P41](#phase-41), [P42](#phase-42), [P43](#phase-43), [P44](#phase-44)

**Read** [Applicant UI · multi-step form sentence](../implementation.md#rule-wizard) · [First onboarding · Save again row](../application-lifecycle.md#rule-save-again) · [Forms · business field matrix](../forms-and-documents.md#business-form)

<a name="phase-46"></a>
### 46. Submit the first owner case together

Extend SubmitKyc with one transaction for the owner’s personal and business applications. Route both using the business address, recording separate submission and eligibility times.

- [ ] **Verify** Submit a Kathmandu resident’s Lalitpur shop. Personal becomes pending in Lalitpur and business waits. A missing certificate leaves both as drafts. A direct edit of the waiting business is refused. Retry a successful submit and verify its IDs and timestamps stay the same.

**Depends on** [P17](03-submit-a-collector-application.md#phase-17), [P18](03-submit-a-collector-application.md#phase-18), [P40](#phase-40), [P42](#phase-42), [P43](#phase-43), [P44](#phase-44)

**Read** [First onboarding · first-time business owner row](../application-lifecycle.md#rule-first-owner) · [Concurrent writes · initial submit row](../implementation.md#rule-first-tx) · [Scenario · Duplicate submit or approval](../acceptance-scenarios.md#scenario-double-submit)

<a name="phase-47"></a>
### 47. Keep a second business out until personal approval

Serialize the owner’s first-business submission rule, including submissions from two distinct drafts at the same time.

- [ ] **Verify** Submit two complete shop drafts concurrently for one owner who lacks personal approval. Only one case can begin review. The other draft remains recoverable and retrying it before approval is refused.

**Depends on** [P46](#phase-46)

**Read** [Constraints · concurrent first-business submissions](../domain-model.md#rule-concurrent-second) · [Scenario · Second business before personal approval](../acceptance-scenarios.md#scenario-second-before-approval)

<a name="phase-48"></a>
### 48. Leave the business waiting on personal rejection

Apply personal rejection and correction to business-owner cases. Keep the business submission unchanged while correcting personal details.

- [ ] **Verify** Reject the identity, fix a personal field and resubmit. Compare the business ID, files and waiting status before and after. A corrected home address still routes this owner’s personal review using the business address.

**Depends on** [P29](04-review-correct-and-approve-a-collector.md#phase-29), [P32](04-review-correct-and-approve-a-collector.md#phase-32), [P46](#phase-46)

**Read** [Scenario · Personal rejection while business waits](../acceptance-scenarios.md#scenario-identity-rejected) · [Corrections · Collector and owner routing paragraph](../application-lifecycle.md#rule-collector-correction)

<a name="phase-49"></a>
### 49. Release the waiting business on personal approval

On identity approval move the waiting business to PendingReview in the same transaction and set its ready time at release.

- [ ] **Verify** Submit Monday, reject and correct the identity, then approve it Friday with a controlled clock. The business retains its original SubmittedAt and first becomes ready Friday. Both personal decisions remain in history.

**Depends on** [P30](04-review-correct-and-approve-a-collector.md#phase-30), [P46](#phase-46)

**Read** [Scenario · Personal approval after correction](../acceptance-scenarios.md#scenario-identity-corrected) · [Common fields · ReadyForReviewAt row](../domain-model.md#rule-ready-time)

<a name="phase-50"></a>
### 50. Create one business on approval

Extend ApproveKyc to persist the approved business, its owner, the unique source application, and one approval decision in a transaction.

- [ ] **Verify** Approve Maya Retail, then resend the approval. Verify one Business, one business approval history entry, matching owner and source IDs, and approved status. The personal approval stays intact.

**Depends on** [P31](04-review-correct-and-approve-a-collector.md#phase-31), [P49](#phase-49)

**Read** [Related records · Business row](../domain-model.md#rule-business-entity) · [Concurrent writes · business creation row](../implementation.md#rule-create-tx) · [Scenario · Duplicate submit or approval](../acceptance-scenarios.md#scenario-double-submit)

<a name="phase-51"></a>
### 51. Prove business creation rolls back on failure

Exercise business approval with a controlled database write failure while creating the Business record.

- [ ] **Verify** After failure, query in a fresh context. The business application is still pending, and no Business or approval history row exists. Remove the failure and retry, producing exactly one of each.

**Depends on** [P50](#phase-50)

**Read** [Scenario · Business creation failure and retry](../acceptance-scenarios.md#scenario-rollback) · [Concurrent writes · business creation row](../implementation.md#rule-create-tx)

<a name="phase-52"></a>
### 52. Reject a business independently

Extend RejectKyc to the selected business application only and store the reason with that application and municipality.

- [ ] **Verify** Reject Maya Retail for a blurry certificate. Her personal application remains approved, no business exists for the rejected application, and she can edit business fields and files only. Trying to switch her role to Farm still fails.

**Depends on** [P29](04-review-correct-and-approve-a-collector.md#phase-29), [P49](#phase-49)

**Read** [First onboarding · business rejection row](../application-lifecycle.md#rule-business-reject) · [Scenario · Role after business rejection](../acceptance-scenarios.md#scenario-rejected-fixed-role)

<a name="phase-53"></a>
### 53. Resubmit the corrected business

Reuse SubmitKyc for business correction. Keep the application and case IDs and retain its current unmodified uploads and all previous review decisions.

- [ ] **Verify** Replace only registration, save, then resubmit. A different municipal admin sees the earlier reason beside the new certificate. PAN remains the original file. A stale page cannot approve the corrected form.

**Depends on** [P14](02-attach-personal-evidence.md#phase-14), [P32](04-review-correct-and-approve-a-collector.md#phase-32), [P52](#phase-52)

**Read** [Scenario · Blurry registration certificate](../acceptance-scenarios.md#scenario-business-correction) · [Scenario · Previous reason beside current files](../acceptance-scenarios.md#scenario-previous-reason) · [Corrections · step 2, when saving becomes resubmission](../application-lifecycle.md#rule-resubmit)

<a name="phase-54"></a>
### 54. Reassign a corrected business address

Resolve the municipality from the corrected business location when resubmitted and preserve the earlier decision’s municipality.

- [ ] **Verify** Reject in Kathmandu, change the business address to Lalitpur and save. On resubmission it appears only in Lalitpur’s queue. Its rejection still reports Kathmandu and its personal approval is retained.

**Depends on** [P53](#phase-53)

**Read** [Corrections · step 3, corrected address](../application-lifecycle.md#rule-reroute) · [Scenario · Correcting the business municipality](../acceptance-scenarios.md#scenario-address-correction)

<a name="phase-55"></a>
### 55. Show both applications on one review screen

Extend applicant detail and the admin screen with a waiting business panel and decisions bound to the selected application ID and version.

- [ ] **Verify** Open a new owner case. Approve identity. Business actions unlock in place, and the same or another local admin can review it. Rejecting or approving from the business panel acts on that business alone.

**Depends on** [P34](04-review-correct-and-approve-a-collector.md#phase-34), [P49](#phase-49), [P50](#phase-50), [P52](#phase-52)

**Read** [Admin review · two-panel wireframe](../local-admin-review.md#one-applicant-two-panels) · [Scenario · Continue to business review on the same screen](../acceptance-scenarios.md#scenario-same-screen)

<a name="phase-56"></a>
### 56. Compare the business form with its evidence

Present the selected business’s fields and image or multi-page PDF together. Keep the applicant and business selected when switching documents.

- [ ] **Verify** Open PAN and then registration for Maya Retail. Check that the matching fields stay visible, both PDF pages are accessible, and the same application is selected after switching on a narrow screen.

**Depends on** [P25](04-review-correct-and-approve-a-collector.md#phase-25), [P44](#phase-44), [P55](#phase-55)

**Read** [Two panels · narrow-screen paragraph](../local-admin-review.md#rule-mobile) · [Scenario · Multi-page business evidence](../acceptance-scenarios.md#scenario-multi-page)

## Milestone check

Run one retail case from first draft through personal approval, business rejection, correction, and business approval. Confirm one Business and separate personal and business histories.

[Previous milestone](04-review-correct-and-approve-a-collector.md) · [Plan index](../build-plan.md) · [Next milestone](06-review-multiple-businesses-independently.md)
