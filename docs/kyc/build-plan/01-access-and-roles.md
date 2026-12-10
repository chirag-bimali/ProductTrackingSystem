# 1. Establish applicant and reviewer permissions

[Plan index](../build-plan.md) · No prerequisite

**Outcome:** A business owner can enter onboarding. Being signed in is not itself permission to apply, review documents, or operate a business.

- [ ] Bring the role catalogue and application-layer permission grants into line with [the participant list](../README.md#who-participates). Add Retailer and Wholesaler to new and already-seeded installations without duplicating roles or replacing assignments.
- [ ] Use the signed-in owner’s assigned role to select Farm, Retail, Wholesale, or Factory. A Factory Admin applies as a business owner. Do not accept an owner ID, business type, or reviewer municipality in the request as proof of authority.
- [ ] Use the existing application authorization service for applicant commands and reads. Reconcile the [existing applicant policy](../../../src/PTS.Application/Features/Kyc/Policies/KycApplicantRequirements.cs) with these permissions: a Collector can log in but has no onboarding access. Do not introduce a controller-only block or Collector-specific conditions in queries. Customers remain outside KYC.
- [ ] Keep municipal review permissions separate from applicant permissions. As each read or write is enabled, enforce case ownership or current reviewer assignment as appropriate. Do not grant business operation as part of applicant onboarding access.

**Verify:** Seed a fresh database and an existing one twice. Sign in with each owner role and exercise the onboarding permission. Use a Collector session directly against applicant operations as they become available: no case, file or decision may be created or returned. An ordinary applicant cannot decide a review. Use two Local Admin accounts in different municipalities for later assignment checks.
