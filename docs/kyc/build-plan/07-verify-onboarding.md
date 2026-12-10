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
