# 7. Verify onboarding end to end

[Plan index](../build-plan.md) · Depends on [ordered review](05-review-and-correct.md) and [municipal transfer](06-transfer-a-correction.md)

Use synthetic documents, a disposable PostgreSQL database and independent applicant/reviewer sessions. Run from the repository root:

~~~powershell
dotnet build PTS.slnx
dotnet test tests/PTS.Application.Tests/PTS.Application.Tests.csproj
dotnet test tests/PTS.API.Tests/PTS.API.Tests.csproj
~~~

See the [approval test setup](../implementation.md#trace-a-personal-kyc-approval) for the database environment variable. A build or existing passing test does not establish that a new scenario works.

| Check | Evidence to collect |
|---|---|
| Permissions | All four owner roles can apply; Collector login still works but onboarding reads and writes do not; Customers remain outside KYC. Only authorized Local Admins decide assigned cases. |
| Applicant journey | For one initial business of each type, resume a partial draft, fail and then pass combined submission, and verify routing from the business address. Exercise both valid farm proof kinds in separate runs. |
| Section decisions | Follow both correction loops; check stable IDs, unchanged files in the locked section, citizenship reservation, history, and business access before and after final approval. |
| Transfer | Run both outcomes in [the transfer checklist](06-transfer-a-correction.md); use direct file reads and stale screens as well as the UI. |
| Integrity and retries | Race first saves, citizenship reservation and review decisions. Retry submit and approval. Fail a file replacement and business creation; verify the persisted outcome in a fresh context. |
| UI | Compare current evidence to its section on narrow screens. Exercise correction and transfer in English and Nepali; confirm a name entered in Devanagari survives save and resume. |

Record the build revision and observed outcome for each [acceptance scenario](../acceptance-scenarios.md). Distinguish passed, failed and not exercised (including unavailable UI or database checks). Initial onboarding is the release boundary: do not demonstrate additional businesses or introduce a Collector KYC workflow.

## Observed in the implementation worktree

The .NET 10 solution build and full test suite passed with PostgreSQL and headless Chromium enabled: **43 application tests and 26 API/integration tests**, with none skipped. EF reported no pending model changes after generating the local migrations. The database fixtures applied migrations to disposable databases, not to the development database.

| Release check | Where the result can be reproduced |
|---|---|
| Draft, file and submission paths | [Owner onboarding tests](../../../tests/PTS.API.Tests/OwnerOnboardingTests.cs) exercise all four roles, correction locks, failed land-proof replacement and approved access. [Integrity tests](../../../tests/PTS.API.Tests/OnboardingIntegrityTests.cs) cover first-save retries, discard, invalid first upload, document removal, ownership and citizenship-number contention. |
| Evidence requirements | [Personal file policy](../../../tests/PTS.Application.Tests/KycDocumentFilePolicyTests.cs) and [business evidence tests](../../../tests/PTS.Application.Tests/BusinessEvidenceTests.cs) cover content/extension checks, size limits, PDF page count and the ownership-or-lease rule. |
| Review, transfer and history | The [integrity tests](../../../tests/PTS.API.Tests/OnboardingIntegrityTests.cs) check queue ordering, stale decisions, a transferred identity rejection racing business approval, rollback and factory linkage. The four-role HTTP journey exercises both transferred-review outcomes. |
| Applicant and reviewer UI | The [browser test](../../../tests/PTS.API.Tests/KycBrowserTests.cs) exercises a Farmer and two municipal reviewers at 390px width, English and Nepali controls, a persisted Devanagari name, a lease upload, document preview, transfer, decision history and final business access. |
