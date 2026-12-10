# 2. Save and resume one initial application

[Plan index](../build-plan.md) · Depends on [participant permissions](01-access-and-roles.md)

**Outcome:** A business owner can stop halfway through either section and resume the same onboarding case.

- [ ] Model one initial case with separately identified personal and business sections owned by the same account. Follow the [domain model](../domain-model.md). Keep a draft’s review municipality unassigned; saving an address does not enter a review queue.
- [ ] Extend the existing draft save and applicant read operations to handle either section. Use the [field matrix](../forms-and-documents.md#business-form): Farm has its own fields; Retail and Wholesale use business registration and PAN; Factory also requires a factory type. Draft saves accept missing submission fields.
- [ ] Show both sections in the same applicant flow. On resume, return saved fields, evidence, statuses and the section the owner may edit. Saving one section must not erase the other.
- [ ] Reuse the draft on retries or concurrent first saves. Allow discarding an unsubmitted business draft as described in the [lifecycle](../application-lifecycle.md#first-onboarding); preserve the personal record. Do not expose an additional-business flow.

**Verify:** Save only a legal name, then only a shop name. Sign in again and read both values with the original IDs. A second owner cannot open or edit them. Repeat the first save concurrently and check there is only one case. Neither section is in a municipal review queue.
