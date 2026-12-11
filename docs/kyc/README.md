# KYC: initial business onboarding

**Design agreed on 10 December 2026.** A business owner saves one onboarding draft and submits Personal KYC and Business KYC together. The Local Admin for the **business municipality** decides each section separately, personal first. Only approval of both completes onboarding and allows the owner to operate the business.

## Open the portal

With the PTS API running, open **/kyc/** on the API host. Sign in with an existing owner or Local Admin account. The portal supports English and Nepali; drafts persist on the server across sessions. For local configuration, migrations and automated checks, see the [implementation guide](implementation.md#local-run-and-verification).

## Who participates?

| Role | Onboarding |
|---|---|
| Farmer | Personal KYC and one farm. Provide exactly one Proof of Land Use: a Land Ownership Document or a Land Lease Agreement. |
| Retailer | Personal KYC and one retail business. |
| Wholesaler | Personal KYC and one wholesale business. |
| Factory Admin acting as an owner | Personal KYC and one factory. |
| Local Admin | Reviews cases assigned to their municipality. Their own onboarding is outside this design. |
| Collector | Can sign in. No access to KYC onboarding; do not grant the applicant permission in the application layer. Do not add Collector-specific query checks. |
| Customer | Outside KYC. |

The server derives the business type from the owner's assigned role. Collect the personal home address for identity review, not for routing. There is no personal-only submission and no second-business flow in this release.

## Example: a farm changes reviewing municipality

A Farmer lives in Kathmandu and submits a farm address in Lalitpur. Lalitpur reviews the identity first. If it rejects the personal section, only that section reopens; the submitted farm and its documents wait unchanged. Once the identity is approved, Lalitpur can decide the farm section.

Suppose Lalitpur rejects the farm paperwork. The Farmer corrects the document and the business address and resubmits to Kathmandu. Kathmandu can read **both complete sections**, their current files and the full decision history. It can keep Lalitpur’s personal approval without issuing a new decision, or reject it with a reason before deciding the farm. A personal rejection locks the farm again. Neither transfer nor rejection erases Lalitpur’s decisions.

## Read by task

| Task | Guide |
|---|---|
| Fill out a form or attach evidence | [Forms and documents](forms-and-documents.md) |
| Determine who can edit or decide next | [Application lifecycle](application-lifecycle.md) |
| Store cases, evidence and decisions | [Domain model](domain-model.md) |
| Review a case or handle a transfer | [Local Admin review](local-admin-review.md) |
| Implement and verify the design | [Implementation guide](implementation.md) · [Build plan](build-plan.md) · [Acceptance scenarios](acceptance-scenarios.md) |

## Outside this release

Additional businesses under the same identity are a future feature. That future flow should review only the new business, not reopen the identity or previously approved businesses. The transfer rule above concerns a **correction to the same initial business**, not a new business.

Shared PANs across locations, staff and additional owners, post-onboarding changes or revocation, decision notifications and physical file retention are not settled here. See the [factory approval mapping](../adr/0001-link-approved-factory-business.md). Farm and factory classifications remain free text.
