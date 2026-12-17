# Domain model

[Back to the KYC guide](README.md)

An application is the record the applicant edits. A case connects it to onboarding and its assigned municipality. A review is a decision about one application. This mapping covers **initial owner onboarding**: the personal and business applications each retain their own evidence, status and history. The [independent collector path](application-lifecycle.md#independent-collector) has no business application.

## Relationships

| Relationship | Initial onboarding |
|---|---|
| Owner → case | At most one initial business onboarding case per owner. Both sections belong to that owner. |
| Case → sections | One personal application and one business application on initial submission. |
| Case → municipality | Unassigned in draft; on submission use the first Business Unit’s operating municipality or the farm municipality. |
| Section → evidence and history | Each current document and each immutable decision belongs to exactly one section. |
| Business KYC approval → `Business` | Exactly one per approved application. A Business Account also registers its first `BusinessUnit` in the same transaction. |

<a name="rule-case-shape"></a>A draft case can exist before municipality assignment or selection of unit types. Additional-business creation is not exposed.

## Business and Business Units

`Business` is the legal entity. Approval is a state of `BusinessKycApplication`. A Business Account holder drafts exactly one initial unit as part of Business KYC; neither the Business nor its unit exists until approval. The [decision record](../adr/0013-register-business-and-first-unit.md) explains why the unit points to its Business.

```text
Business
└── BusinessUnit (one at onboarding; many supported)
    ├── Location
    ├── BusinessUnitTypeAssignment (one per selected type)
    │   └── BusinessUnitType
    └── FactoryDetails (only for Factory)
```

| Entity | Fields and constraints |
|---|---|
| <a name="rule-business-entity"></a>`Business` | `Id`, `OwnerUserId`, unique `BusinessKycApplicationId`. Derive the owner from the case. The approved application supplies the name, registered address, PAN and registration number for the whole Business. |
| `BusinessUnit` | `Id`, `BusinessId`, `Name`, `LocationId`. Each unit belongs to one Business. Multiple units of the same type can share that business identity. |
| `Location` | The unit’s operating municipality, matching ward, detailed address and GPS coordinates. Store independently of the registered address, even when the values match. |
| `BusinessUnitType` | Database catalogue with `Id`, unique `Code` and `Name`. Predefine Factory, Wholesale and Retail. Applicants select existing entries. |
| `BusinessUnitTypeAssignment` | Composite key `(BusinessUnitId, BusinessUnitTypeId)`. Require at least one selection. Any combination is valid; each pair occurs once. |
| `FactoryDetails` | `BusinessUnitId` is both primary key and foreign key. Require exactly one row with a nonblank `FactoryType` when Factory is selected, and no row otherwise. |

Create the Business, first unit, location, assignments and applicable factory details together with the approval decision and history. Failure rolls back the entire write. Retrying the same approval cannot add another unit. The certificates and establishment proof stay with the approved KYC application.

## Application records

Field names below describe a proposed relational mapping. PTS uses GUIDs for users and locations and integer IDs for municipalities and wards. Use the repository’s UTC timestamp convention for events. Draft fields may be empty until submission.

| Field | Meaning |
|---|---|
| `PersonalKycApplication.Id` | Stable identity application ID across drafts, reviews, and corrections |
| `UserId` | Owner, unique within personal applications |
| `LegalName`, `DateOfBirth`, `CitizenshipNumber` | Submitted identity details. Preserve the citizenship number as text. Use a date-only value for birth date. |
| `ResidentialAddress` | Home municipality, ward and optional street/tole. Determines review routing for independent collectors only. |
| `BusinessKycApplication.Id` | Stable business application ID. Retain this ID through corrections and reassignment. |
| `OwnerUserId` | User applying for this business, captured from the authenticated account on draft creation |
| `BusinessName`, `RegisteredAddress` | Legal business details, separate from the first unit’s operating location. |
| `PanNumber`, `RegistrationNumber` | Business-level identifiers. [Check each independently and reserve both together](forms-and-documents.md#business-identifier-conflicts). |
| First Business Unit draft | One [set of unit details](forms-and-documents.md#first-business-unit) on Business KYC, including selected type IDs and the factory description when applicable. It shares the section’s status, review and correction allowance. |
| Farm application | The separate farm path uses the farm name, farm address, free-text farm type and Proof of Land Use. Farm is not a Business Unit Type. |

### Fields common to both applications

| Field or read value | Semantics |
|---|---|
| `Status` | Current application status, including whether the applicant can edit or the admin can decide |
| `CreatedAt`, `UpdatedAt` | Creation and last modification of the application |
| `SubmittedAt` | Latest successful submission or resubmission of this application. Empty during the initial draft. |
| `ReviewedBy`, `ReviewedAt` | Latest completed review. These can be read from review history. |
| `RejectionReason` | Show the reason for the current rejection to the applicant. When reviewing a correction, read the prior reason from history. |
| Correction allowance | Each section permits one successful resubmission. Track it across changes of municipality and unit types. |
| <a name="rule-ready-time"></a>`ReadyForReviewAt` | Proposed queue timestamp. Set when an application actually enters `PendingReview`, including a waiting business released by personal approval. |
| <a name="rule-version"></a>`Version` | Proposed concurrency token. An admin acts on the version they opened. A resubmission makes older review screens stale. |

The timestamps answer different questions. If Maya submits both forms on Monday and her identity is approved on Friday, the business was submitted on Monday but ready for a business decision on Friday.

## Related records

| Entity | Fields and relationships | When it is written |
|---|---|---|
| `KycCase` | `Id`, `PersonalKycApplicationId`, `BusinessKycApplicationId` on submission, optional `ReviewMunicipalityId`, `CreatedAt`, optional `SubmittedAt` | Create on first save or first successful upload. Set the municipality on submission. On an address correction, update the current assignment during resubmission. Proposed meaning of case `SubmittedAt` is the first onboarding submission. |
| <a name="rule-owned-file"></a>`KycDocument` | `Id`, owning application, `DocumentType`, `FileReference`, `UploadedAt`. Suggested metadata includes content type and byte size. | One current file per [application and slot](forms-and-documents.md#which-file-goes-in-which-slot). Business KYC holds the PAN certificate, registration certificate and one establishment proof for the first unit, regardless of its types. Keep the proof kind with the file for establishment proof or farm Proof of Land Use. |
| <a name="rule-history"></a>`KycReviewHistory` | `Id`, reviewed application, `ReviewedByUserId`, `ReviewMunicipalityId`, `Decision`, `Reason`, `ReviewedAt` | Append once per accepted approval or rejection. Capture the deciding municipality, including when a receiving reviewer rejects a prior personal approval. Never update a past decision to represent the new outcome. A reason is mandatory for rejection. |

In the existing portal, every [document](../../src/PTS.Domain/Entities/Kyc/KycDocument.cs) and [decision](../../src/PTS.Domain/Entities/Kyc/KycReviewHistory.cs) carries `PersonalKycApplicationId`. A non-null `BusinessKycApplicationId` identifies a business entry; otherwise the entry belongs to Personal KYC. The shared personal ID alone does not identify the owning section.

### Example after a rejection and correction

| Record | Example value |
|---|---|
| Personal application P7 | Maya, approved |
| Business application B42 | Maya Retail, approved after correction |
| Case C12 | P7 + B42, current review municipality Lalitpur |
| Current registration document for B42 | The clear replacement image |
| Review history for B42, earlier decision | Kathmandu admin, rejected, “Registration certificate is unreadable”, original decision time |
| Review history for B42, later decision | Lalitpur admin, approved, later decision time |
| `Business` | One business referencing B42 and Maya’s user ID |
| `BusinessUnit` | One shop linked by `BusinessId`, with a Retail assignment and no `FactoryDetails` |

This example assumes Maya also corrected the shop municipality on resubmission. Both decision entries remain readable. The v1 model has no requirement to recover the blurry file or reconstruct every earlier field value.

## Constraints that affect behavior

- <a name="rule-one-personal"></a>Enforce one personal application per user, one case per business application, and one actual business per approved source application. Repeated first saves or uploads reuse the initial draft.
- <a name="rule-ownership-match"></a>In a business case, the personal owner and business owner must match. Associate every document and review with exactly one application.
- Enforce citizenship-number uniqueness across the personal applications currently reserving a number. Draft and rejected records can contain the same number. Rejection releases the reservation in the same write that records rejection.
- <a name="rule-concurrent-second"></a>Do not allow another business draft or submission in this release, even after personal approval.
- <a name="rule-role-check"></a>Authorize the applicant through their account. For Business Accounts, validate the selected unit types against the catalogue on the server. Unit types neither come from staff roles nor confer staff permissions.
- Reuse the existing user, role assignment, municipality, ward, location, and local admin records. Domain application status controls KYC. The existing `User.VerificationStatus` flag alone cannot represent both section statuses.

Existing source definitions are available in [User.cs](../../src/PTS.Domain/Entities/Identities/User.cs), [LocalAdmin.cs](../../src/PTS.Domain/Entities/Identities/LocalAdmin.cs) and [Location.cs](../../src/PTS.Domain/Entities/Location.cs). The [earlier implementation](implementation.md) links a factory profile; the Business Account flow replaces that onboarding link with the unit relationships above.
