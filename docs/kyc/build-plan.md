# KYC V1 build plan

**In progress · 17 December 2026.** [P01: replace owner sign-ups](build-plan/01-account-paths.md#01-replace-owner-sign-ups) is verified through the API. The [running portal](implementation.md) still uses the earlier owner workflow. The [portal forms](build-plan/02-first-unit.md#07-let-applicants-register-and-resume-in-the-portal) are scheduled for P07.

Track P01–P16 under [GitHub spec #9](https://github.com/chirag-bimali/ProductTrackingSystem/issues/9). Each sub-issue lists its acceptance checks and prerequisites.

**Example to build toward:** Sita registers one Business Account. Her registered office is in Kathmandu. She processes ginger and sells wholesale and retail at one site in Bhaktapur. Bhaktapur reviews both sections. Approval creates one Business, one Business Unit, three type assignments and one factory description.

## Delivery order

| Milestone | Tasks | What you can verify |
|---|---|---|
| [1. Accounts and cases](build-plan/01-account-paths.md) | P01–P03 | A Business Account holder, Farmer and independent collector each resume the right form. |
| [2. Business and first unit](build-plan/02-first-unit.md) | P04–P07 | Sita enters the business identity once and supplies one operating location and proof for all three types. |
| [3. Submission and review](build-plan/03-submit-and-review.md) | P08–P11 | The right municipality reviews the case. Approval creates the correct records exactly once. |
| [4. Corrections and transfers](build-plan/04-corrections.md) | P12–P13 | Edits stay private until resubmission. Each section gets one successful correction, even across municipalities. |
| [5. Portal and release checks](build-plan/05-release.md) | P14–P16 | Applicants and reviewers complete all three paths through the API and browser. |

## What changes in the code

| Starting point | V1 change |
|---|---|
| [Registration](../../src/PTS.Application/Features/Authentication/Commands/Register/RegisterCommandValidator.cs#L14) and [owner mapping](../../src/PTS.Application/Features/Kyc/Policies/KycApplicantRequirements.cs#L7) select one business kind from a role. | Select the account path at registration and the unit types on Business KYC. |
| [Draft locking](../../src/PTS.Infrastructure/Persistence/Repositories/KycApplicationLock.cs#L27) and [review reads](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L19) require a business section. | Support Personal KYC alone for independent collectors. Apply the same privacy rules to direct links and the review queue. |
| [Submission](../../src/PTS.Infrastructure/Persistence/Repositories/KycSubmissionRepository.cs#L87) routes by the business address and handles citizenship conflicts. | Route by applicant path. Check and reserve both business identifiers for Business Accounts. |
| [Approval](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs#L90) creates `ApprovedBusiness` with an optional `FactoryId`. | Follow [ADR-0013](../adr/0013-register-business-and-first-unit.md) and create the Business and first unit together. |
| The [portal](../../src/PTS.API/wwwroot/kyc/portal.js#L12) derives the form from a role and treats every rejection as editable. | Use the applicant path and the actions the server permits for the current section. |

Reuse draft retries, private file storage, ordered reviews, decision history and stale-version checks. Mark a check complete only after verifying the [V1 outcome](acceptance-scenarios.md) on the revised implementation.

**Open decision for [P12 (#21)](https://github.com/chirag-bimali/ProductTrackingSystem/issues/21):** [Temporary rejection](forms-and-documents.md#business-identifier-conflicts) may retain or release the PAN and registration number. Decide before implementing that transition. Permanent rejection releases both.

**Scope ends at initial verification.** [Additional units and farms, staff management, inventory, production and transfers of goods](README.md#outside-this-release) belong to later work.
