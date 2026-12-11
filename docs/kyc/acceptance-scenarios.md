# Acceptance scenarios

[Back to the KYC guide](README.md)

These scenarios define the release checks for initial owner onboarding. The locations, names, and record labels are examples.

## Applicant paths

| Scenario | Action | Expected result |
|---|---|---|
| Collector | Sign in and attempt to open, save, upload to or submit onboarding | Sign-in succeeds; application-layer permissions deny onboarding. No KYC case or file is created. No Collector-specific query filter is needed. |
| <a name="scenario-farmer-route"></a>Farmer lives in Kathmandu and farms in Lalitpur | Submit personal and farm forms together | Lalitpur reviews both applications sequentially. The farm waits for personal approval. |
| Owner before or after initial approval | Try to add another business | No additional-business onboarding is available. Existing sections and decisions are unchanged. |
| <a name="scenario-rejected-fixed-role"></a>Retailer with a rejected business | Try to apply as a farmer | The fixed role still permits only Retail. Rejection does not unlock Farm. |
| Owner | Try to operate the initial business | Personal approval alone is insufficient. Access begins only when the initial business is also approved. |
| <a name="scenario-discard-draft"></a>Returning applicant with an unsubmitted shop draft | Discard this draft | The shop draft is removed. The applicant’s personal KYC survives. |
| <a name="scenario-locked-submission"></a>Owner with a submitted application | Try to delete it or change fields during review | The submitted application and its files remain available for review and read-only to the owner. |

## Drafts, values, and uploads

| Scenario | Expected result |
|---|---|
| <a name="scenario-upload-first"></a>First action is a valid citizenship-front upload | A draft and case exist immediately. Returning to the form shows the saved front image. |
| <a name="scenario-failed-first-upload"></a>First action is an invalid or interrupted upload | The UI reports failure. A successful upload is never reported for an unavailable file. |
| <a name="scenario-incomplete-draft"></a>Save with a missing date of birth, missing back photo, or missing business certificate | The draft saves. Submit identifies the outstanding fields or slots. |
| <a name="scenario-remove-file"></a>Remove the wrong photo, save, and return later | Its slot stays empty, and other documents are retained. |
| <a name="scenario-failed-replacement"></a>Replace an image but the upload fails | The last successfully saved file is still available. |
| <a name="scenario-personal-files"></a>Submit valid personal documents | Front and back of citizenship plus a separate personal photo are required. JPG/JPEG and PNG are accepted up to 5 MB each. |
| <a name="scenario-identity-pdf"></a>Upload a PDF into either citizenship slot or the personal photo slot | Reject the upload and identify the accepted image formats. |
| <a name="scenario-one-page"></a>Upload a single-page registration certificate or land ownership paper | Accept its JPG/JPEG or PNG up to 5 MB. |
| <a name="scenario-multi-page"></a>Upload a multiple-page registration certificate or farm land document | Accept one ordered PDF up to 15 MB for that particular document. |
| <a name="scenario-size-boundary"></a>Upload an image over 5 MB or a permitted PDF over 15 MB | Reject that file while preserving other accepted uploads. A file exactly at its permitted limit is accepted. |
| <a name="scenario-business-type-missing"></a>Submit a Factory or Farm application without its type | Identify the missing free-text type. A farm requires exactly one Proof of Land Use (ownership or lease). A factory uses PAN and registration certificates. |
| <a name="scenario-concurrent-number"></a>Two accounts save drafts using the same citizenship number | Both may save. On Submit only one account can reserve that number, even if the requests arrive together. |
| <a name="scenario-released-number"></a>The reserving identity is rejected | Another account may submit the number. The first applicant’s resubmission must check it again. |
| <a name="scenario-approved-number"></a>The reserving identity is approved | The number remains reserved against other accounts. A business rejection or transfer does not release it. |
| Farmer saves a draft without land evidence | Saving succeeds. Initial submission fails until exactly one proof is attached. |
| Farmer submits a Land Lease Agreement instead of a Land Ownership Document | Either kind alone meets the requirement; providing both does not. The reviewer sees the kind and the corresponding file. |
| Farmer replaces an ownership document with a lease and the upload fails | Both the prior kind and file are preserved. Success switches both together. |

