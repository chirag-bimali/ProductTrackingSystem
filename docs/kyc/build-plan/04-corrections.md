# 4. Corrections and transfers

[KYC V1 build plan](../build-plan.md) · [Correction rules](../application-lifecycle.md#correcting-and-resubmitting) · [Review and correction scenarios](../acceptance-scenarios.md#review-and-correction)

### 12. Allow one successful correction per section

Reopen only the rejected section. Keep the same application IDs and record each section’s allowance across edits, retries and municipal transfers. Enforce editability on field changes, uploads, removal and resubmission.

**Depends on** [P10](03-submit-and-review.md#10-approve-each-path-with-the-correct-outcome)

**Decision needed before implementing temporary rejection:** If either section is rejected while a correction remains, should the application keep both business identifiers reserved or release them? Record the answer in [business identifier conflicts](../forms-and-documents.md#business-identifier-conflicts) and add the corresponding concurrency check. The citizenship rule is already settled.

- [ ] Reject Personal, release the citizenship number and recheck it on resubmission. Keep Business locked. After Personal approval, reject Business and verify its own correction is still available. Exercise Personal alone for a collector.
- [ ] Save changes and replace a file. Verify [correction privacy](../acceptance-scenarios.md#queue-and-document-access) through direct detail and file links for every municipality, including after failed validation. Only successful resubmission exposes the corrected values to the assigned reviewer.
- [ ] Correct identifiers, types, address, GPS or evidence. Revalidate the whole affected section and reserve applicable identifiers atomically. A conflict, failed write or draft save uses no allowance. Concurrent retries consume exactly one and preserve queue age.
- [ ] Reject a section again after its successful correction. Disable further edits and submission, release both business identifiers where applicable and retain decisions, reasons and evidence. An old review version cannot decide the resubmitted section.

### 13. Move a corrected case only on successful resubmission

Recompute routing from the operating site, farm or collector’s home as applicable. Transfer the same case, keeping both correction allowances and each decision’s original municipality.

**Depends on** [P12](#12-allow-one-successful-correction-per-section)

- [ ] Save a new municipality and fail resubmission. Assignment stays unchanged. After success the prior municipality loses direct case, file and decision access. The new reviewer sees current evidence and all earlier decisions.
- [ ] Run [both business transfer outcomes](../acceptance-scenarios.md#transferred-business-correction-both-outcomes). Keep Personal approved without another decision, or reject it with a reason and return Business to waiting. Respect any already-used Personal correction.
- [ ] Race reassessment against Business approval. Only one decision commits. A later Personal approval restores the waiting Business without another Business submission.
- [ ] Move a collector’s review on a corrected home address. Changing an owner’s home or registered office alone never reroutes an unchanged operating site.
