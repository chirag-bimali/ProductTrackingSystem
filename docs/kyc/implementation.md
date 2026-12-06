# Implementation guide

[Back to the KYC guide](README.md)

This is a proposed build plan for the existing .NET solution. It describes work to implement. The handler names reflect the agreed split between saving, submitting, and making review decisions. The HTTP paths and column names below are examples.

## Where the code goes

~~~text
src/
  PTS.API/
    Controllers/KycController.cs
    Controllers/KycReviewController.cs
    Contracts/Kyc/
  PTS.Application/
    Features/Kyc/
      Commands/
        SaveKycDraft/       UploadKycDocument/    RemoveKycDocument/
        DiscardKycDraft/    SubmitKyc/
        ApproveKyc/         RejectKyc/
      Queries/
        GetMyKyc/           GetReviewQueue/       GetApplicantReview/
    Abstractions/Persistence/
  PTS.Domain/
    Entities/Kyc/
      KycCase               PersonalKycApplication
      BusinessKycApplication                    KycDocument
      KycReviewHistory
    Entities/Business.cs
  PTS.Infrastructure/
    Persistence/Configurations/
    Persistence/Repositories/
    Persistence/DatabaseMigrations/
    Storage/
~~~

Use the controllers to bind requests, get the signed-in actor, and dispatch commands or queries. Application handlers coordinate ownership, municipality scope, validation, storage, and transactions. Domain entities enforce valid transitions. Infrastructure implements persistence and file access. Keep one definition of the required fields and file slots for each business type.

Follow the existing dispatcher, result mapping, and unit-of-work conventions. The role seeder currently lists Collector, Farmer, FactoryAdmin, LocalAdmin, and SuperAdmin. <a name="rule-seed"></a>Implementing retail and wholesale requires checking both the role catalogue and how existing installations acquire new roles. The current seeder returns early if it finds an existing role. [Material controller](../../src/PTS.API/Controllers/MaterialController.cs) · [API response mapping](../../src/PTS.API/Controllers/ApiControllerBase.cs) · [Unit of work](../../src/PTS.Application/Abstractions/Persistence/IUnitOfWork.cs) · [Role seeder](../../src/PTS.Infrastructure/Persistence/Seedings/Seeders/RoleSeeder.cs)

## Commands

| Handler | Inputs and checks | Successful result |
|---|---|---|
| <a name="rule-draft"></a>`SaveKycDraft` | Signed-in owner, onboarding context or existing case ID, editable personal or business fields. Accept incomplete forms. | Create or update the case and appropriate application records. Return stable IDs. A saved correction stays out of the queue until resubmission. |
| `UploadKycDocument` | Owner, case or first-draft context, application kind, document slot, file. Check owner, editability, slot, format, and size. | Persist the file immediately and associate it with the application. The first successful upload can create the draft and case. Return the current file and draft identifiers. |
| <a name="rule-remove"></a>`RemoveKycDocument` | Owner, editable application and slot | Clear the current slot. A rejected applicant may correct documents. Submit enforces completeness. |
| `DiscardKycDraft` | Owner and an unsubmitted business draft | Discard this business draft and its draft case. Keep personal KYC and unrelated cases. |
| `SubmitKyc` | Owner and case. Determine affected applications from role, state, and requested correction. Check required data, citizenship conflicts, and personal approval before a second business. | Submit the first onboarding together, submit a Collector identity on its own, submit a new business with an approved identity, or resubmit the rejected part. Set routing and timestamps and lock submitted data. |
| `ApproveKyc` | Typed application ID, current version, authorized local admin. The application must be pending in this municipality. | Record approval. Personal approval releases the waiting business or completes a Collector. Business approval creates the business once. |
| `RejectKyc` | Same review preconditions plus a nonblank reason | Record rejection and reopen that application. A personal rejection releases the reserved citizenship number. |

Approval and rejection have separate command handlers. They share the same authority and stale-review checks. There is one Submit command for both initial submission and resubmission.

## Queries and file access

| Query or read | Response the UI needs |
|---|---|
| <a name="rule-personal-read"></a>`GetMyKyc` | The owner’s personal status, current draft or editable correction, cases, current documents, business statuses, and rejection reason where applicable |
| `GetReviewQueue` | One row per eligible owner in the admin’s municipality, ready application count and kinds, and the oldest eligible timestamp for sorting |
| <a name="rule-detail-read"></a>`GetApplicantReview` | The permitted personal summary or personal review data, relevant business applications in this municipality, per-application status and version, current document references, previous rejection reason, and available actions |
| <a name="rule-file-read"></a>Open document | Resolve a file ID through its owning application. Check that the requester is the owner or a reviewer entitled to that specific document. A reused personal approval grants access to the approval status for a later municipality. |

