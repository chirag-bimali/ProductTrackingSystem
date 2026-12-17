# Acceptance scenarios

[Back to the KYC guide](README.md)

These are expected outcomes for [KYC V1](README.md). Use them to verify the [build plan](build-plan.md). The locations, names and record labels are examples.

## Applicant paths

| Scenario | Action | Expected result |
|---|---|---|
| Independent collector | Submit Personal KYC without a business | The home municipality reviews it. The collector can track status before approval. Only approval permits collection records, batch creation and dispatch. |
| Business registered in Kathmandu, operating in Bhaktapur | An authorized co-owner selects Factory, Wholesale and Retail for one establishment | Bhaktapur reviews both sections. Business KYC approval creates one `Business`, one `BusinessUnit`, three type assignments and one `FactoryDetails` record. |
| Approved ginger processor | Add turmeric processing within the same activity | The factory type is descriptive. No repeat KYC is needed. |
| Dealer supplying shops or wholesaler | One authorized co-owner applies with both certificates and establishment proof | The Local Admin checks ownership and authority. Other co-owners need not register. |
| Small neighbourhood shop | Submit without either the PAN certificate or the registration certificate | Submission requires both. The same ownership rules apply as for wholesale. |
| Shop selling to consumers and resellers | Select Wholesale and Retail | Collect one name, operating address, GPS pin and establishment proof. Create one unit with two assignments and no `FactoryDetails`. |
| Business Account | Submit with zero units, two units, no types or an unknown type | Require exactly one initial unit with at least one catalogue type. Every nonempty combination of the three supported types is valid. |
| <a name="scenario-farmer-route"></a>Farmer lives in Kathmandu and farms in Lalitpur | Submit personal and farm forms together | Lalitpur reviews both applications sequentially. The farm waits for personal approval. |
| Owner before or after initial approval | Try to add another business | No additional-business onboarding is available. Existing sections and decisions are unchanged. |
| <a name="scenario-rejected-fixed-role"></a>Business Account correcting a Retail application | Change the selected types | Factory and Wholesale are selectable. Farm remains a separate path. |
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
| <a name="scenario-business-type-missing"></a>Submit a unit with Factory selected but no factory description | Require a nonblank factory type, including when other types are selected. A farm separately requires its own free-text type. |
| Check **Same as registered business address**, edit the registered address, then uncheck | The unit address follows edits only while checked. After approval the addresses are independent. |
| Select any unit type and omit the detailed address, GPS or establishment proof | Identify each missing item. Device coordinates and manual map selection are both valid. Neither PAN nor registration certificate replaces the [establishment proof](forms-and-documents.md#first-business-unit). |
| Change Factory + Wholesale to Wholesale in a draft or permitted correction | Preserve shared information and uploads. Confirm removal of the factory description. Resubmission validates the new selection. |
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
| <a name="scenario-rollback"></a>Creating the first unit or its type assignments fails during approval | Roll back the decision, history entry, Business and related unit records. A successful retry creates exactly one of each required record. |
| <a name="scenario-identity-rejected"></a>The first personal application is rejected | Its business remains waiting. The applicant can correct the personal fields or documents and resubmit the same personal application. |
| <a name="scenario-identity-corrected"></a>Personal approval follows that correction | Keep both personal review decisions. The waiting business becomes ready for review. |
| <a name="scenario-business-correction"></a>After a successful Personal correction, the registration certificate is unreadable | The owner can still replace the certificate, retain the PAN file and resubmit the same Business KYC application once. |
| The GPS pin or proof conflicts with the unit’s operating address | Route by the selected operating municipality. The reviewer can return Business KYC with a reason. There is no separate unit decision. |
| A rejected applicant saves changes, fails validation, then successfully resubmits. The Local Admin rejects the same section again. | Only the successful resubmission uses that [section’s allowance](application-lifecycle.md#correcting-and-resubmitting). No further correction is available for that section. Release both business identifiers and preserve the application and decisions. |
| <a name="scenario-address-correction"></a>The rejected owner corrects the unit address to a different municipality | Only successful resubmission transfers the same case. Both correction allowances follow the case without resetting. Earlier decisions retain their original municipality. |
| <a name="scenario-previous-reason"></a>An authorized admin opens a corrected application after resubmission | Show the old rejection reason and current documents. An earlier form snapshot or old blurry image is unnecessary. |
| <a name="scenario-double-submit"></a>Submit is double-clicked, or an approval request is retried | No duplicate case, review decision, business, unit or type assignment is created. |

### Business identifiers

| Scenario | Expected result |
|---|---|
| A factory application holds PAN `123456` and registration number `reg-001`. A retailer enters `123456` and `REG-001`. | The [early check](forms-and-documents.md#business-identifier-conflicts) blocks the rest of Business KYC. Show both conflicts without disclosing the other party. `reg-01` is a different registration number. |
| Two applicants pass the early check, then submit concurrently with the same PAN but different registration numbers | Only one succeeds. The losing applicant’s registration number stays available. The same rule applies when only the registration number matches. |
| The owner corrects a PAN to a number that another business holds | Exclude the owner’s own application, report the conflict and preserve the unused Business correction. A valid pair can be resubmitted. |

### Transferred business correction: both outcomes

Start with a Lalitpur personal approval and a Lalitpur business rejection. Resubmit the same application with a Kathmandu operating address. Use separate copies of that starting case to verify each outcome:

1. **Keep approval.** Kathmandu leaves Personal KYC unchanged and approves the business. No second personal approval is recorded; exactly one business is created.
2. **Reject prior approval.** A blank reason fails without changing either section. A reasoned rejection appends a Kathmandu personal decision, releases the citizenship reservation, and locks the corrected business without losing its documents. If the [correction limit](application-lifecycle.md#correcting-and-resubmitting) permits a personal resubmission, it returns to Kathmandu. Personal approval makes the business eligible again without another business submission. The business must still be approved before onboarding completes.
3. **Audit and concurrency.** Both paths preserve every earlier decision, reason, reviewer, municipality and time. Race business approval against rejection of the prior personal approval: only one succeeds, and a stale screen cannot act on the other outcome.

## Queue and document access

| Scenario | Expected result |
|---|---|
| An applicant edits a rejected Personal or Business KYC section and replaces a document. A Local Admin opens the case and tries a direct file link. | The [review access policy](local-admin-review.md#transfer-and-stale-screens) hides the changes from all Local Admins, including after a failed resubmission. Once resubmission succeeds, only authorized reviewers in the assigned municipality can see the corrections. |
| The same case moves from Lalitpur to Kathmandu on resubmission | Kathmandu can now read both sections and current files. Lalitpur cannot keep using an old case or document link to access the transferred review. |
| An independent collector corrects the home municipality after a rejection | Only successful resubmission transfers review. The previous municipality immediately loses access, including through saved links. The original decision stays in the history. |
| Receiving reviewer inspects the earlier personal approval | The complete personal form, citizenship files, personal photo, current business form and files, and decisions with reasons from both sections are available. |
| <a name="scenario-same-screen"></a>Personal approval happens while the admin is looking at the two-panel review | The business can be reviewed on the same screen. Either the same or another authorized admin may decide it. |
| <a name="scenario-card-compare"></a>The admin opens the citizenship front or back | The image and entered personal fields can be compared side by side. |
| Hari’s personal section has been ready since Tuesday; Maya’s business became ready on Thursday after personal approval | Hari appears first. Waiting business time before personal approval does not count as actionable queue time. |
| <a name="scenario-empty-queue"></a>The admin completes the last outstanding review for a person | The person leaves the pending queue. Saved decisions remain available within the appropriate scope. |
