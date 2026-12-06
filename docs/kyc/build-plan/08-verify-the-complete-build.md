# H. Verify the complete build

[Build plan and verification instructions](../build-plan.md) · P74–P75

These are final integration checks. The earlier phases each have their own independent pass condition.

<a name="phase-74"></a>
### 74. Check the completed screens in both languages

Finish localization and narrow-screen integration for applicant and reviewer actions, statuses, document comparisons and rejection messages.

- [ ] **Verify** Run a personal correction and a two-business review in English and Nepali at a narrow width. Enter a Devanagari name. The text survives save and resume, controls remain usable, and changing the evidence keeps the correct application selected.

**Depends on** [P45](05-onboard-one-retail-business.md#phase-45), [P56](05-onboard-one-retail-business.md#phase-56), [P63](06-review-multiple-businesses-independently.md#phase-63), [P65](06-review-multiple-businesses-independently.md#phase-65), [P67](07-add-the-remaining-business-types.md#phase-67), [P70](07-add-the-remaining-business-types.md#phase-70), [P73](07-add-the-remaining-business-types.md#phase-73)

**Read** [Applicant UI · localization sentence](../implementation.md#rule-locale) · [Two panels · narrow-screen paragraph](../local-admin-review.md#rule-mobile)

<a name="phase-75"></a>
### 75. Run the agreed acceptance suite

Exercise the four acceptance tables against the assembled build. Keep an observed result for each scenario, using the phase that implements it to diagnose a failure.

- [ ] **Verify** Check every scenario in the [coverage table](../build-plan.md#acceptance-coverage), including actual database races and failure recovery. Record pass or fail against a build revision. Leave any failed or unexecuted scenario visibly outstanding.

**Depends on** [P33](04-review-correct-and-approve-a-collector.md#phase-33), [P36](04-review-correct-and-approve-a-collector.md#phase-36), [P48](05-onboard-one-retail-business.md#phase-48), [P54](05-onboard-one-retail-business.md#phase-54), [P59](06-review-multiple-businesses-independently.md#phase-59), [P74](#phase-74), [P37](04-review-correct-and-approve-a-collector.md#phase-37)

**Read** [Implementation · suggested delivery order](../implementation.md#suggested-delivery-order)

## Milestone check

The reviewer has an outcome for every documented scenario, plus the decision record used for factory integration.

[Previous milestone](07-add-the-remaining-business-types.md) · [Plan index](../build-plan.md)
