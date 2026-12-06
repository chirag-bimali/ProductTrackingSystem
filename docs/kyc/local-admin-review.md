# Local admin review

[Back to the KYC guide](README.md)

The local admin starts with a list of **people**. Opening Maya’s name keeps her personal details and the businesses assigned to this municipality together. Decisions still belong to individual applications. Opening a person initiates work on the screen without claiming a case or changing the application status.

## Queue and ordering

1. <a name="rule-queue-filter"></a>Find applications in `PendingReview` assigned to the signed-in admin’s municipality. A waiting business has no actionable review yet.
2. <a name="rule-queue-group"></a>Group eligible applications by owner. One owner appears once even when two of their businesses are ready.
3. <a name="rule-queue-sort"></a>Use the earliest `ReadyForReviewAt` among each owner’s eligible applications. Sort people oldest first. A second application does not push the older one to the back. Use a stable tie-breaker when two timestamps match.
4. <a name="rule-queue-update"></a>After a decision, recompute eligibility. If another application for that person is ready, retain the row and update its count and ordering. If none is ready, remove the person from the waiting list.
5. <a name="rule-queue-access"></a>An applicant’s draft, a rejected case awaiting correction, or an unrelated municipality’s case must not appear as an actionable review. Apply the same access rules to details and files as to the queue.

### Example queue in Kathmandu

~~~text
People awaiting KYC review

Applicant        Ready to review                     Action
Maya Shrestha    Personal KYC                        Open review
Hari Thapa       Personal KYC · Collector             Open review
~~~

Maya’s business card can show that it is waiting once the admin opens her case. It contributes zero to the count of ready business applications until her personal KYC is approved.

## One applicant, two panels

~~~text
Maya Shrestha · Retailer

Personal KYC                         Business KYC · Maya Retail
Pending review                       Waiting for personal approval
Legal name, date of birth            Business name and address
Citizenship number, home address     PAN and registration number
Citizenship front/back, photo        PAN and registration certificates

[Approve identity] [Reject]          Waiting for personal approval
~~~

- Opening a citizenship image shows the front or back beside the name, date of birth, and citizenship number the applicant entered. Keep the form visible while the admin compares it with the document.
- After **Approve identity**, the personal panel shows Approved. The business panel on the same screen becomes actionable. The admin can continue with the shop immediately or return to the list. Another authorized local admin can finish it.
- <a name="rule-mobile"></a>When comparing business evidence, show the selected business’s fields beside its document. On narrow screens the same information can stack in reading order. Preserve the selected applicant and business when a document is opened.
- A Collector gets the personal panel only. Personal approval completes the review.
- <a name="rule-scope-photos"></a>A later business in another municipality can reuse the existing identity approval. Its reviewer sees **Personal KYC approved** and that business’s documents. The original citizenship photos stay with the original personal review. Enforce this on file reads as well as in the UI.

## Two businesses under one person

Maya Retail and Maya Stationery are two separately registered retail businesses in the same municipality. Each has one address. These records represent separate business applications.

~~~text
Maya Shrestha · Personal KYC approved
  Maya Retail       Pending review     [Review]
  Maya Stationery   Pending review     [Review]
~~~

Opening Maya Retail shows its address, PAN, registration number, and its own files. Approving it creates Maya Retail and saves one decision on that application. Her expanded row then shows Maya Retail as Approved and Maya Stationery as Pending review. Either business can be reviewed first when both are eligible. If both are settled, Maya drops out of the pending queue. A business in a different municipality appears only to that municipality’s reviewers.

## Rejecting and reviewing a correction

1. The admin chooses **Reject** on one panel and enters a reason, for example “The back of the citizenship card is too blurry to read.”
2. Save that reason with the admin, time, application, and deciding municipality. The applicant sees it when they open the rejected application.
3. A corrected resubmission goes into the assigned municipality’s queue. The prior reviewer has no special claim to it.
4. <a name="rule-reason-display"></a>Show the previous rejection reason beside the **current** documents. A reviewer can check the corrected citizenship image without requiring the applicant to upload the front or personal photo again.
5. If a corrected business address changes municipality, the new admin sees the earlier business rejection reason needed for review. Keep the earlier decision’s municipality in history.

## If two admins review at once

Sita and Ram open the same version of Maya’s shop application. Sita approves it first. PTS records her decision and creates the business. If Ram then clicks Reject, show the saved outcome and ask him to reload. His stale action creates no second decision. If Sita had rejected it and Maya had already resubmitted by the time Ram clicked, he would still need to reopen the corrected application before deciding.

The server enforces the rule even when both pages still show enabled controls. See [Concurrent writes and retries](implementation.md#concurrent-writes-and-retries).
