# PTS KYC v1

**Design agreed on 7 December 2026.** An applicant completes one onboarding flow. PTS reviews the person’s identity once and reviews each business separately. A Collector finishes after personal approval. An owner can use a business after its own approval.

## A farmer’s first application

Suppose a farmer lives in Kathmandu and runs a farm in Lalitpur.

1. The farmer saves their personal details, farm details, and documents in a draft.
2. On Submit, PTS sends the case to **Lalitpur**, using the farm address. A local admin there can start the personal review. The farm waits.
3. The admin compares the citizenship card against the personal form and approves the identity. The farm becomes ready for review on the same screen.
4. The same admin or another Lalitpur local admin checks the farm details and land ownership document. Farm approval creates the business record. A farm rejection reopens only the farm application.
5. If the farmer later applies for another farm, PTS reuses the personal approval. Each farm has its own application, address, municipality, and decision.

## Which municipality reviews whom?

| Applicant | Applications | Address used on Submit | When onboarding succeeds |
|---|---|---|---|
| Collector | Personal only | Home municipality from the personal form | Personal approval completes onboarding |
| Farmer | Personal and Farm | Farm municipality | Personal approval, followed by farm approval |
| Retailer | Personal and Retail | Retail business municipality | Personal approval, followed by retail approval |
| Wholesaler | Personal and Wholesale | Wholesale business municipality | Personal approval, followed by wholesale approval |
| Factory Admin acting as an owner | Personal and Factory | Factory municipality | Personal approval, followed by factory approval |
| Local Admin acting as reviewer | Reviews applications in their assigned municipality | Existing Local Admin assignment | The Local Admin’s own KYC is deferred |

A home address includes municipality and ward. The municipality determines the review queue. For example, a Collector who enters Kathmandu Metropolitan City, Ward 10 goes to a Kathmandu local admin. For a business owner the home address remains part of their identity record even when the business is elsewhere. <a name="rule-exempt"></a>The earlier project questionnaire exempts Customers from KYC.

## Read by task

| If you’re working on… | Read |
|---|---|
| Form fields, proof for each role, upload formats and limits | [Forms and documents](forms-and-documents.md) |
| Drafts, submission, corrections, approval, and who may edit | [Application lifecycle](application-lifecycle.md) |
| Entities, relationships, fields, and database rules | [Domain model](domain-model.md) |
| The person-first queue, side-by-side review, and two admins acting at once | [Local admin review](local-admin-review.md) |
| Project folders, commands, queries, persistence, and build order | [Implementation guide](implementation.md) |
| Checking a build against the agreed behavior | [Acceptance scenarios](acceptance-scenarios.md) |
| Building and verifying one small increment | [Phase-by-phase build plan](build-plan.md) |

## Ownership and access

- <a name="rule-fixed"></a>The business role is fixed for v1. A Retailer can own multiple retail businesses. The server derives the allowed business type from the assigned role.
- A user submits a second business only after personal approval. The first business may still be awaiting review. Each approved business remains usable while another business is pending or rejected.
- The owner is known from the first business draft. Approval creates at most one business from that application.
- We discussed reserving a pending business type and releasing it after rejection. The fixed role already enforces the type. Rejecting every retail application still leaves the owner a Retailer.
- <a name="rule-kyc-gate"></a>The prototype notes allow applicants to sign in and complete KYC before they can use features that require approval. An approved Collector needs only personal approval. For owners, check approval for the particular business being used.

## Scope and decisions left open

The original *PTS — KYC Domain Design* supplied the domain baseline. The Q&A refined it into this v1 design. In particular, opening a review leaves its status as `PendingReview`. A resubmission updates the same application. Review history preserves decisions, reasons, dates, reviewers, and municipalities. Replaying an old form or reopening an old version of an uploaded file is outside the agreed scope.

| Topic | Current decision |
|---|---|
| Local Admin onboarding | Deferred. Reviewing municipal applications is in scope. |
| Multiple shop locations under one PAN | Deferred. Each business application has one address. Earlier notes requested duplicate-PAN prevention. How to handle shared PANs, rejections, and corrections across business applications still needs a decision. |
| Factory and farm classifications | Applicants enter free text in v1. A controlled list can be defined later. |
| Staff, additional owners, or custom roles within a business | The v1 KYC flow records one owner. Shared business access is a later design question. |
| <a name="rule-factory-decision"></a>Existing Factory data | Decide how the general approved business relates to the existing factory-specific entity before implementing factory approval. |
| Approved details that later change | The Q&A settled editing rejected applications. Changes to an already approved identity or business, revocation, and any new review cycle are separate work. |
| Notices and storage retention | Earlier prototype notes defer SMS, email, and in-app decision notifications. The review screen carries decisions. No physical retention period for replaced or abandoned files was agreed. |

The folder names, database column choices, and delivery order in the implementation guide are proposals. The role rules, file limits, applicant actions, and review behavior describe the agreed product.