<a name="rule-wizard"></a>For the applicant UI, support the project’s multi-step profile form and resume the saved draft. For admin screens, bind each action to its application ID and version even when the whole screen is grouped by user. The examples in the review chapter use English labels. <a name="rule-locale"></a>The project’s UI notes also call for English and Nepali labels and Devanagari input.

## Example HTTP surface

These routes illustrate how the UI reaches the handlers. A first save or first upload needs a route that works before a case ID exists.

| Action | Example request |
|---|---|
| Resume the applicant flow | `GET /api/kyc/me` |
| Save a first or existing draft | `POST /api/kyc/drafts`, then `PATCH /api/kyc/cases/{caseId}/draft` |
| Upload a file before or after an initial save | `POST /api/kyc/drafts/documents` or `POST /api/kyc/cases/{caseId}/documents` |
| Remove a document or discard an unsubmitted business draft | `DELETE /api/kyc/cases/{caseId}/documents/{documentId}` or `DELETE /api/kyc/cases/{caseId}/draft` |
| Submit or resubmit | `POST /api/kyc/cases/{caseId}/submit` |
| Read current file contents | `GET /api/kyc/documents/{documentId}` with application-level access checks |
| Open the queue and one applicant | `GET /api/kycreview/queue` and `GET /api/kycreview/applicants/{userId}` |
| Decide an application | `POST /api/kycreview/{applicationKind}/{applicationId}/approve` or `.../reject`, including the expected version and, for rejection, the reason |

<a name="rule-authority"></a>Derive the owner and reviewer identity from the authenticated account. Resolve reviewer municipality from the existing Local Admin assignment. A client-supplied owner, role, or review municipality cannot establish authority. Use normal validation errors for incomplete submissions, conflicts for stale decisions or reserved citizenship numbers, and an access error for an unauthorized review or file read.

## Concurrent writes and retries

| Operation | Proposed write behavior |
|---|---|
| <a name="rule-retry"></a>First draft / upload | Correlate a retry to the same draft, for example with a client operation ID. Enforce the one-personal-application rule. A second legitimate business can still create a distinct draft. |
| <a name="rule-first-tx"></a>Initial submit | Commit both application transitions, case assignment, and citizenship reservation together. A failed validation leaves the draft editable. Concurrent users cannot reserve the same citizenship number. |
| Resubmit | Recheck the current status, ownership, routing address, document slots, and citizenship availability as applicable. Update only the rejected application and the current case assignment. A duplicate request cannot append a review or reset queue age. |
| <a name="rule-replace"></a>Upload replacement | Write the new bytes first. Change the database reference once the file is available. If storage or the database write fails, retain the old reference and clean up an unreferenced new file as appropriate. |
| <a name="rule-decision-tx"></a>Approve / reject | In one transaction, verify current assignment, pending status, and the version loaded by the reviewer. Update the application, append one decision, and apply the effects on citizenship, a waiting business, or the new business record. |
| Stale decision | A conditional update or EF concurrency token allows one writer to win. Return the already-saved outcome or a conflict requiring refresh. A status-only check would also match a later resubmission that is pending again. |
| <a name="rule-create-tx"></a>Business creation | Enforce uniqueness on the source business application. If creating the business fails, roll back the approval and its history entry so a later retry can succeed cleanly. |

The current user, municipality assignment, and EF Core provider are already part of the solution. Proposed typed IDs and version checks fit those boundaries. [Current user](../../src/PTS.Application/Abstractions/Security/ICurrentUser.cs) · [Local Admin mapping](../../src/PTS.Infrastructure/Persistence/Configurations/LocalAdminConfiguration.cs) · [Infrastructure project](../../src/PTS.Infrastructure/PTS.Infrastructure.csproj)

## Suggested delivery order

1. **Collector end to end.** Draft and upload the three personal images, submit, route to the home municipality, reject with a reason, replace one photo, resubmit, and approve. Verify the two history entries.
2. **Retail.** Add business fields and certificates, the case’s business link, the waiting status, the two-panel review screen, and atomic creation of an approved business.
3. **Multiple businesses and municipalities.** Reuse an approved identity, group businesses in one person row, handle independent decisions, restrict cross-municipality evidence, and test corrected routing.
4. **Wholesale, Farm, and Factory.** Apply each type’s field and document rules. Support the multi-page PDF exception for eligible documents. Resolve how the existing Factory entity relates to an approved factory business.

Use the [acceptance scenarios](acceptance-scenarios.md) to exercise each slice before expanding it.
