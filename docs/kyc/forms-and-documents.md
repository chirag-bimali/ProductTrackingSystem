# Forms and documents

[Back to the KYC guide](README.md)

## Personal form

The applicant can save a partial form. Submit requires all the following fields and all three personal upload slots.

| Field | What the applicant enters |
|---|---|
| Legal name | The name the reviewer can compare with the citizenship card |
| Date of birth | The date shown on the citizenship document |
| Citizenship number | The applicant’s number, stored as text so formatting and leading zeroes can be preserved |
| Home address | Municipality and ward are required. Street or tole is optional. <a name="rule-ward"></a>The ward must belong to the selected municipality. |
| Citizenship card, front | One JPG/JPEG or PNG |
| Citizenship card, back | One JPG/JPEG or PNG, in its own slot |
| Personal photo | One JPG/JPEG or PNG |

These fields apply to each eligible business owner. Initial submission also requires the complete business section and its evidence.

## Business form

| Type derived from the owner’s role | Required fields | Required document slots |
|---|---|---|
| <a name="rule-retail"></a>Retail | Business name, business address, PAN number, registration number | PAN certificate and business registration certificate |
| <a name="rule-wholesale"></a>Wholesale | Business name, business address, PAN number, registration number | PAN certificate and business registration certificate |
| <a name="rule-factory"></a>Factory | Business name, business address, PAN number, registration number, factory type as free text | PAN certificate and business registration certificate |
| <a name="rule-farm"></a>Farm | Farm name, farm address, farm type as free text | Exactly one Proof of Land Use (see below) |

Retail and Wholesale have distinct requirements in code even though their current fields match. A business address must identify the municipality so PTS can route the case. The existing location model supports municipality, ward, and address line. The personal form’s required and optional address fields were explicitly agreed. Applying the same address controls to businesses is the proposed implementation.

The factory requirements are satisfied by the PAN and registration certificates. For a Farmer, show one **Proof of Land Use** field. Select **Land Ownership Document** or **Land Lease Agreement** and attach one file of that kind. A draft may have no proof. Submission fails if neither proof is supplied or if both are supplied. Show the kind to the reviewer. When switching kinds, update the kind and file together only after a successful upload.

## Which file goes in which slot?

| Slot and source | Applicant uploads | Maximum size |
|---|---|---|
| Citizenship front, citizenship back, personal photo | One image per slot, JPG/JPEG or PNG | 5 MB per image |
| One-page business certificate or Proof of Land Use | One JPG/JPEG or PNG per document | 5 MB per image |
| Multi-page business certificate or farm land document | The applicant combines the pages of that document, in order, into one PDF | 15 MB for the whole PDF |

The two sides of the citizenship card always use the two image slots. A three-page lease or ownership document uses one PDF in the Proof of Land Use slot. A one-page PAN certificate and a three-page registration certificate remain two different uploads. <a name="rule-limits"></a>The limit applies separately to each file. Files at the limit are allowed. Use the same byte threshold and unit label in UI and API.

## Saving and changing files

1. <a name="rule-first-save"></a>Uploading a file saves it to the draft immediately. If the first successful action is an upload, create the case and application draft and attach that file. Opening the form alone need not create a record.
2. <a name="rule-wrong-slot"></a>An applicant can remove a file and leave its slot empty while saving a draft. The other slots remain populated. The applicant can return later and continue.
3. <a name="rule-required"></a>Submit validates each required field and slot. Show which slot needs attention and preserve the draft if validation fails.
4. Submitted fields and documents become read-only. Rejection reopens the affected application. For example, the user can replace just the back photo and keep the front and personal photo.
5. A replacement becomes the current file once the upload succeeds. Preserve the existing file reference if the replacement fails. An old rejection still shows the reason the admin entered.

Keep format and size validation in one upload policy keyed by document slot. <a name="rule-true-type"></a>Check the actual uploaded type as well as the supplied extension on the server. <a name="rule-storage"></a>Store the bytes in private file storage and the reference in the database. The existing prototype notes favor local disk. Serve files through an access check tied to their application. The storage provider and physical cleanup strategy are implementation details.

## Citizenship number conflicts

| Personal application status | Effect on another account trying to submit the same number |
|---|---|
| Draft | Both accounts may keep drafts. Check the number when each submits. |
| Pending review | The number is reserved. The second submission fails and its draft remains editable. |
| Approved | The number remains reserved. It is not released by a business rejection or transfer. |
| Rejected | The number is released at rejection. On resubmission, check availability again. |

If two accounts submit the same number concurrently, only one can reserve it. Validate the resubmitting account against other owners so it never conflicts with its own personal application. The citizenship rule applies to the person. The PAN policy has a separate unresolved case for businesses sharing a PAN.
