# 4. Submit both sections and route one case

[Plan index](../build-plan.md) · Depends on [drafts](02-save-and-resume.md) and [evidence](03-attach-evidence.md)

**Outcome:** One initial Submit validates both sections. It either sends the complete case to the business municipality or leaves the draft editable.

- [x] Validate saved personal fields, home municipality/ward pairing, the role-specific business form and every required file. Keep citizenship numbers as text. Return errors for the affected fields or slots; do not partially submit a complete section.
- [x] Reserve the citizenship number against other pending or approved identities at submission, not draft save. Commit that reservation, both section transitions, assignment and timestamps together.
- [x] Use the **business address** to assign the reviewing municipality. Set Personal to `PendingReview` and Business to `WaitingForPersonalApproval`. Both become read-only to the owner. Only Personal enters the actionable queue.
- [x] Make repeated Submit reuse the same case, submission times and queue position. Deny direct edit, delete or document replacement on locked sections. A rejected section will use the same submit operation for its correction.

**Verify:** Submit a Kathmandu resident’s Lalitpur business. Omit one personal file, then one business file: neither attempt assigns the case or locks either section. Restore both: only Lalitpur sees the pending identity. Race two owners submitting the same citizenship number; only one reserves it, and the other keeps an editable draft. See [submission and retry rules](../implementation.md#concurrent-writes-and-retries).
