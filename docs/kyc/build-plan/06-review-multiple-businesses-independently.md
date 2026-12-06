# F. Review multiple businesses independently

[Build plan and verification instructions](../build-plan.md) · P57–P65

Use two separately registered retail businesses and two municipalities. Include both same-municipality and different-municipality examples.

<a name="phase-57"></a>
### 57. Submit another business using approved personal KYC

Allow another business case once personal KYC is approved. On submit send only its business application directly to PendingReview.

- [ ] **Verify** While Maya Retail is still pending, submit Maya Stationery. Verify different case and business application IDs, the same approved personal ID, and no new personal review.

**Depends on** [P47](05-onboard-one-retail-business.md#phase-47), [P49](05-onboard-one-retail-business.md#phase-49)

**Read** [Scenario · Second business while the first is pending](../acceptance-scenarios.md#scenario-second-after-approval) · [Relationships · case ownership paragraph](../domain-model.md#rule-case-shape)

<a name="phase-58"></a>
### 58. Scope applicant detail to the reviewing municipality

Restrict GetApplicantReview to the case and businesses available to this admin. Show the reused identity’s approval status for a later municipality.

- [ ] **Verify** Give Kathmandu and Lalitpur one business each for Maya. Open the same applicant ID as each admin. Each sees its own business and permitted identity information only.

**Depends on** [P24](04-review-correct-and-approve-a-collector.md#phase-24), [P57](#phase-57)

**Read** [Scenario · Two municipalities for one owner](../acceptance-scenarios.md#scenario-restricted-municipalities) · [Queries · GetApplicantReview row](../implementation.md#rule-detail-read) · [Two panels · reused personal approval](../local-admin-review.md#rule-scope-photos)

<a name="phase-59"></a>
### 59. Protect reused identity evidence on file reads

Enforce the original personal-review scope at the document endpoint when another municipality reuses an approval.

- [ ] **Verify** As Lalitpur’s new business reviewer, open that shop’s PAN. Then request the original Kathmandu citizenship photo using its known document ID. PAN is readable and citizenship bytes are denied.

**Depends on** [P25](04-review-correct-and-approve-a-collector.md#phase-25), [P58](#phase-58)

**Read** [Scenario · File access after personal approval is reused](../acceptance-scenarios.md#scenario-reused-evidence) · [Queries · open document row](../implementation.md#rule-file-read)

<a name="phase-60"></a>
### 60. Return one queue row per person

Group the currently eligible applications in the admin’s municipality by owner, returning the count and types ready for review.

- [ ] **Verify** Give Maya two pending businesses and Hari one pending personal case. The query returns two people. Maya has two eligible businesses. A waiting or out-of-municipality business does not inflate the count.

**Depends on** [P23](04-review-correct-and-approve-a-collector.md#phase-23), [P57](#phase-57)

**Read** [Queue · step 2, group by owner](../local-admin-review.md#rule-queue-group) · [Queue · step 1, eligibility](../local-admin-review.md#rule-queue-filter) · [Scenario · Two businesses under one person](../acceptance-scenarios.md#scenario-two-businesses)

<a name="phase-61"></a>
### 61. Sort by the longest waiting eligible item

Compute each person’s queue position from the earliest ready time among their eligible applications. Give equal timestamps a stable order.

- [ ] **Verify** Create Maya’s Monday and Thursday items and Hari’s Tuesday item. Maya precedes Hari. Read twice with tied timestamps as well and confirm consistent ordering.

**Depends on** [P60](#phase-60)

**Read** [Queue · step 3, ordering](../local-admin-review.md#rule-queue-sort) · [Scenario · Monday, Tuesday, and Thursday queue example](../acceptance-scenarios.md#scenario-queue-reorder)

<a name="phase-62"></a>
### 62. Recalculate queue position after a decision

Refresh eligibility, counts and ordering after each completed application decision. Remove the person once all their eligible work is settled.

- [ ] **Verify** Approve Maya’s Monday business. Hari now precedes Maya’s Thursday item and Maya’s count is one. Decide the Thursday item and confirm Maya leaves the pending queue while both outcomes remain in history.

**Depends on** [P50](05-onboard-one-retail-business.md#phase-50), [P60](#phase-60), [P61](#phase-61)

**Read** [Queue · step 4, recalculate](../local-admin-review.md#rule-queue-update) · [Scenario · Monday, Tuesday, and Thursday queue example](../acceptance-scenarios.md#scenario-queue-reorder) · [Scenario · Last review for a person](../acceptance-scenarios.md#scenario-empty-queue)

<a name="phase-63"></a>
### 63. Expand a person into separately actionable businesses

Render one applicant row with the eligible business names, statuses and independent Review actions. Bind each decision and document request to the selected business.

- [ ] **Verify** Open Maya Retail, approve it, and return to Maya’s row. Maya Stationery still says Pending review. Open it, confirm its own PAN and registration files, then reject it. History shows one decision for each corresponding business.

**Depends on** [P55](05-onboard-one-retail-business.md#phase-55), [P56](05-onboard-one-retail-business.md#phase-56), [P58](#phase-58), [P60](#phase-60), [P62](#phase-62)

**Read** [Scenario · Two businesses under one person](../acceptance-scenarios.md#scenario-two-businesses) · [Scenario · Two municipalities for one owner](../acceptance-scenarios.md#scenario-restricted-municipalities)

<a name="phase-64"></a>
### 64. Apply access by approved business

Authorize activity for the specific owned business with an approved source application. Do not use one account-wide verification flag as the business access rule.

- [ ] **Verify** With shop A approved, leave B pending and then reject B. Maya can still use A. Neither pending nor rejected B grants business access, and another user cannot use A as its owner.

**Depends on** [P37](04-review-correct-and-approve-a-collector.md#phase-37), [P50](05-onboard-one-retail-business.md#phase-50), [P57](#phase-57)

**Read** [Scenario · Access to an already approved shop](../acceptance-scenarios.md#scenario-approved-access) · [Ownership · sign-in and access paragraph](../README.md#rule-kyc-gate)

<a name="phase-65"></a>
### 65. Show separate statuses to the business owner

Extend GetMyKyc and the applicant screen for an approved identity with more than one business. Show the specific rejection reason and target corrections to the selected business.

- [ ] **Verify** As Maya, open the approved shop and the rejected shop. Only the latter offers correction. Resubmit the rejected shop and refresh. Its new status appears while the approved shop remains usable.

**Depends on** [P35](04-review-correct-and-approve-a-collector.md#phase-35), [P53](05-onboard-one-retail-business.md#phase-53), [P57](#phase-57), [P64](#phase-64)

**Read** [Queries · GetMyKyc row](../implementation.md#rule-personal-read) · [Scenario · Access to an already approved shop](../acceptance-scenarios.md#scenario-approved-access) · [Scenario · Blurry registration certificate](../acceptance-scenarios.md#scenario-business-correction)

## Milestone check

In one run, approve one of Maya’s two businesses, reject the other, and compare the final queue, business access, files and histories.

[Previous milestone](05-onboard-one-retail-business.md) · [Plan index](../build-plan.md) · [Next milestone](07-add-the-remaining-business-types.md)
