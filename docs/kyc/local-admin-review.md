# Local Admin review

[Back to the KYC guide](README.md)

## What the reviewer sees

List actionable cases assigned to the signed-in Local Admin’s municipality, oldest ready section first, with a stable tie-breaker. Show one row per applicant with the section awaiting a decision. Opening a case neither claims it nor changes its status. Drafts and cases awaiting applicant correction do not belong in the actionable queue.

For initial business onboarding, show Personal KYC and Business KYC side by side: current fields, document slots and files, section statuses, and all decisions with their reasons, reviewers, dates and municipalities. Compare the citizenship card with the personal fields, and a business document with its business fields. Stack them on narrow screens without losing the selected evidence.

## Which controls are available?

| Case on screen | Reviewer action |
|---|---|
| Independent collector awaiting review | Decide **personal** only. Approval activates the collector’s account. There is no business section. |
| Business owner’s initial submission or personal correction awaiting review | Approve or reject **personal** only. The business is visible but locked. |
| Personal approved; business pending | Approve or reject **business**. Personal approval alone does not activate the business. |
| Corrected business reassigned to this municipality | Inspect both sections, including personal documents and all prior decisions. Leave the existing personal approval unchanged and decide the business, or **reject the existing personal approval with a reason**. |
| Personal rejected on transfer | No business decision is available. Only Personal can be corrected, subject to the [V1 resubmission limit](application-lifecycle.md#correcting-and-resubmitting). |
| Business approved | Onboarding is complete. For a Business Account, approval creates the Business and its first Business Unit together. |

Require a nonblank reason for each rejection. Show the reason beside the current evidence on resubmission. Leaving a prior approval unchanged does not append another approval. The same or another authorized Local Admin in the assigned municipality can continue with the next eligible section.

## Business verification

**Business Account.** Route both sections to the municipality selected for the first Business Unit. Show the registered address and the operating address separately, along with the selected types, GPS pin, establishment proof and any factory description.

Compare the approved Personal KYC details with the [PAN and business registration certificates](forms-and-documents.md#business-form). Confirm the applicant is the sole owner or a legal co-owner authorized to represent the business. Other co-owners do not need to register. A manager’s job title or Factory Admin role alone does not establish ownership.

If the certificates name only the company, use official records available to the Local Admin to check the applicant’s citizenship number against the business registration number or PAN. Approve only once ownership and authority are confirmed.

**Unit information.** Review required details and proof for accuracy, consistency and readability. If the proof or GPS pin contradicts the entered location, return the entire Business KYC section with a specific reason. The pin never overrides the selected municipality. The reviewer makes one business decision, without a site inspection, operating certification or independent unit approval.

**Farm lease review (manual).** When a farmer submits a Land Lease Agreement as proof of land use, the Local Admin checks the document to confirm the lease is valid on the approval date. If it has expired, reject only Business KYC and ask for a renewed lease in the rejection reason. Personal KYC stays approved.

## Additional farm review (planned)

The new farm’s address determines which municipality reviews it. The shared access policy gives the authorized Local Admin read-only access to the farmer’s approved [Personal KYC details](forms-and-documents.md#personal-form), including the front and back images of the citizenship certificate and the personal photograph. The reviewer can compare these with the new farm’s ownership document or lease.

Review access is specific to the farm application. For example, Bhaktapur’s Local Admin can review Sita’s Farm B and read her approved Personal KYC. That assignment gives no access to the applications, documents or decision histories for Farm A in Lalitpur or Farm C in Kathmandu, even through direct links.

The reviewer can approve or reject only the new farm. Neither decision reopens Personal KYC or changes an existing farm’s approval.

**Identity document access ends with the review.** As soon as the reviewer approves or rejects the additional farm, the shared policy ends access through that application to the citizenship images and personal photograph, including via saved links. Authorized reviewers can still see the farm’s decision history. After rejection, only successful resubmission restores read-only access to the identity documents for the Local Admins authorized to review the resubmitted application.

**Discussion note · 15 December 2026 · Farmer KYC Q13 — deferred, very low priority.** Revisit whether Local Admins should also lose access to the farmer’s citizenship number, date of birth and residential address after approving or rejecting an additional farm. Access to these form fields remains undecided. The rule above still applies to identity documents.

Adding a farm is separate from transferring a correction to the initial business application. The option to reconsider an earlier personal approval during a transfer does not apply here.

## Transfer and stale screens

Assignment changes on **resubmission**, not while the applicant is editing an address. The new municipality can open the full case and its current files; the former municipality cannot continue reviewing it by using an old screen or file link. Historical decisions keep the municipality that made them.

**Access-control design · 15 December 2026.** Use one server-side policy for the review queue, case details, history, documents and decisions. It requires review permission in the case's current [reviewing municipality](../../GLOSSARY.md#onboarding). When a case transfers, the new assignment determines access immediately. Screens and handlers need no special checks for individual roles or transfers.

**Privacy during corrections.** For every applicant, the same policy keeps unsubmitted changes to Personal KYC and Business KYC private from Local Admins, even through direct case or document links. Saving fields, replacing files or attempting a resubmission that fails does not release those changes. Only successful resubmission makes them visible to authorized reviewers in the municipality assigned at that point.

Bind every decision to the case assignment and the section/version the reviewer opened. If one reviewer rejects the prior personal approval while another tries to approve the business, only one action can succeed. Return the saved outcome or require refresh; do not create contradictory decisions or a business with an unapproved owner.
