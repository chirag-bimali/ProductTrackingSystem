# KYC v1 build plan

Start with [P01, a personal draft that survives a database reload](build-plan/01-save-and-reopen-a-collector-draft.md#phase-01). Work through **75 small phases**. Each checkbox describes an observable result. The first complete applicant-to-reviewer walkthrough is the Collector milestone. The retail and multi-business milestones build on it.

| Milestone | Phases | What you can verify at the end |
|---|---|---|
| [Collector drafts](build-plan/01-save-and-reopen-a-collector-draft.md) | P01–P07 | A Collector can leave a half-filled form and return to the same case. |
| [Personal documents](build-plan/02-attach-personal-evidence.md) | P08–P16 | An applicant can build up the three required images over several visits. |
| [Collector submission](build-plan/03-submit-a-collector-application.md) | P17–P22 | The Collector can submit successfully, and a failed submission leaves a recoverable draft. |
| [Collector review and corrections](build-plan/04-review-correct-and-approve-a-collector.md) | P23–P37 | Run the Collector journey in the applicant and admin UIs. Reject once, replace the back, resubmit, and approve. Keep the same case ID, three current files, two decisions, and zero businesses. |
| [First retail business](build-plan/05-onboard-one-retail-business.md) | P38–P56 | Run one retail case from first draft through personal approval, business rejection, correction, and business approval. Confirm one Business and separate personal and business histories. |
| [Multiple businesses](build-plan/06-review-multiple-businesses-independently.md) | P57–P65 | In one run, approve one of Maya’s two businesses, reject the other, and compare the final queue, business access, files and histories. |
| [Wholesale, Farm and Factory](build-plan/07-add-the-remaining-business-types.md) | P66–P73 | Run the Retail, Wholesale, Farm and Factory examples with their own role, address, field set and document slots. |
| [Final verification](build-plan/08-verify-the-complete-build.md) | P74–P75 | The reviewer has an outcome for every documented scenario, plus the decision record used for factory integration. |

## How to verify a phase

1. Open the phase and follow **Read** to its source. A table-row link lands on that row. A step link lands on the named list item. A sentence link lands within its paragraph. Section links point to the complete field matrix, diagram, or workflow when the whole section applies.
2. Implement the behavior in the named entry point. Include the necessary model, migration or API wiring for that increment. **Depends on** lists the preceding work the phase directly uses. The phase numbers give a default build order.
3. Run **Verify** with fresh example data. For a write, read the result back in a new request or database context. For a denial, check that the data and file references are unchanged. Tick the box after observing the expected result. A short test name, request/response pair, or screenshot with the build revision is enough evidence.
4. Use a fixture to reach a state whose normal UI comes later. Use the normal API or UI once its phase is available. The milestone check then joins those separately verified changes into one user journey.

### Working environment

Run the baseline commands from the repository root.

```powershell
dotnet build PTS.slnx
dotnet test tests/PTS.Application.Tests/PTS.Application.Tests.csproj
dotnet test tests/PTS.API.Tests/PTS.API.Tests.csproj
```

Capture the baseline result before P01. For each automated check, confirm the relevant test actually ran. For database uniqueness, rollbacks and competing requests, use a disposable PostgreSQL database with the EF migrations. For file checks, use a private test directory and synthetic documents. Keep counts, IDs, timestamps and versions visible to the reviewer. HTTP route names in the guide are illustrative. [Solution](../../PTS.slnx) · [Implementation guide, project layout](implementation.md#where-the-code-goes) · [Example HTTP surface](implementation.md#example-http-surface)

This checkout contains the .NET solution and UI design references. A runnable frontend entry point has yet to be identified. At P07, locate the product’s web client or choose its host before implementing the first screen. Backend phases can be verified independently. A browser checkpoint stays open until exercised in the client.

### Test identities

| Fixture | Use |
|---|---|
| Hari, Collector in Kathmandu Ward 10 | Drafts, three identity files, rejection, correction, approval |
| Maya, Retailer | Two separately registered businesses with distinct sample PANs. Place both in Kathmandu for grouping, then use a separate fixture with one in Lalitpur for access checks. |
| Sita and Ram, Kathmandu local admins | Open the same version in two sessions. Coordinate their saves to exercise first-decision-wins. |
| Lalitpur local admin | Verify corrected routing, farm routing, and limits on access to citizenship files. |
| Farmer living in Kathmandu with a farm in Lalitpur | Establish that business location governs both initial reviews. |

### Product decisions that affect the build

[P72](build-plan/07-add-the-remaining-business-types.md#phase-72) records the unresolved relationship between the existing Factory entity and an approved Business. It gates factory-specific approval in [P73](build-plan/07-add-the-remaining-business-types.md#phase-73). The Collector, Retail, Wholesale and Farm slices can proceed. Use distinct PANs in the examples and keep shared-PAN branches, Local Admin onboarding, and the other deferred topics outside these increments. Use the same byte thresholds for 5 MB and 15 MB in validation, UI and test fixtures. [Open decisions](README.md#scope-and-decisions-left-open) · [File slots and limits](forms-and-documents.md#which-file-goes-in-which-slot)

## Acceptance coverage

Each of the 39 rows in the [original acceptance scenarios](acceptance-scenarios.md) links to at least one phase that exercises it. These are planned checks. A result belongs to the build revision on which someone actually runs it.

### Applicant paths

| Exact acceptance scenario | Verify in |
|---|---|
| [Collector’s home municipality](acceptance-scenarios.md#scenario-collector-submit) | [P19](build-plan/03-submit-a-collector-application.md#phase-19), [P30](build-plan/04-review-correct-and-approve-a-collector.md#phase-30) |
| [Farmer living outside the farm municipality](acceptance-scenarios.md#scenario-farmer-route) | [P70](build-plan/07-add-the-remaining-business-types.md#phase-70) |
| [Second business before personal approval](acceptance-scenarios.md#scenario-second-before-approval) | [P47](build-plan/05-onboard-one-retail-business.md#phase-47) |
| [Second business while the first is pending](acceptance-scenarios.md#scenario-second-after-approval) | [P57](build-plan/06-review-multiple-businesses-independently.md#phase-57) |
| [Role after business rejection](acceptance-scenarios.md#scenario-rejected-fixed-role) | [P52](build-plan/05-onboard-one-retail-business.md#phase-52) |
| [Access to an already approved shop](acceptance-scenarios.md#scenario-approved-access) | [P64](build-plan/06-review-multiple-businesses-independently.md#phase-64), [P65](build-plan/06-review-multiple-businesses-independently.md#phase-65) |
| [Discarding one unsubmitted shop](acceptance-scenarios.md#scenario-discard-draft) | [P41](build-plan/05-onboard-one-retail-business.md#phase-41) |
| [Editing or deleting after submission](acceptance-scenarios.md#scenario-locked-submission) | [P20](build-plan/03-submit-a-collector-application.md#phase-20), [P22](build-plan/03-submit-a-collector-application.md#phase-22), [P41](build-plan/05-onboard-one-retail-business.md#phase-41) |

### Drafts, values, and uploads

| Exact acceptance scenario | Verify in |
|---|---|
| [First action is a successful upload](acceptance-scenarios.md#scenario-upload-first) | [P13](build-plan/02-attach-personal-evidence.md#phase-13) |
| [First upload fails](acceptance-scenarios.md#scenario-failed-first-upload) | [P11](build-plan/02-attach-personal-evidence.md#phase-11), [P13](build-plan/02-attach-personal-evidence.md#phase-13) |
| [Missing field or document](acceptance-scenarios.md#scenario-incomplete-draft) | [P17](build-plan/03-submit-a-collector-application.md#phase-17), [P22](build-plan/03-submit-a-collector-application.md#phase-22), [P42](build-plan/05-onboard-one-retail-business.md#phase-42) |
| [Empty slot after removing a file](acceptance-scenarios.md#scenario-remove-file) | [P15](build-plan/02-attach-personal-evidence.md#phase-15), [P16](build-plan/02-attach-personal-evidence.md#phase-16), [P35](build-plan/04-review-correct-and-approve-a-collector.md#phase-35) |
| [Failed file replacement](acceptance-scenarios.md#scenario-failed-replacement) | [P14](build-plan/02-attach-personal-evidence.md#phase-14) |
| [Three valid personal uploads](acceptance-scenarios.md#scenario-personal-files) | [P08](build-plan/02-attach-personal-evidence.md#phase-08) |
| [PDF in an identity slot](acceptance-scenarios.md#scenario-identity-pdf) | [P09](build-plan/02-attach-personal-evidence.md#phase-09), [P44](build-plan/05-onboard-one-retail-business.md#phase-44) |
| [Single-page business evidence](acceptance-scenarios.md#scenario-one-page) | [P43](build-plan/05-onboard-one-retail-business.md#phase-43), [P69](build-plan/07-add-the-remaining-business-types.md#phase-69) |
| [Multi-page business evidence](acceptance-scenarios.md#scenario-multi-page) | [P44](build-plan/05-onboard-one-retail-business.md#phase-44), [P56](build-plan/05-onboard-one-retail-business.md#phase-56), [P69](build-plan/07-add-the-remaining-business-types.md#phase-69) |
| [Exact file-size boundaries](acceptance-scenarios.md#scenario-size-boundary) | [P10](build-plan/02-attach-personal-evidence.md#phase-10), [P16](build-plan/02-attach-personal-evidence.md#phase-16), [P44](build-plan/05-onboard-one-retail-business.md#phase-44), [P69](build-plan/07-add-the-remaining-business-types.md#phase-69) |
| [Missing farm or factory type](acceptance-scenarios.md#scenario-business-type-missing) | [P68](build-plan/07-add-the-remaining-business-types.md#phase-68), [P71](build-plan/07-add-the-remaining-business-types.md#phase-71) |
| [Two accounts submit the same number](acceptance-scenarios.md#scenario-concurrent-number) | [P18](build-plan/03-submit-a-collector-application.md#phase-18) |
| [Release and recheck after rejection](acceptance-scenarios.md#scenario-released-number) | [P29](build-plan/04-review-correct-and-approve-a-collector.md#phase-29), [P32](build-plan/04-review-correct-and-approve-a-collector.md#phase-32) |
| [Reservation after approval](acceptance-scenarios.md#scenario-approved-number) | [P18](build-plan/03-submit-a-collector-application.md#phase-18), [P30](build-plan/04-review-correct-and-approve-a-collector.md#phase-30) |

### Review and correction

| Exact acceptance scenario | Verify in |
|---|---|
| [Two admins open the same application](acceptance-scenarios.md#scenario-opening-review) | [P24](build-plan/04-review-correct-and-approve-a-collector.md#phase-24), [P26](build-plan/04-review-correct-and-approve-a-collector.md#phase-26) |
| [Two admins try to decide](acceptance-scenarios.md#scenario-review-race) | [P31](build-plan/04-review-correct-and-approve-a-collector.md#phase-31), [P34](build-plan/04-review-correct-and-approve-a-collector.md#phase-34) |
| [Stale action after resubmission](acceptance-scenarios.md#scenario-stale-resubmission) | [P33](build-plan/04-review-correct-and-approve-a-collector.md#phase-33) |
| [Business creation failure and retry](acceptance-scenarios.md#scenario-rollback) | [P51](build-plan/05-onboard-one-retail-business.md#phase-51), [P73](build-plan/07-add-the-remaining-business-types.md#phase-73) |
| [Personal rejection while business waits](acceptance-scenarios.md#scenario-identity-rejected) | [P48](build-plan/05-onboard-one-retail-business.md#phase-48) |
| [Personal approval after correction](acceptance-scenarios.md#scenario-identity-corrected) | [P49](build-plan/05-onboard-one-retail-business.md#phase-49) |
| [Blurry registration certificate](acceptance-scenarios.md#scenario-business-correction) | [P53](build-plan/05-onboard-one-retail-business.md#phase-53), [P65](build-plan/06-review-multiple-businesses-independently.md#phase-65) |
| [Correcting the business municipality](acceptance-scenarios.md#scenario-address-correction) | [P54](build-plan/05-onboard-one-retail-business.md#phase-54) |
| [Previous reason beside current files](acceptance-scenarios.md#scenario-previous-reason) | [P36](build-plan/04-review-correct-and-approve-a-collector.md#phase-36), [P53](build-plan/05-onboard-one-retail-business.md#phase-53) |
| [Duplicate submit or approval](acceptance-scenarios.md#scenario-double-submit) | [P21](build-plan/03-submit-a-collector-application.md#phase-21), [P46](build-plan/05-onboard-one-retail-business.md#phase-46), [P50](build-plan/05-onboard-one-retail-business.md#phase-50) |

### Queue and document access

| Exact acceptance scenario | Verify in |
|---|---|
| [Two businesses under one person](acceptance-scenarios.md#scenario-two-businesses) | [P60](build-plan/06-review-multiple-businesses-independently.md#phase-60), [P63](build-plan/06-review-multiple-businesses-independently.md#phase-63) |
| [Two municipalities for one owner](acceptance-scenarios.md#scenario-restricted-municipalities) | [P58](build-plan/06-review-multiple-businesses-independently.md#phase-58), [P63](build-plan/06-review-multiple-businesses-independently.md#phase-63) |
| [File access after personal approval is reused](acceptance-scenarios.md#scenario-reused-evidence) | [P59](build-plan/06-review-multiple-businesses-independently.md#phase-59) |
| [Continue to business review on the same screen](acceptance-scenarios.md#scenario-same-screen) | [P55](build-plan/05-onboard-one-retail-business.md#phase-55) |
| [Compare citizenship image with personal fields](acceptance-scenarios.md#scenario-card-compare) | [P27](build-plan/04-review-correct-and-approve-a-collector.md#phase-27) |
| [Monday, Tuesday, and Thursday queue example](acceptance-scenarios.md#scenario-queue-reorder) | [P61](build-plan/06-review-multiple-businesses-independently.md#phase-61), [P62](build-plan/06-review-multiple-businesses-independently.md#phase-62) |
| [Last review for a person](acceptance-scenarios.md#scenario-empty-queue) | [P34](build-plan/04-review-correct-and-approve-a-collector.md#phase-34), [P62](build-plan/06-review-multiple-businesses-independently.md#phase-62) |
