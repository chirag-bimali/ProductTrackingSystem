# KYC implementation plan: initial business onboarding

Build one onboarding flow for **one owner and one initial business**. The owner can save either section unfinished. Initial Submit requires both sections; the Local Admin for the **business municipality** decides Personal first, then Business. The owner cannot operate the business until both are approved.

## Delivery order

Each phase links to its implementation checklist and an observable result. See the [verification instructions](implementation.md#local-run-and-verification) and the [release checks](build-plan/07-verify-onboarding.md) to exercise the implementation.

| Phase | Deliverable | Exit check |
|---|---|---|
| [1. Access and roles](build-plan/01-access-and-roles.md) | Application permissions distinguish eligible owners, municipal reviewers and excluded roles. | Collector login succeeds but onboarding is denied, without a Collector-specific query check. |
| [2. Save and resume](build-plan/02-save-and-resume.md) | One owner case with separate personal and business sections and stable IDs. | Resume a partial draft in a new session; concurrent first saves do not create a second case. |
| [3. Evidence](build-plan/03-attach-evidence.md) | Personal images and role-specific business evidence, including a single typed Proof of Land Use for Farmers. | Either ownership or lease alone is valid. A failed replacement preserves the current kind and file. |
| [4. Submit and route](build-plan/04-submit-and-route.md) | Validate both sections and commit one initial submission to the business municipality. | If either section is incomplete, both stay in draft; otherwise only Personal is ready for review. |
| [5. Review and correct](build-plan/05-review-and-correct.md) | Independent, ordered decisions and section-only corrections. | Personal approval unlocks business review, not business operation. Business approval completes onboarding exactly once. |
| [6. Transfer a correction](build-plan/06-transfer-a-correction.md) | Transfer the same case on resubmission of a changed business municipality. | The new reviewer sees both complete sections and history; keeping or rejecting the existing personal approval produces the specified next state. |
| [7. Verify the release](build-plan/07-verify-onboarding.md) | Exercise the four owner roles, both transfer outcomes, access boundaries and retries. | Record observed results against the acceptance scenarios; distinguish a skipped check from a pass. |

## Starting from the current implementation

The [application authorization service](../../src/PTS.Application/Authorization/AuthorizationService.cs) reads current role assignments. The [applicant role mapping](../../src/PTS.Application/Features/Kyc/Policies/KycApplicantRequirements.cs) resolves exactly one owner role to its business type; it does not grant onboarding to Collectors. The [review writer](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs) serializes decisions on the two sections of the same case.

Use the [domain model](domain-model.md) when extending persistence. Existing personal-only records are not completed business onboardings: preserve their data and history when changing the schema. Generate and verify any necessary EF Core migrations locally; leave new migration files out of Git.

## Scope and references

Farmer, Retailer, Wholesaler and Factory Admin acting as an owner may apply. Local Admins review within their assigned municipality. Customers do not participate; Collectors can sign in but cannot onboard. Adding another business under an approved identity and reversing decisions after onboarding is complete are outside this release. The exception in phase 6 is a **pending correction of the initial business**.

- [Forms and documents](forms-and-documents.md): required fields, proof kinds, file limits and replacement rules.
- [Application lifecycle](application-lifecycle.md) and [Local Admin review](local-admin-review.md): editable sections, decision order, queue and transfer authority.
- [Implementation guide](implementation.md): commands, reads, transaction boundaries and the existing test setup.
- [Acceptance scenarios](acceptance-scenarios.md): expected results for the delivered behavior.
