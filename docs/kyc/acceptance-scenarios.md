# Acceptance scenarios

[Back to the KYC guide](README.md)

These scenarios describe expected behavior for a future build. The locations, names, and record labels are examples.

## Applicant paths

| Scenario | Action | Expected result |
|---|---|---|
| <a name="scenario-collector-submit"></a>Collector with home address in Kathmandu, Ward 10 | Submit complete personal KYC | A personal-only case goes to Kathmandu. Personal approval completes onboarding. |
| <a name="scenario-farmer-route"></a>Farmer lives in Kathmandu and farms in Lalitpur | Submit personal and farm forms together | Lalitpur reviews both applications sequentially. The farm waits for personal approval. |
| <a name="scenario-second-before-approval"></a>Retailer with a pending, unapproved identity | Try to submit a second retail business | The second business submission waits until personal KYC is approved. |
| <a name="scenario-second-after-approval"></a>Retailer with approved identity and first shop still pending | Submit another retail business | Only the new business enters review. It receives its own case and application ID. |
| <a name="scenario-rejected-fixed-role"></a>Retailer with a rejected business | Try to apply as a farmer | The fixed role still permits only Retail. Rejection does not unlock Farm. |
| <a name="scenario-approved-access"></a>Retailer with an approved shop and another rejected shop | Use the approved shop | Access to the approved shop continues. The rejected shop remains editable for correction. |
| <a name="scenario-discard-draft"></a>Returning applicant with an unsubmitted shop draft | Discard this draft | The shop draft is removed. The applicant’s personal KYC and other business cases survive. |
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
| <a name="scenario-business-type-missing"></a>Submit a Factory or Farm application without its type | Identify the missing free-text type. A farm uses land ownership proof. A factory uses PAN and registration certificates. |
| <a name="scenario-concurrent-number"></a>Two accounts save drafts using the same citizenship number | Both may save. On Submit only one account can reserve that number, even if the requests arrive together. |
| <a name="scenario-released-number"></a>The reserving identity is rejected | Another account may submit the number. The first applicant’s resubmission must check it again. |
| <a name="scenario-approved-number"></a>The reserving identity is approved | The number remains reserved against other accounts. Its owner can reuse that approved identity. |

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

## Queue and document access

| Scenario | Expected result |
|---|---|
| <a name="scenario-two-businesses"></a>Maya has two eligible retail businesses in Kathmandu | One person row expands to both businesses. Approving Maya Retail leaves Maya Stationery pending. |
| <a name="scenario-restricted-municipalities"></a>Maya has cases in Kathmandu and Lalitpur | Each municipality sees only its own cases and eligible business documents. |
| <a name="scenario-reused-evidence"></a>A new municipality reviews a business using a previously approved identity | Show the personal approval status. A request for the original citizenship photos is denied for that business review. |
| <a name="scenario-same-screen"></a>Personal approval happens while the admin is looking at the two-panel review | The business can be reviewed on the same screen. Either the same or another authorized admin may decide it. |
| <a name="scenario-card-compare"></a>The admin opens the citizenship front or back | The image and entered personal fields can be compared side by side. |
| <a name="scenario-queue-reorder"></a>Maya has eligible applications waiting since Monday and Thursday. Hari has one waiting since Tuesday. | Maya appears first. If her Monday application is settled, Hari then appears before Maya’s remaining Thursday application. |
| <a name="scenario-empty-queue"></a>The admin completes the last outstanding review for a person | The person leaves the pending queue. Saved decisions remain available within the appropriate scope. |
