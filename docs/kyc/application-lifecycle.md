# Application lifecycle

[Back to the KYC guide](README.md)

## Independent collector

The collector submits Personal KYC to the home municipality. Until approval, the collector can sign in, submit evidence, check status and correct a rejection, but cannot record collections, create batches or dispatch goods. Approval activates those operations without Business KYC.

If the collector corrects the home municipality, only successful resubmission moves the review. The previous municipality loses access immediately. Keep earlier decisions and their original municipalities.

## Status and editing

| Status | Personal | Business | Applicant can edit? | Local admin can decide? |
|---|---|---|---|---|
| `Draft` | Yes | Yes | Yes, including partial data and missing files | No |
| `WaitingForPersonalApproval` | — | Yes | No | No |
| `PendingReview` | Yes | Yes | No | Yes, in the assigned municipality |
| `Rejected` | Yes | Yes | Only the rejected section, while a correction is available | After successful resubmission |
| `Approved` | Yes | Yes | Read-only to the applicant | On a transferred business correction only, the new municipality may reject the existing personal approval with a reason |

An admin opening or closing a page does not change the status or claim the application. The case groups applications for a workflow. Each application has its own status. An initial business cannot be approved unless personal approval is current.

## First onboarding

For a Business Account, collect Personal KYC, [check the two business identifiers](forms-and-documents.md#business-identifier-conflicts), then complete the business form and [first Business Unit](forms-and-documents.md#first-business-unit). The unit belongs to the business section throughout drafting, submission and correction. It has no separate review status.

| Action | Personal KYC | Business KYC | Case and routing |
|---|---|---|---|
| Save the first draft or complete the first upload | Create or reuse the owner’s personal application | Create or reuse the initial business draft | Reuse the same owner’s onboarding case. |
| <a name="rule-save-again"></a>Save again | Update the same editable record | Update the same editable record if applicable | Reuse the case and already uploaded files |
| Discard an unsubmitted business draft | Preserve the owner’s personal KYC | Discard this business draft, including the first unit draft | Remove its draft case without enabling a second business. A submitted application cannot be deleted by the applicant. |
| <a name="rule-first-owner"></a>First-time business owner submits | Enter `PendingReview` | Enter `WaitingForPersonalApproval` | Submit both together under one case. Reserve the applicable identifiers and route both sections to the unit’s operating municipality or the farm municipality. |
| Admin approves personal KYC | Enter `Approved` | Any eligible waiting business becomes `PendingReview` | The business can now be reviewed; onboarding is not yet complete. |
| Admin rejects personal KYC | Enter `Rejected` and release the citizenship number | Remain `WaitingForPersonalApproval` | Show the personal rejection reason. The applicant can correct only the rejected part. |
| Admin approves business KYC | Remain approved | Enter `Approved` | Record the decision and create the `Business` in one transaction. For a Business Account, include the [first unit and all selected types](domain-model.md#business-and-business-units) in that transaction. |
| <a name="rule-business-reject"></a>Admin rejects business KYC | Remain approved | Enter `Rejected` | Record the reason. The actual business has yet to be created. |

## Correcting and resubmitting

**Each section has one successful resubmission.** A Personal KYC correction leaves the Business KYC allowance intact, and vice versa. Saving edits, replacing files, failing validation or retrying the same request does not consume an allowance. Reassignment to another municipality never resets it.

Only the rejected section reopens. Business KYC corrections cover the whole business form, including identifiers, unit types, address, GPS, factory details and documents. Recheck all applicable requirements on resubmission. Keep saved corrections [private until resubmission succeeds](local-admin-review.md#transfer-and-stale-screens).

If a section is rejected after its correction was used, the rejection is final. Preserve the case and decisions, close resubmission for that section and release both [business identifier reservations](forms-and-documents.md#business-identifier-conflicts). Further recovery is deferred.

Maya’s personal KYC is approved. The admin rejects the shop because the registration certificate is unreadable.

```mermaid
flowchart TD
    A["Maya Retail · application B42"] --> R["Admin rejects B42<br/>Reason: certificate is blurry"]
    R --> E["Maya replaces the certificate on B42"]
    E --> S["Maya clicks Resubmit<br/>B42 is pending review again"]
    S --> P["Admin approves B42 and PTS creates the business and shop"]
    R -.-> H1["History on B42 · rejected, with reason"]
    P -.-> H2["History on B42 · approved"]
```

1. Maya opens the same business application and reads the rejection reason. She replaces the registration certificate. The existing PAN certificate stays in place.
2. <a name="rule-resubmit"></a>Saving this correction keeps the application out of the review queue. When Maya clicks **Resubmit**, the same `SubmitKyc` handler rechecks the business fields and files and returns it to `PendingReview`.
3. <a name="rule-reroute"></a>PTS routes by the corrected unit address. If the shop moved from Kathmandu to Lalitpur, the new review goes to Lalitpur. Kathmandu remains on the first decision. The personal approval carries over unless the receiving reviewer explicitly rejects it.
4. Any authorized local admin in the currently assigned municipality can decide the new review. They see the earlier reason beside the current documents.
5. The new decision appends a history entry. The application ID and case ID stay the same. Review history lets a reviewer read why the old file was rejected even after the applicant replaces it.

## Reassessment after transfer

The receiving Local Admin can inspect the complete application, current files for both sections, and all previous decisions and reasons. There are two paths while the corrected business is pending:

| Action | Personal KYC | Business KYC |
|---|---|---|
| Leave the earlier personal approval in place | Remains approved; no duplicate history entry | Reviewer can decide the corrected business immediately |
| Reject the existing personal approval with a reason | Becomes rejected; append the decision without replacing the earlier approval | Atomically return to `WaitingForPersonalApproval`; preserve and lock the corrected business fields and files |
| Owner resubmits only Personal KYC, if a correction is available | Returns to `PendingReview` in the current reviewing municipality; recheck citizenship availability | Still waiting; no business resubmission required |
| Receiving municipality approves the corrected identity | Becomes approved; append the new approval | Returns to `PendingReview` for a business decision |

For business owners, changing a home address never changes the reviewing municipality. A registered-address change affects routing only if it also changes the unit’s operating municipality through [address synchronization](forms-and-documents.md#first-business-unit). Additional businesses and post-completion revocation are outside this release.

## History and retries

Each completed review writes one decision, its reason when rejected, the reviewing admin, the decision time, and the municipality responsible at the time. The record belongs to the reviewed application. <a name="rule-no-old-files"></a>Submit and Resubmit do not create a new application, a `KycSubmission` row, a document-link table for attempts, or a historical copy of every file and form.

<a name="rule-retry-time"></a>A repeated Submit must not restart the review timer or create a second case. A repeated approval must not duplicate the business, first unit, type assignments or history entry. A stale browser page from before a rejection cannot decide the corrected application, even though its status has returned to `PendingReview`. See the [concurrency design](implementation.md#concurrent-writes-and-retries).
