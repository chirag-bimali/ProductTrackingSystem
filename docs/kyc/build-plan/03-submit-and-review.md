# 3. Submission and review

[KYC V1 build plan](../build-plan.md) · [Application lifecycle](../application-lifecycle.md) · [Local Admin review](../local-admin-review.md)

### 08. Submit and reserve identifiers atomically

Validate the saved application on the server. Commit the required sections, their reservations, timestamps and municipality in one transaction. Use the [citizenship rules](../forms-and-documents.md#citizenship-number-conflicts) for everyone and the [business identifier rules](../forms-and-documents.md#business-identifier-conflicts) for Business Accounts.

**Depends on** [P06](02-first-unit.md#06-attach-certificates-and-establishment-proof)

| Applicant | Reviewing municipality | Initial review |
|---|---|---|
| Business Account | First unit’s operating municipality | Personal pending, Business waiting |
| Farmer | Farm municipality | Personal pending, Business waiting |
| Independent collector | Home municipality | Personal pending, no Business section |

- [ ] Submit directly without the early check. Reject incomplete sections, invalid ward pairs, missing evidence, zero or multiple units, missing or invalid types, missing GPS and missing factory details when applicable. A failed submission leaves the draft editable and unassigned.
- [ ] Race two valid submissions sharing only a PAN, only a registration number, then only a citizenship number. Exactly one wins each race. No unmatched identifier is held by the loser. Include a collector competing with an owner for citizenship.
- [ ] Verify all three routes, including an office and operating site in different municipalities. Lock submitted fields and files. Retrying Submit preserves the case, reservations and queue time.

### 09. Scope every review read and decision

Apply the same server-side [review access rules](../local-admin-review.md#transfer-and-stale-screens) to queue, details, history, files and decisions. Check current permission, municipality and submission state. Keep the transactional assignment, status and version checks on writes.

**Depends on** [P08](#08-submit-and-reserve-identifiers-atomically)

- [ ] Return one actionable row per applicant, oldest ready section first with a stable tie-breaker. Never show a draft. Opening a case does not claim it. Read a collector case without a business section.
- [ ] Verify the assigned reviewer can compare current fields and evidence. Deny unassigned reviewers through direct case, file and decision requests. A supplied user ID or old link grants no access.
- [ ] Reject blank reasons and stale decisions. Race two reviewers on the same version and confirm only one history entry commits.

### 10. Approve each path with the correct outcome

Use [ordered decisions](../application-lifecycle.md#first-onboarding). Business Account review includes the owner’s authority, both addresses, selected types, GPS and evidence. The first unit has no independent decision.

**Depends on** [P09](#09-scope-every-review-read-and-decision)

- [ ] Personal approval releases a waiting Business section without creating a business or enabling business access. For an independent collector it completes verification, with no Business or unit.
- [ ] For a sole owner or authorized co-owner, verify [ownership and establishment proof](../local-admin-review.md#business-verification). On approval create the [Business, location, unit and type assignments](../domain-model.md#business-and-business-units) with the decision and history. Create one `FactoryDetails` row only when Factory is selected.
- [ ] Approve the first farm through its separate verification path without assigning a Business Unit type. Reject expired lease evidence with a reason while keeping Personal approved.
- [ ] Force a failure during unit creation or type assignment. Verify rollback of every approval write. Retry successfully, then repeat approval and confirm exactly one result per source application.

### 11. Return the approved result to its owner

Replace the single `BusinessKind` and optional `FactoryId` in the approved business read with the verified result for the current account. Derive access from the approval state and authenticated owner.

**Depends on** [P10](#10-approve-each-path-with-the-correct-outcome)

- [ ] Read Sita’s business after approval. Show one unit with all three types, its own operating address and factory details. A Wholesale and Retail shop has two assignments and no factory details.
- [ ] Deny business access before both approvals, to another owner and to a collector. Verify the approved farm remains accessible to its owner.
- [ ] Show the collector’s activation only after Personal approval. Establish eligibility for later collection, batch and dispatch work without implementing those operations here.
