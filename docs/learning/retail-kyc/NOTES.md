# Notes

## Preferences

- Mission is design review, not implementation.
- Ground every lesson in this repository's code, tests, docs, and ADRs.
- Use the project's domain language from the root [GLOSSARY.md](../../../GLOSSARY.md).

## Working notes

- Workspace lives in `docs/learning/retail-kyc/`, not the repo root, to keep course artifacts out of the project's documentation layout.
- Lesson 0001 covers the profile decision, ordered guards, and the two layers of race protection.
- Retrieval-check answers are pending. No learning record yet — coverage is not evidence of learning.
- Candidate next lessons:
  1. Request fingerprinting and receipt replay (`RetailKycReplay`, `RetailKycFingerprint`).
  2. Transaction and commit semantics in `TryFileAsync`.
  3. Draft the missing ADR for profile resolution.
- Glossary: add terms only after the user demonstrates they can use them correctly.
