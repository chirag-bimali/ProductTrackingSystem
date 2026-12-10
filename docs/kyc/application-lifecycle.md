# Application lifecycle

[Back to the KYC guide](README.md)

## Status and editing

| Status | Personal | Business | Applicant can edit? | Local admin can decide? |
|---|---|---|---|---|
| `Draft` | Yes | Yes | Yes, including partial data and missing files | No |
| `WaitingForPersonalApproval` | — | Yes | No | No |
| `PendingReview` | Yes | Yes | No | Yes, in the assigned municipality |
| `Rejected` | Yes | Yes | Yes, for that application | After the applicant resubmits |
| `Approved` | Yes | Yes | Read-only to the applicant | On a transferred business correction only, the new municipality may reject the existing personal approval with a reason |

An admin opening or closing a page does not change the status or claim the application. The case groups applications for a workflow. Each application has its own status. An initial business cannot be approved unless personal approval is current.

## First onboarding

| Action | Personal KYC | Business KYC | Case and routing |
|---|---|---|---|
| Save the first draft or complete the first upload | Create or reuse the owner’s personal application | Create or reuse the initial business draft | Reuse the same owner’s onboarding case. |
| <a name="rule-save-again"></a>Save again | Update the same editable record | Update the same editable record if applicable | Reuse the case and already uploaded files |
| Discard an unsubmitted shop draft | Preserve the owner’s personal KYC | Discard this business draft | Remove its draft case without enabling a second business. A submitted application cannot be deleted by the applicant. |
| <a name="rule-first-owner"></a>First-time business owner submits | Enter `PendingReview` | Enter `WaitingForPersonalApproval` | Submit both together under one case. Assign the business municipality. |
| Admin approves personal KYC | Enter `Approved` | Any eligible waiting business becomes `PendingReview` | The business can now be reviewed; onboarding is not yet complete. |
| Admin rejects personal KYC | Enter `Rejected` and release the citizenship number | Remain `WaitingForPersonalApproval` | Show the personal rejection reason. The applicant can correct only the rejected part. |
| Admin approves business KYC | Remain approved | Enter `Approved` | Record the decision and create the actual business in one transaction. Both sections are now approved; onboarding is complete. |
| <a name="rule-business-reject"></a>Admin rejects business KYC | Remain approved | Enter `Rejected` | Record the reason. The actual business has yet to be created. |

## Correcting and resubmitting

Maya’s personal KYC is approved. The admin rejects the shop because the registration certificate is unreadable.

```mermaid
flowchart TD
    A["Maya Retail · application B42"] --> R["Admin rejects B42<br/>Reason: certificate is blurry"]
    R --> E["Maya replaces the certificate on B42"]
    E --> S["Maya clicks Resubmit<br/>B42 is pending review again"]
    S --> P["Admin approves B42 and PTS creates the business"]
    R -.-> H1["History on B42 · rejected, with reason"]
    P -.-> H2["History on B42 · approved"]
```

1. Maya opens the same business application and reads the rejection reason. She replaces the registration certificate. The existing PAN certificate stays in place.
2. <a name="rule-resubmit"></a>Saving this correction keeps the application out of the review queue. When Maya clicks **Resubmit**, the same `SubmitKyc` handler rechecks the business fields and files and returns it to `PendingReview`.
3. <a name="rule-reroute"></a>PTS determines the municipality from the corrected business address. If it moved from Kathmandu to Lalitpur, the new review goes to Lalitpur. Kathmandu remains on the first decision. The personal approval carries over unless the receiving reviewer explicitly rejects it.
4. Any authorized local admin in the currently assigned municipality can decide the new review. They see the earlier reason beside the current documents.
5. The new decision appends a history entry. The application ID and case ID stay the same. Review history lets a reviewer read why the old file was rejected even after the applicant replaces it.

## Reassessment after transfer

The receiving Local Admin can inspect the complete application, current files for both sections, and all previous decisions and reasons. There are two paths while the corrected business is pending:

| Action | Personal KYC | Business KYC |
|---|---|---|
| Leave the earlier personal approval in place | Remains approved; no duplicate history entry | Reviewer can decide the corrected business immediately |
| Reject the existing personal approval with a reason | Becomes rejected; append the decision without replacing the earlier approval | Atomically return to `WaitingForPersonalApproval`; preserve and lock the corrected business fields and files |
| Owner corrects and resubmits only Personal KYC | Returns to `PendingReview` in the current business municipality; recheck citizenship availability | Still waiting; no business resubmission required |
| Receiving municipality approves the corrected identity | Becomes approved; append the new approval | Returns to `PendingReview` for a business decision |

A personal home-address correction never changes the reviewing municipality. Additional businesses and post-completion revocation are outside this release.

## History and retries

Each completed review writes one decision, its reason when rejected, the reviewing admin, the decision time, and the municipality responsible at the time. The record belongs to the reviewed application. <a name="rule-no-old-files"></a>Submit and Resubmit do not create a new application, a `KycSubmission` row, a document-link table for attempts, or a historical copy of every file and form.

<a name="rule-retry-time"></a>A repeated Submit must not restart the review timer or create a second case. A repeated approval must not create a second business or history entry. A stale browser page from before a rejection cannot decide the corrected application, even though its status has returned to `PendingReview`. See the [concurrency design](implementation.md#concurrent-writes-and-retries).
