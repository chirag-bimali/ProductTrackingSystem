# Link factory onboarding to an existing factory without creating a partial profile

**Earlier implementation.** [ADR-0013](0013-register-business-and-first-unit.md) supersedes this approach for Business Account onboarding.

KYC approves a business; it does not collect all the data needed to create an operational Factory, such as its establishment date and contact details. Factory approval therefore creates the same approved business record as other owner roles and, when an existing Factory has the same PAN and owner, links to it in the approval transaction. If the PAN belongs to a different owner, approval fails without recording a decision; if there is no matching Factory, the business is approved without a Factory link.

This keeps existing factory records intact and avoids fabricating profile fields or requiring factory owners to provide documents beyond the agreed onboarding form. A later operational profile workflow is separate from initial KYC.
