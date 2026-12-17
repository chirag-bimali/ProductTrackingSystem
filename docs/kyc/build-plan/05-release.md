# 5. Portal and release checks

[KYC V1 build plan](../build-plan.md) · [Acceptance scenarios](../acceptance-scenarios.md) · [Local test setup](../implementation.md#local-run-and-verification)

### 14. Verify the API against the new journeys

Update the existing HTTP and PostgreSQL tests as each feature lands. Replace assertions that require four owner roles, deny collectors all KYC access or link an existing factory. Retain coverage for ownership, rollback, concurrency and municipal assignment.

**Depends on** [P11](03-submit-and-review.md#11-return-the-approved-result-to-its-owner), [P13](04-corrections.md#13-move-a-corrected-case-only-on-successful-resubmission)

- [ ] Run [applicant scenarios](../acceptance-scenarios.md#applicant-paths) from registration to the approved read for all three paths. Include a mixed-type establishment, a non-factory shop, both farm proofs and a collector rejection.
- [ ] Run [identifier races](../acceptance-scenarios.md#business-identifiers), stale approvals, failed file replacement, final rejection, both transfer outcomes and unauthorized direct requests against disposable PostgreSQL databases. Inspect committed results from a fresh session.

### 15. Verify the database transition

Generate and verify EF Core migrations locally as the model changes. Keep new migration files out of Git. Test the final schema on a fresh database and rehearse the account transition on a disposable copy of the existing schema.

**Depends on** [P14](#14-verify-the-api-against-the-new-journeys)

- [ ] Verify catalogue seeding, ownership constraints, independent identifier uniqueness and approval relationships. Confirm no pending model changes after applying the local migrations.
- [ ] Verify that former owner registrations cannot activate the new flow or silently transfer past KYC. Preserve unrelated accounts and records. Resolve any existing email or contact collisions before rollout and demonstrate recovery from a failed transition.

### 16. Complete the portal and verify the release

Connect submission, review, corrections and approved reads to the new forms. Exercise the [review controls](../local-admin-review.md#which-controls-are-available) as an applicant and as Local Admins in two municipalities, using separate browser sessions.

**Depends on** [P07](02-first-unit.md#07-let-applicants-register-and-resume-in-the-portal), [P11](03-submit-and-review.md#11-return-the-approved-result-to-its-owner), [P13](04-corrections.md#13-move-a-corrected-case-only-on-successful-resubmission)

- [ ] Complete the three paths in English and Nepali at desktop and mobile widths. Verify Devanagari input, evidence comparison, sequential decisions, rejection reasons, correction limits, reassignment and stale-screen recovery.
- [ ] Verify the owner sees the approved unit and types, the Farmer sees the farm and the collector sees activation without a business form. Refresh and sign in again to confirm the saved outcome.

## Milestone check

Use the [local setup](../implementation.md#local-run-and-verification) with synthetic documents, `PTS_AUTH_TEST_POSTGRES`, `PTS_KYC_BROWSER_TESTS=1` and Playwright Chromium. Run from the repository root:

```powershell
dotnet build PTS.slnx
dotnet test tests/PTS.Application.Tests/PTS.Application.Tests.csproj
dotnet test tests/PTS.API.Tests/PTS.API.Tests.csproj
```

Record the revision, commands and passed, failed or skipped checks. A skipped database or browser journey remains unverified. Release requires P01–P16, including the temporary rejection decision. Update the [implementation guide](../implementation.md) and [authorization handbook](../../authorization/README.md) to match the verified code.
