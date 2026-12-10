# Domain model

[Back to the KYC guide](README.md)

An application is the record the applicant edits. A case connects that record to onboarding and its assigned municipality. A review is a decision about one application. These have different lifetimes. The initial onboarding case joins one owner’s personal and business applications; each retains its own evidence, status, and decision history.

## Relationships

| Relationship | Initial onboarding |
|---|---|
| Owner → case | At most one initial business onboarding case per owner. Both sections belong to that owner. |
| Case → sections | One personal application and one business application on initial submission. |
| Case → municipality | Unassigned in draft; on submission use the business municipality. |
| Section → evidence and history | Each current document and each immutable decision belongs to exactly one section. |
| Approved business application → business | Approval creates exactly one business; retries cannot create another. |

<a name="rule-case-shape"></a>A draft case can exist before municipality assignment. Additional-business creation is not exposed.

## Application records

Field names below describe a proposed relational mapping. PTS uses GUIDs for users and locations and integer IDs for municipalities and wards. Use the repository’s UTC timestamp convention for events. Draft fields may be empty until submission.

| Field | Meaning |
|---|---|
| `PersonalKycApplication.Id` | Stable identity application ID across drafts, reviews, and corrections |
| `UserId` | Owner, unique within personal applications |
| `LegalName`, `DateOfBirth`, `CitizenshipNumber` | Submitted identity details. Preserve the citizenship number as text. Use a date-only value for birth date. |
| `ResidentialAddress` | Home municipality, ward, and optional street/tole. Never used for review routing. |
| `BusinessKycApplication.Id` | Stable business application ID. Retain this ID through corrections and reassignment. |
| `OwnerUserId` | User applying for this business, captured from the authenticated account on draft creation |
| `BusinessType` | Retail, Wholesale, Factory, or Farm, derived on the server from the fixed business role |
| `BusinessName`, `BusinessAddress` | The business under review and its location. Route the case using its municipality. |
| `PanNumber`, `RegistrationNumber` | Required on submission for Retail, Wholesale, and Factory |
| `FactoryType`, `FarmType` | Free text required for the corresponding business type. Farm uses the name and address fields for its own name and address. |

### Fields common to both applications

| Field or read value | Semantics |
|---|---|
| `Status` | Current application status, including whether the applicant can edit or the admin can decide |
| `CreatedAt`, `UpdatedAt` | Creation and last modification of the application |
| `SubmittedAt` | Latest successful submission or resubmission of this application. Empty during the initial draft. |
| `ReviewedBy`, `ReviewedAt` | Latest completed review. These can be read from review history. |
| `RejectionReason` | Show the reason for the current rejection to the applicant. When reviewing a correction, read the prior reason from history. |
| <a name="rule-ready-time"></a>`ReadyForReviewAt` | Proposed queue timestamp. Set when an application actually enters `PendingReview`, including a waiting business released by personal approval. |
| <a name="rule-version"></a>`Version` | Proposed concurrency token. An admin acts on the version they opened. A resubmission makes older review screens stale. |

The timestamps answer different questions. If Maya submits both forms on Monday and her identity is approved on Friday, the business was submitted on Monday but ready for a business decision on Friday.

## Related records

| Entity | Fields and relationships | When it is written |
|---|---|---|
| `KycCase` | `Id`, `PersonalKycApplicationId`, `BusinessKycApplicationId` on submission, optional `ReviewMunicipalityId`, `CreatedAt`, optional `SubmittedAt` | Create on first save or first successful upload. Set the municipality on submission. On an address correction, update the current assignment during resubmission. Proposed meaning of case `SubmittedAt` is the first onboarding submission. |
| <a name="rule-owned-file"></a>`KycDocument` | `Id`, owning application, `DocumentType`, `FileReference`, `UploadedAt`. Suggested metadata includes content type and byte size. | One current file per application and slot. A successful replacement changes the current file reference. The slot distinguishes citizenship front, citizenship back, personal photo, PAN certificate, business registration certificate, and Proof of Land Use. Store the selected proof kind (ownership or lease) with the one current farm file. |
| <a name="rule-history"></a>`KycReviewHistory` | `Id`, reviewed application, `ReviewedByUserId`, `ReviewMunicipalityId`, `Decision`, `Reason`, `ReviewedAt` | Append once per accepted approval or rejection. Capture the deciding municipality, including when a receiving reviewer rejects a prior personal approval. Never update a past decision to represent the new outcome. A reason is mandatory for rejection. |
| <a name="rule-business-entity"></a>`Business` | `Id`, `OwnerUserId`, unique `BusinessKycApplicationId` | Create only when that business application is approved. Copy ownership from the application. The source application links back to the owner and approved business details. |

The baseline expresses an owning application as `ApplicationType` and `ApplicationId`. For a relational implementation, two nullable foreign keys with a database check requiring exactly one is another way to express the same relationship. It lets the database verify both parent references. Choose one mapping for documents and history. Both personal and business applications can use the same history table.

### Example after a rejection and correction

| Record | Example value |
|---|---|
| Personal application P7 | Maya, approved |
| Business application B42 | Maya Retail, approved after correction |
| Case C12 | P7 + B42, current review municipality Lalitpur |
| Current registration document for B42 | The clear replacement image |
| Review history for B42, earlier decision | Kathmandu admin, rejected, “Registration certificate is unreadable”, original decision time |
| Review history for B42, later decision | Lalitpur admin, approved, later decision time |
| Business | A single business referencing B42 and Maya’s user ID |

This example assumes Maya also corrected the shop municipality on resubmission. Both decision entries remain readable. The v1 model has no requirement to recover the blurry file or reconstruct every earlier field value.

## Constraints that affect behavior

- <a name="rule-one-personal"></a>Enforce one personal application per user, one case per business application, and one actual business per approved source application. Repeated first saves or uploads reuse the initial draft.
- <a name="rule-ownership-match"></a>In a business case, the personal owner and business owner must match. Associate every document and review with exactly one application.
- Enforce citizenship-number uniqueness across the personal applications currently reserving a number. Draft and rejected records can contain the same number. Rejection releases the reservation in the same write that records rejection.
- <a name="rule-concurrent-second"></a>Do not allow another business draft or submission in this release, even after personal approval.
- <a name="rule-role-check"></a>Enforce the role-to-type mapping on the server. The existing user model supports multiple role assignments. The KYC path needs one applicable business role before it can derive a type.
- Reuse the existing user, role assignment, municipality, ward, location, and local admin records. Domain application status controls KYC. The existing `User.VerificationStatus` flag alone cannot represent both section statuses.

Existing source definitions are available in [User.cs](../../src/PTS.Domain/Entities/Identities/User.cs), [LocalAdmin.cs](../../src/PTS.Domain/Entities/Identities/LocalAdmin.cs), [Location.cs](../../src/PTS.Domain/Entities/Location.cs), and [Factory.cs](../../src/PTS.Domain/Entities/Factory.cs).
