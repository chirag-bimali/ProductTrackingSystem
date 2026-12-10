# 6. Transfer a corrected business to another municipality

[Plan index](../build-plan.md) · Depends on [section decisions and corrections](05-review-and-correct.md)

**Starting case:** Lalitpur approved Personal and rejected Business. The owner corrects the business address to Kathmandu. This is the same initial business, not an application for another one.

- [ ] On Save, preserve the current assignment. On successful business **resubmission**, move that case to Kathmandu, keep the existing personal approval and make the corrected Business pending. Do not change the municipality on historical decisions.
- [ ] Authorize Kathmandu to see both forms, **all current personal and business documents**, and the full decision history and reasons. Apply the current assignment to queue, detail, file and decision requests; an old Lalitpur link must no longer authorize access.
- [ ] **Keep the approval:** If the identity is satisfactory, record no new personal decision. Kathmandu can approve or reject the corrected Business.
- [ ] **Reject the existing approval:** While the transferred Business is pending, require a nonblank reason. Atomically append the personal rejection, release the citizenship reservation, and return Business to `WaitingForPersonalApproval`. Preserve the corrected business fields and evidence. Reopen only Personal.
- [ ] Resubmit the corrected Personal section to Kathmandu. Once it approves Personal, return the preserved Business to review without requiring another business submission. Do not expose this reassessment as a general post-onboarding revocation.

**Verify:** Run [both transfer outcomes](../acceptance-scenarios.md#transferred-business-correction-both-outcomes) on separate fixtures. On the rejection path, confirm the original approval and business rejection remain attributed to Lalitpur and the new decisions to Kathmandu. Race Kathmandu’s business approval against its rejection of the existing personal approval: only one may commit. Neither a stale screen nor an empty rejection reason may change the outcome.
