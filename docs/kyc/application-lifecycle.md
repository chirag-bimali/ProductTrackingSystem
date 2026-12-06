# Application lifecycle

[Back to the KYC guide](README.md)

## Status and editing

| Status | Personal | Business | Applicant can edit? | Local admin can decide? |
|---|---|---|---|---|
| `Draft` | Yes | Yes | Yes, including partial data and missing files | No |
| `WaitingForPersonalApproval` | — | Yes | No | No |
| `PendingReview` | Yes | Yes | No | Yes, in the assigned municipality |
| `Rejected` | Yes | Yes | Yes, for that application | After the applicant resubmits |
| `Approved` | Yes | Yes | The v1 correction flow ends | The decision is final for that review |

An admin opening or closing a page does not change the status or claim the application. The case groups applications for a workflow. Each application has its own status. A pending business can therefore coexist with an approved identity.

## First onboarding

| Action | Personal KYC | Business KYC | Case and routing |
|---|---|---|---|
| Save the first draft or complete the first upload | Create or reuse the owner’s personal application | Create the owner’s business draft for business onboarding | Create the draft case. A Collector’s business link is empty. |
| <a name="rule-save-again"></a>Save again | Update the same editable record | Update the same editable record if applicable | Reuse the case and already uploaded files |
| Discard an unsubmitted shop draft | Preserve the owner’s personal KYC | Discard this business draft | Remove its draft case without affecting another case. A submitted application cannot be deleted by the applicant. |
| Collector submits | Enter `PendingReview` | None | Assign the home municipality and record submission time |
| <a name="rule-first-owner"></a>First-time business owner submits | Enter `PendingReview` | Enter `WaitingForPersonalApproval` | Submit both together under one case. Assign the business municipality. |
| Admin approves personal KYC | Enter `Approved` | Any eligible waiting business becomes `PendingReview` | The Collector is finished. For an owner the business can be reviewed immediately. |
| Admin rejects personal KYC | Enter `Rejected` and release the citizenship number | Remain `WaitingForPersonalApproval` | Show the personal rejection reason. The applicant can correct only the rejected part. |
| Admin approves business KYC | Remain approved | Enter `Approved` | Record the decision and create the actual business in one transaction |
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
3. <a name="rule-reroute"></a>PTS determines the municipality from the corrected business address. If it moved from Kathmandu to Lalitpur, the new review goes to Lalitpur. Kathmandu remains on the first decision. The personal approval still applies.
4. Any authorized local admin in the currently assigned municipality can decide the new review. They see the earlier reason beside the current documents.
5. The new decision appends a history entry. The application ID and case ID stay the same. Review history lets a reviewer read why the old file was rejected even after the applicant replaces it.

<a name="rule-collector-correction"></a>For a rejected Collector identity, resubmit only the personal application and route it from the corrected home municipality. For a business owner correcting a rejected identity, route from the business address on that case. Changes to the personal home address do not redirect a business-owner case.

## Additional businesses

Before personal approval, the user must wait to **submit** another business. This is a submission rule. The Q&A did not set a maximum number of unfinished drafts. Once personal KYC is approved, a second business submission references it and enters `PendingReview` directly. Each new business has its own case and its own address. The user’s fixed business role continues to apply.

An approved shop remains available while a second shop waits or is rejected. Two registered retail businesses can have different outcomes. Creating additional storefronts under one shared PAN was deferred.

## History and retries

Each completed review writes one decision, its reason when rejected, the reviewing admin, the decision time, and the municipality responsible at the time. The record belongs to the reviewed application. <a name="rule-no-old-files"></a>Submit and Resubmit do not create a new application, a `KycSubmission` row, a document-link table for attempts, or a historical copy of every file and form.

<a name="rule-retry-time"></a>A repeated Submit must not restart the review timer or create a second case. A repeated approval must not create a second business or history entry. A stale browser page from before a rejection cannot decide the corrected application, even though its status has returned to `PendingReview`. See the [concurrency design](implementation.md#concurrent-writes-and-retries).
