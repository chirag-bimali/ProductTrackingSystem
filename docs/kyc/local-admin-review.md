# Local Admin review

[Back to the KYC guide](README.md)

## What the reviewer sees

List actionable cases assigned to the signed-in Local Admin’s municipality, oldest ready section first, with a stable tie-breaker. Show one row per applicant with the section awaiting a decision. Opening a case neither claims it nor changes its status. Drafts and cases awaiting applicant correction do not belong in the actionable queue.

Show Personal KYC and Business KYC side by side: current fields, document slots and files, section statuses, and all decisions with their reasons, reviewers, dates and municipalities. Compare the citizenship card with the personal fields, and a business document with its business fields. Stack them on narrow screens without losing the selected evidence.

## Which controls are available?

| Case on screen | Reviewer action |
|---|---|
| Initial submission or personal correction awaiting review | Approve or reject **personal** only. The business is visible but locked. |
| Personal approved; business pending | Approve or reject **business**. Personal approval alone does not activate the business. |
| Corrected business reassigned to this municipality | Inspect both sections, including personal documents and all prior decisions. Leave the existing personal approval unchanged and decide the business, or **reject the existing personal approval with a reason**. |
| Personal rejected on transfer | No business decision is available. The owner corrects and resubmits only personal; personal approval releases the preserved business back to review. |
| Business approved | Onboarding is complete. This workflow offers no post-completion reversal. |

Require a nonblank reason for each rejection. Show the reason beside the current evidence on resubmission. Leaving a prior approval unchanged does not append another approval. The same or another authorized Local Admin in the assigned municipality can continue with the next eligible section.

## Transfer and stale screens

Assignment changes on **resubmission**, not while the owner is editing an address. The new municipality can open the full case and its current files; the former municipality cannot continue reviewing it by using an old screen or file link. Historical decisions keep the municipality that made them.

Bind every decision to the case assignment and the section/version the reviewer opened. If one reviewer rejects the prior personal approval while another tries to approve the business, only one action can succeed. Return the saved outcome or require refresh; do not create contradictory decisions or a business with an unapproved owner.
