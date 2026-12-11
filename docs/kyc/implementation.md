# Implementation guide

[Back to the KYC guide](README.md)

The applicant and reviewer portal is served by the API at **/kyc/**. The application layer authorizes requests; the write transaction rechecks ownership or municipal assignment, section eligibility and review version before applying a decision.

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
      BusinessKycApplication  ApprovedBusiness  KycDocument
      KycReviewHistory

  PTS.Infrastructure/
    Persistence/Configurations/
    Persistence/Repositories/
    Migrations/
    Storage/
~~~

Use the controllers to bind requests, get the signed-in actor, and dispatch commands or queries. Application handlers coordinate ownership, municipality scope, validation, storage, and transactions. Domain entities enforce valid transitions. Infrastructure implements persistence and file access. Keep one definition of the required fields and file slots for each business type.

Follow the existing dispatcher, result mapping, and unit-of-work conventions. <a name="rule-seed"></a>The [role seeder](../../src/PTS.Infrastructure/Persistence/Seedings/Seeders/RoleSeeder.cs) checks for missing roles, including Retailer and Wholesaler, without replacing existing assignments. [Material controller](../../src/PTS.API/Controllers/MaterialController.cs) · [API response mapping](../../src/PTS.API/Controllers/ApiControllerBase.cs) · [Unit of work](../../src/PTS.Application/Abstractions/Persistence/IUnitOfWork.cs)

## Trace a personal KYC approval

1. The [approval command](../../src/PTS.Application/Features/Kyc/Commands/ApproveKyc/ApproveKycCommand.cs) declares the permission, named policy, and application ID used for the check.
2. The [authorization service](../../src/PTS.Application/Authorization/AuthorizationService.cs) reads the caller's current role assignments. Only [explicit code grants](../../src/PTS.Application/Authorization/RoleGrants.cs) permit an operation. SuperAdmin has no automatic grant.
3. The KYC review policy requires the [assignment rule](../../src/PTS.Application/Authorization/Policies/Kyc/AssignedToApplication.cs). The rule uses the [review reader](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs) to check whether the application belongs to the reviewer's municipality.
4. After validation, the [review writer](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs) checks the assignment, pending status, and expected version inside the transaction. It saves the decision and history together.

For database and browser tests, see [local verification](#local-run-and-verification).

## Applicant access in the revised design

Grant onboarding operations through application-layer permissions to Farmers, Retailers, Wholesalers and Factory Admins acting as owners. Keep Collector login intact but grant no onboarding access. Do not implement the exclusion in a controller or add Collector-specific checks to queries. Ownership, assigned municipality, document access and section-state checks still apply. The protected business read at GET /api/kyc/business requires both the operation permission and the approved-owner policy. It returns only the current owner’s approved business.

## Commands

| Handler | Inputs and checks | Successful result |
|---|---|---|
| <a name="rule-draft"></a>`SaveKycDraft` | Signed-in owner, onboarding context or existing case ID, editable personal or business fields. Accept incomplete forms. | Create or update the case and appropriate application records. Return stable IDs. A saved correction stays out of the queue until resubmission. |
| `UploadKycDocument` | Owner, case or first-draft context, application kind, document slot, file. Check owner, editability, slot, format, and size. | Persist the file immediately and associate it with the application. The first successful upload can create the draft and case. Return the current file and draft identifiers. |
| <a name="rule-remove"></a>`RemoveKycDocument` | Owner, editable application and slot | Clear the current slot. A rejected applicant may correct documents. Submit enforces completeness. |
| `DiscardKycDraft` | Owner and an unsubmitted business draft | Discard this business draft and its draft case. Keep personal KYC. This is not an entry point for an additional business. |
| `SubmitKyc` | Owner and case. Determine affected applications from role, state, and requested correction. On initial submit check both sections, role-specific evidence and citizenship conflicts. | Submit both initial sections atomically or resubmit only the rejected section. Set routing and timestamps and lock submitted data. |
| `ApproveKyc` | Typed application ID, current version, authorized local admin. The application must be pending in this municipality. | Record approval. Personal approval releases the waiting business. Business approval creates the business once. |
| `RejectKyc` | Nonblank reason; pending section, or prior personal approval during review of a transferred business correction | Record rejection and reopen that application. A personal rejection releases the reserved citizenship number and keeps or puts the business in the waiting state without changing its contents. |

Approval and rejection have separate command handlers. They share the same authority and stale-review checks. There is one Submit command for both initial submission and resubmission.

## Queries and file access

| Query or read | Response the UI needs |
|---|---|
| <a name="rule-personal-read"></a>`GetMyKyc` | The owner’s personal status, current draft or editable correction, initial case, current documents, personal and business statuses, and rejection reason where applicable |
| `GetReviewQueue` | One row per eligible owner in the admin’s municipality, ready application count and kinds, and the oldest eligible timestamp for sorting |
| <a name="rule-detail-read"></a>`GetApplicantReview` | Both complete sections of the assigned case, their current documents, statuses, versions, all prior decisions and reasons, and permitted actions |
| <a name="rule-file-read"></a>Open document | Resolve a file ID through its owning application. Check that the requester is the owner or a reviewer entitled to that specific document. On transfer, the newly assigned municipality can read the current files for both sections; the old assignment no longer authorizes reads. |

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
| <a name="rule-retry"></a>First draft / upload | Correlate a retry to the same draft, for example with a client operation ID. Enforce the one-personal-application rule. Do not offer another business draft in this release. |
| <a name="rule-first-tx"></a>Initial submit | Commit both application transitions, case assignment, and citizenship reservation together. A failed validation leaves the draft editable. Concurrent users cannot reserve the same citizenship number. |
| Resubmit | Recheck the current status, ownership, routing address, document slots, and citizenship availability as applicable. Update only the rejected application and the current case assignment. A duplicate request cannot append a review or reset queue age. |
| <a name="rule-replace"></a>Upload replacement | Write the new bytes first. Change the database reference once the file is available. If storage or the database write fails, retain the old reference and clean up an unreferenced new file as appropriate. |
| <a name="rule-decision-tx"></a>Approve / reject | In one transaction, verify current assignment, the allowed transition, and the versions loaded by the reviewer. Update the application, append one decision, and apply the effects on citizenship, a waiting business, or the new business record. |
| Stale decision | A conditional update or EF concurrency token allows one writer to win. Return the already-saved outcome or a conflict requiring refresh. A status-only check would also match a later resubmission that is pending again. |
| <a name="rule-create-tx"></a>Business creation | Enforce uniqueness on the source business application. If creating the business fails, roll back the approval and its history entry so a later retry can succeed cleanly. |

The current user, municipality assignment, and EF Core provider are already part of the solution. Proposed typed IDs and version checks fit those boundaries. [Current user](../../src/PTS.Application/Abstractions/Security/ICurrentUser.cs) · [Local Admin mapping](../../src/PTS.Infrastructure/Persistence/Configurations/LocalAdminConfiguration.cs) · [Infrastructure project](../../src/PTS.Infrastructure/PTS.Infrastructure.csproj)

## Transfer transaction

Reassign the same case on corrected business resubmission. Keep both section histories and the existing personal approval. While the transferred business is pending, allow its new municipality to reject that approval with a required reason. Serialize this decision with business approval: update personal status, citizenship reservation, business waiting status, queue eligibility, versions and history in one transaction. A stale request from either municipality cannot create a business or overwrite the newer decision.

## Local run and verification

1. Configure the API using the [example settings](../../src/PTS.API/appsettings.example.json): provide a development database connection and a signing key locally. Do not commit credentials.
2. Apply local EF migrations to that development database. For a fresh checkout with no migrations, scaffold the initial model first. For an existing database, use its matching local migration history; do not scaffold a new initial migration over existing tables. Keep generated files local.
3. Run the API under its development profile so reference data and roles are seeded. Open **/kyc/** at the host address printed by ASP.NET Core. Use an assigned owner or municipal Local Admin account. A Collector can sign in but cannot access onboarding.
4. For PostgreSQL tests, set PTS_AUTH_TEST_POSTGRES to a local test-server connection allowed to create databases. Each fixture creates and removes its own database. For the live browser journey also set PTS_KYC_BROWSER_TESTS=1 and install the Chromium version used by Microsoft.Playwright. Without these settings, those tests are skipped.

~~~powershell
dotnet build PTS.slnx
dotnet ef database update --project src/PTS.Infrastructure --startup-project src/PTS.API
dotnet run --project src/PTS.API
~~~

Run tests separately with **dotnet test PTS.slnx**. The [HTTP journeys](../../tests/PTS.API.Tests/OwnerOnboardingTests.cs), [transaction checks](../../tests/PTS.API.Tests/OnboardingIntegrityTests.cs) and [mobile-width browser journey](../../tests/PTS.API.Tests/KycBrowserTests.cs) exercise different parts of the release.

## Suggested delivery order

Use the [current build plan](build-plan.md) and [acceptance scenarios](acceptance-scenarios.md). They cover owner onboarding, both outcomes of transfer, supported evidence and application-layer access.