## Review and correction

| Scenario | Expected result |
|---|---|
| <a name="scenario-opening-review"></a>Two admins open the same pending application | Status remains `PendingReview`. Neither admin claims or locks the case by opening it. |
| <a name="scenario-review-race"></a>The first admin saves approval and the other tries to reject | Exactly one decision is saved. The other admin sees the current outcome and reloads. |
| <a name="scenario-stale-resubmission"></a>One admin rejects, the applicant resubmits, and the other admin acts on the original screen | The original screen is stale. It cannot decide the corrected application. |
| <a name="scenario-rollback"></a>Business creation fails during approval | Neither approval nor its history entry is committed. A successful retry creates one business and one approval decision. |
| <a name="scenario-identity-rejected"></a>The first personal application is rejected | Its business remains waiting. The applicant can correct the personal fields or documents and resubmit the same personal application. |
| <a name="scenario-identity-corrected"></a>Personal approval follows that correction | Keep both personal review decisions. The waiting business becomes ready for review. |
| <a name="scenario-business-correction"></a>A business is rejected for a blurry registration certificate | The owner replaces that file, retains the PAN file, and resubmits the same business ID. A different municipal admin can review it. |
| <a name="scenario-address-correction"></a>The rejected owner also corrects the business address to a different municipality | On resubmission the new municipality can review. Earlier history still names the municipality that made the rejection. |
| <a name="scenario-previous-reason"></a>An admin opens a corrected application | Show the old rejection reason and current documents. An earlier form snapshot or old blurry image is unnecessary. |
| <a name="scenario-double-submit"></a>Submit is double-clicked, or an approval request is retried | No duplicate case, review decision, or business is created as a result of the retry. |

### Transferred business correction: both outcomes

Start with a Lalitpur personal approval and a Lalitpur business rejection. Resubmit the same business with a Kathmandu address. Use separate copies of that starting case to verify each outcome:

1. **Keep approval.** Kathmandu leaves Personal KYC unchanged and approves the business. No second personal approval is recorded; exactly one business is created.
2. **Reject prior approval.** A blank reason fails without changing either section. A reasoned rejection appends a Kathmandu personal decision, releases the citizenship reservation, and locks the corrected business without losing its documents. Only Personal KYC is editable. Personal resubmission returns to Kathmandu; its approval makes the business eligible again without another business submission. The business must still be approved before onboarding completes.
3. **Audit and concurrency.** Both paths preserve every earlier decision, reason, reviewer, municipality and time. Race business approval against rejection of the prior personal approval: only one succeeds, and a stale screen cannot act on the other outcome.

## Queue and document access

| Scenario | Expected result |
|---|---|
| The same case moves from Lalitpur to Kathmandu on resubmission | Kathmandu can now read both sections and current files. Lalitpur cannot keep using an old case or document link to access the transferred review. |
| Receiving reviewer inspects the earlier personal approval | The complete personal form, citizenship files, personal photo, current business form and files, and decisions with reasons from both sections are available. |
| <a name="scenario-same-screen"></a>Personal approval happens while the admin is looking at the two-panel review | The business can be reviewed on the same screen. Either the same or another authorized admin may decide it. |
| <a name="scenario-card-compare"></a>The admin opens the citizenship front or back | The image and entered personal fields can be compared side by side. |
| Hari’s personal section has been ready since Tuesday; Maya’s business became ready on Thursday after personal approval | Hari appears first. Waiting business time before personal approval does not count as actionable queue time. |
| <a name="scenario-empty-queue"></a>The admin completes the last outstanding review for a person | The person leaves the pending queue. Saved decisions remain available within the appropriate scope. |
