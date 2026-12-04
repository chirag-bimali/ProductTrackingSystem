# Mission: Review the Retail KYC profile-resolution design

## Why

I want to judge whether `RetailKycProfileResolution` is a sound design — its invariants, error semantics, and race handling — so I can defend or change the KYC filing architecture with confidence.

## Success looks like

- Explain, without notes, why `AlreadyFiled` is a successful resolution rather than an error.
- Predict the HTTP outcome of any filing against an existing Business Profile, including concurrent requests.
- Map each guard to the invariant it protects and the layer that enforces it.
- Name the ordering tradeoffs and say what would break if a guard moved.

## Constraints

- Sessions are short and grounded in this repository's code, tests, and docs.
- Primary sources first: code, integration tests, `docs/retail-kyc.md`, ADRs.
- The goal is design judgement, not implementation.

## Out of scope

- Changing the KYC feature during lessons.
- Reviewing evidence validation or file storage, except where they interact with filing.
- General C# or EF Core tutorials unless a design decision needs them.
