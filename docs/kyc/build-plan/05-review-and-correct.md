# 5. Decide sections in order and activate the business

[Plan index](../build-plan.md) · Depends on [combined submission](04-submit-and-route.md)

**Outcome:** Personal and Business receive separate decisions. Only approval of both completes onboarding.

| Local Admin action | What changes | What must not change |
|---|---|---|
| Reject Personal with a reason | Personal becomes editable; release its citizenship reservation. Resubmit only Personal to the business municipality and recheck the number. | Business remains locked with the same fields and files. |
| Approve Personal | Record the approval and make Business pending in the same transaction. | Business access stays off; no business record is created yet. |
| Reject Business with a reason | Reopen only Business. Saving corrections does not start a review; resubmitting does. | Personal stays approved; preserve unchanged evidence and all decisions. |
| Approve eligible Business | Commit business approval, the decision entry and one business linked to its source application. Enable business operation. | A retry cannot create another business or decision. |

- [ ] Implement the [review queue and two-panel view](../local-admin-review.md). Return only cases actionable in the assigned municipality, ordered by when the actionable section became ready. Opening a case does not claim it. Show current form values, files, history and permitted actions.
- [ ] Check the current assignment, section state and version inside each decision transaction. Record the deciding reviewer, municipality, timestamp, section, outcome and rejection reason. Preserve earlier entries through correction and resubmission.
- [ ] Implement the applicant correction screen and the business-operation permission check. For factory approval, resolve how the approved business links to the existing [Factory entity](../../../src/PTS.Domain/Entities/Factory.cs) before implementing that mapping; no duplicate factory on retry.

**Verify:** Reject Personal for an unreadable image, replace only that image, approve Personal, then reject Business for a blurry certificate. Confirm that only the rejected section was ever editable. Correct Business without changing municipality, then approve. Read the resulting business and four decisions in a fresh request. Race two decisions on the same version; then simulate business creation failure and retry. See [review acceptance scenarios](../acceptance-scenarios.md#review-and-correction).
