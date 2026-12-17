# Existing KYC implementation

[Back to the KYC guide](README.md)

The API supports the [P01 account paths](#applicant-access-in-the-api). The owner portal at **/kyc/** still uses the forms from `cccb809`. The [KYC V1 build plan](build-plan.md) covers the changes still needed. The application layer authorizes requests; the write transaction rechecks ownership or municipal assignment, section eligibility and review version before applying a decision.

**Where the portal differs from [V1](README.md).** The portal derives one business kind from the owner’s role and legacy approval [optionally links an existing factory](../adr/0001-link-approved-factory-business.md). The agreed [Business Account model](domain-model.md#business-and-business-units) creates `Business` and the first `BusinessUnit` with all selected types on approval. The unit form, [business identifier checks and reservations](forms-and-documents.md#business-identifier-conflicts), [one successful correction per section](application-lifecycle.md#correcting-and-resubmitting) and independent collector onboarding are requirements beyond this portal.

**Correction privacy.** A rejected case leaves the review queue, but an assigned reviewer can still [read saved changes through case and document requests](../authorization/05-application-usage.md#review-reads). V1 requires those changes to stay private until successful resubmission.

## Where the code goes

~~~text
src/
  PTS.API/
    Controllers/KycController.cs
    Controllers/KycReviewController.cs
    wwwroot/kyc/
  PTS.Application/
    Features/Kyc/
      Contracts/              Policies/
      Commands/
        SaveKycDraft/       UploadKycDocument/    RemoveKycDocument/
        DiscardKycDraft/    SubmitKyc/
        ApproveKyc/         RejectKyc/
      Queries/
        GetMyKyc/           GetReviewQueue/       GetApplicantReview/
        GetMyBusiness/      GetKycLocations/      OpenKycDocument/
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

Controllers bind requests and dispatch commands or queries. Application handlers use the signed-in actor and call the repositories. Domain entities enforce transitions. Infrastructure handles transactions and [private file storage](../../src/PTS.Infrastructure/Storage/LocalPrivateFileStore.cs).

Follow the existing dispatcher, result mapping, and unit-of-work conventions. <a name="rule-seed"></a>EF database updates run the [role seeder](../../src/PTS.Infrastructure/Persistence/Seedings/Seeders/RoleSeeder.cs) in every environment. It adds missing roles, including Business Account, without replacing existing assignments. [Material controller](../../src/PTS.API/Controllers/MaterialController.cs) · [API response mapping](../../src/PTS.API/Controllers/ApiControllerBase.cs) · [Unit of work](../../src/PTS.Application/Abstractions/Persistence/IUnitOfWork.cs)

## Trace a personal KYC approval

1. The [approval command](../../src/PTS.Application/Features/Kyc/Commands/ApproveKyc/ApproveKycCommand.cs) declares the permission, named policy, and application ID used for the check.
2. The [authorization service](../../src/PTS.Application/Authorization/AuthorizationService.cs) reads the caller's current role assignments. Only [explicit code grants](../../src/PTS.Application/Authorization/RoleGrants.cs) permit an operation. SuperAdmin has no automatic grant.
3. The KYC review policy requires the [assignment rule](../../src/PTS.Application/Authorization/Policies/Kyc/ReviewerAssignedToApplication.cs). The rule uses the [review reader](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs) to check whether the application belongs to the reviewer's municipality.
4. After validation, the [review writer](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs) checks the assignment, pending status, and expected version inside the transaction. It saves the decision and history together.

For database and browser tests, see [local verification](#local-run-and-verification).

## Applicant access in the API

`POST /api/auth/register` accepts `BusinessAccount`, `Farmer` and `Collector`. Former owners register afresh with an available email and contact number. Existing assignments, applications and approvals do not transfer. Factory Admin is a staff role.

The [applicant path](../../src/PTS.Application/Features/Kyc/Policies/KycApplicantRequirements.cs) comes from exactly one current applicant assignment. New personal applications retain their path after business draft discard. Only Farmers can resume records that predate the path field. An applicant with a Local Admin assignment cannot review cases.

**P01 limits.** Business Account holders can save a draft but cannot submit without the first Business Unit. Farmers can complete the Farm workflow. Collectors can submit Personal KYC to their home municipality. This reserves the citizenship number, but the case stays pending until [collector review](https://github.com/chirag-bimali/ProductTrackingSystem/issues/18) and [decisions](https://github.com/chirag-bimali/ProductTrackingSystem/issues/19) are implemented.

## Commands

| Handler | Inputs and checks | Successful result |
|---|---|---|
| <a name="rule-draft"></a>`SaveKycDraft` | Signed-in owner, onboarding context or existing case ID, editable personal or business fields. Accept incomplete forms. | Create or update the case and appropriate application records. Return stable IDs. A saved correction stays out of the queue until resubmission. |
| `UploadKycDocument` | Owner, case or first-draft context, application kind, document slot, file. Check owner, editability, slot, format, and size. | Persist the file immediately and associate it with the application. The first successful upload can create the draft and case. Return the current file and draft identifiers. |
| <a name="rule-remove"></a>`RemoveKycDocument` | Owner, editable application and slot | Clear the current slot. A rejected applicant may correct documents. Submit enforces completeness. |
| `DiscardKycDraft` | Owner and an unsubmitted business draft | Discard this business draft and its draft case. Keep personal KYC. This is not an entry point for an additional business. |
| `SubmitKyc` | Check the current account path, required sections, evidence and citizenship conflicts. | Submit the required sections together or resubmit only the rejected section. Set routing and timestamps and lock submitted data. |
| `ApproveKyc` | Typed application ID, current version, authorized local admin. The application must be pending in this municipality. | Record approval. Personal approval releases the waiting business. Business approval creates the business once. |
| `RejectKyc` | Nonblank reason; pending section, or prior personal approval during review of a transferred business correction | Record rejection and reopen that application. A personal rejection releases the reserved citizenship number and keeps or puts the business in the waiting state without changing its contents. |

Approval and rejection have separate command handlers. They share the same authority and stale-review checks. There is one Submit command for both initial submission and resubmission.

## Queries and file access

| Query or read | Response the UI needs |
|---|---|
| <a name="rule-personal-read"></a>`GetMyKyc` | The owner’s personal status, current draft or editable correction, initial case, current documents, personal and business statuses, and rejection reason where applicable |
| `GetKycLocations` | Municipalities and their wards for the address fields |
| `GetMyBusiness` | Only the signed-in owner’s approved business. Requires `business.operate` and [Kyc.BusinessAccess](../authorization/04-policies.md#kycbusinessaccess). |
| `GetReviewQueue` | One row per eligible owner in the admin’s municipality, ready application count and kinds, and the oldest eligible timestamp for sorting |
| <a name="rule-detail-read"></a>`GetApplicantReview` | Both sections of the assigned case, their current documents and statuses, one shared version, all prior decisions and reasons, and permitted actions |
| <a name="rule-file-read"></a>`OpenKycDocument` | The file for the owner or an assigned reviewer. On transfer, the newly assigned municipality can read the current files for both sections; the old assignment no longer authorizes reads. |

<a name="rule-wizard"></a>The [portal](../../src/PTS.API/wwwroot/kyc/portal.js) shows both sections and resumes the saved draft. Review actions send the section’s application ID and the shared case version. <a name="rule-locale"></a>The [browser test](../../tests/PTS.API.Tests/KycBrowserTests.cs) exercises English and Nepali labels and Devanagari input.

## Example HTTP surface

These routes illustrate how the UI reaches the handlers. A first save or first upload needs a route that works before a case ID exists.

| Action | Example request |
|---|---|
| Resume the applicant flow | `GET /api/kyc/me` |
| Load address choices | `GET /api/kyc/locations` |
| View the approved business | `GET /api/kyc/business` |
| Save a first or existing draft | `POST /api/kyc/drafts`, then `PATCH /api/kyc/cases/{caseId}/draft` |
| Upload a file before or after an initial save | `POST /api/kyc/drafts/documents` or `POST /api/kyc/cases/{caseId}/documents` |
| Remove a document or discard an unsubmitted business draft | `DELETE /api/kyc/cases/{caseId}/documents/{documentId}` or `DELETE /api/kyc/cases/{caseId}/draft` |
| Submit or resubmit | `POST /api/kyc/cases/{caseId}/submit` |
| Read current file contents | `GET /api/kyc/documents/{documentId}` with application-level access checks |
| Open the queue and one applicant | `GET /api/kycreview/queue` and `GET /api/kycreview/applicants/{userId}` |
| Decide an application | `POST /api/kycreview/{applicationKind}/{applicationId}/approve` or `.../reject`, including the expected version and, for rejection, the reason |

<a name="rule-authority"></a>Derive the owner and reviewer identity from the authenticated account. Resolve reviewer municipality from the existing Local Admin assignment. A client-supplied owner, role, or review municipality cannot establish authority. Use normal validation errors for incomplete submissions, conflicts for stale decisions or reserved citizenship numbers, and an access error for an unauthorized review or file read.

## Concurrent writes and retries

| Operation | Existing portal behavior |
|---|---|
| <a name="rule-retry"></a>First draft / upload | The [draft repository](../../src/PTS.Infrastructure/Persistence/Repositories/KycDraftRepository.cs#L81) locks the owner row and reuses a matching draft. A [retried first upload](../../src/PTS.Infrastructure/Persistence/Repositories/KycDocumentWriter.cs#L69) returns the existing file for an occupied slot. |
| <a name="rule-first-tx"></a>Initial submit | Commit the required section transitions, case assignment, and citizenship reservation together. A failed validation leaves the draft editable. Concurrent users cannot reserve the same citizenship number. |
| Resubmit | Recheck the current status, ownership, routing address, document slots, and citizenship availability as applicable. Update only the rejected application and the current case assignment. A duplicate request cannot append a review or reset queue age. |
| <a name="rule-replace"></a>Upload replacement | Write the new bytes first. Change the database reference once the file is available. If storage or the database write fails, retain the old reference and clean up an unreferenced new file as appropriate. |
| <a name="rule-decision-tx"></a>Approve / reject | In one transaction, verify current assignment, the allowed transition, and the versions loaded by the reviewer. Update the application, append one decision, and apply the effects on citizenship, a waiting business, or the new business record. |
| Stale decision | The [review writer](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs#L53) uses the personal row’s PostgreSQL `xmin` as the version for both sections. A stale version returns `kyc.review_changed` (409), even if the section became pending again after resubmission. |
| <a name="rule-create-tx"></a>Business creation | Enforce uniqueness on the source business application. If creating the business fails, roll back the approval and its history entry so a later retry can succeed cleanly. |

See the [case version and citizenship index](../../src/PTS.Infrastructure/Persistence/Configurations/PersonalKycApplicationConfiguration.cs#L14), [submission transaction](../../src/PTS.Infrastructure/Persistence/Repositories/KycSubmissionRepository.cs#L26) and [approved business constraints](../../src/PTS.Infrastructure/Persistence/Configurations/BusinessKycConfiguration.cs#L21).

## Transfer transaction

Reassign the same case on corrected business resubmission. Keep both section histories and the existing personal approval. While the transferred business is pending, allow its new municipality to reject that approval with a required reason. Serialize this decision with business approval: update personal status, citizenship reservation, business waiting status, queue eligibility, versions and history in one transaction. A stale request from either municipality cannot create a business or overwrite the newer decision.

## Local run and verification

1. Configure the API using the [example settings](../../src/PTS.API/appsettings.example.json): provide a development database connection and a signing key locally. Do not commit credentials.
2. Apply local EF migrations to that development database. For a fresh checkout with no migrations, scaffold the initial model first. For an existing database, use its matching migration history and scaffold `BindPersonalKycToApplicantPath` if needed. It adds nullable `PersonalKycApplications.ApplicantPath` without converting old accounts. Keep generated files local.
3. Run the API under its development profile for local reference data. Use **/kyc/** for the Farmer and municipal Local Admin journey. Use the [registration and KYC API tests](../../tests/PTS.API.Tests/KycRegistrationTests.cs) for all three account paths until the portal supports them.
4. For PostgreSQL tests, set PTS_AUTH_TEST_POSTGRES to a local test-server connection allowed to create databases. Each fixture creates and removes its own database. For the live browser journey also set PTS_KYC_BROWSER_TESTS=1 and install the Chromium version used by Microsoft.Playwright. Without these settings, those tests are skipped.

~~~powershell
dotnet build PTS.slnx
dotnet ef database update --project src/PTS.Infrastructure --startup-project src/PTS.API
dotnet run --project src/PTS.API
~~~

Run tests separately with **dotnet test PTS.slnx**. The [HTTP journeys](../../tests/PTS.API.Tests/OwnerOnboardingTests.cs), [transaction checks](../../tests/PTS.API.Tests/OnboardingIntegrityTests.cs) and [mobile-width browser journey](../../tests/PTS.API.Tests/KycBrowserTests.cs) exercise different parts of the release.

## Verification scope

The existing tests exercise the role-based owner flow. Follow the [V1 release checks](build-plan/05-release.md) to verify the revised implementation against the [acceptance scenarios](acceptance-scenarios.md).
