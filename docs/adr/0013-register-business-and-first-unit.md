# Register the Business and its first Business Unit together

**Decided for Business Account onboarding · 17 December 2026 · Supersedes [ADR-0001](0001-link-approved-factory-business.md)**

The earlier optional link to one `Factory` made the PAN unique per factory, even though several factories can belong to the same legal business. Keep the PAN and registration number on the business identity. Approval is a decision on the KYC application: it creates one `Business` and its first `BusinessUnit` together, with `BusinessUnit.BusinessId` identifying the owner of each establishment.

A single establishment can manufacture goods and sell them wholesale and retail. Assign the selected types to that unit so it needs only one location and one establishment proof. Keep the required factory description in `FactoryDetails` only for units registered as Factory.

See the [KYC domain model](../kyc/domain-model.md#business-and-business-units) for the relationships and approval rules.
