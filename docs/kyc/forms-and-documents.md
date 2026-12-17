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

Owners and independent collectors use the same citizenship evidence. National ID support is deferred. Owners submit both sections together. An independent collector submits only Personal KYC, using the home municipality for review.

## Business form

For a Business Account, enter the **PAN and business registration number** first. [Check both before continuing](#business-identifier-conflicts). Then enter the business name and registered address (municipality, matching ward and address line) and upload the PAN certificate and business registration certificate. Collect these once for the Business, including for a small shop. The [Local Admin verifies ownership](local-admin-review.md#business-verification).

### First Business Unit

Add exactly one physical establishment to the same Business KYC form. Collect the following once, even if all three types apply:

| Field | Required at submission |
|---|---|
| Unit name | The name of this establishment. |
| Unit types | Select at least one: <a name="rule-factory"></a>**Factory** (manufacturing or processing), <a name="rule-wholesale"></a>**Wholesale** (supplying resellers, including distribution by dealers), <a name="rule-retail"></a>**Retail** (selling directly to customers at this location). Any combination is valid. |
| Operating address | Municipality, matching ward and detailed address. The selected operating municipality determines who reviews both sections. |
| GPS coordinates | Use the device’s current location or select the site manually on a map. The pin does not override the selected municipality. |
| Establishment proof | One document identifying this location: factory registration certificate, property ownership document, or rental or lease agreement. Neither business certificate alone satisfies this slot. |
| Factory type | Show and require this free-text description only when Factory is selected. “Ginger processing” does not prevent processing turmeric within the same approved activity. |

**Same as registered business address** is optional. While checked, edits to the registered address also update the unit address. Uncheck to enter a different address. GPS and establishment proof remain required. Store the two addresses independently after approval.

Applicants can change the selected types in drafts and during [Business KYC corrections](application-lifecycle.md#correcting-and-resubmitting). Keep common fields and uploads. Confirm before discarding a completed factory description when Factory is removed. Validate the final selection on the server.

### Farm form

<a name="rule-farm"></a>Farmers supply a farm name, farm address (municipality and matching ward), farm type and exactly one Proof of Land Use.

**Farm name.** A name is required but may be informal, such as “Sita’s Ginger Farm”. Two farms in the same municipality may share a name. The Local Admin distinguishes them by the applicants, farm addresses and land-use documents. A matching name alone is no reason to reject either application.

**Farm type.** The required description does not restrict crop choices. A farmer who lists “ginger farm” can switch to turmeric or add potatoes on the same land without repeating Personal or Business KYC. Production records identify the crops actually grown.

**Proof of Land Use.** Each farm has one proof field. Select **Land Ownership Document** or **Land Lease Agreement** and attach one file of that kind. A draft may have no proof. Submission fails if neither proof is supplied or if both are supplied for the same farm. Show the kind to the reviewer. When switching kinds, update the kind and file together only after a successful upload.

**Multiple plots in one ward.** A farmer may register several plots in the same ward as one farm when one Land Ownership Document covers them all. The Local Admin checks the document manually. The farmer does not register each plot separately.

### Add farm (planned)

A farmer completes Personal KYC once and can add multiple farms under the same business identity. Each farm has its own address, Proof of Land Use and approval status. Review each farm separately.

For example, Sita has an approved farm in Lalitpur and applies to add a leased farm in Bhaktapur. She can keep operating the first farm while [Bhaktapur’s Local Admin reviews the second](local-admin-review.md#additional-farm-review-planned). Approval of the first farm does not authorize the second.

## Which file goes in which slot?

| Slot and source | Applicant uploads | Maximum size |
|---|---|---|
| Citizenship front, citizenship back, personal photo | One image per slot, JPG/JPEG or PNG | 5 MB per image |
| One-page business certificate, establishment proof or Proof of Land Use | One JPG/JPEG or PNG per document | 5 MB per image |
| Multi-page certificate, establishment proof or farm land document | The applicant combines the pages of that document, in order, into one PDF | 15 MB for the whole PDF |

The two sides of the citizenship card always use the two image slots. A three-page lease or ownership document uses one PDF in the Proof of Land Use slot. A one-page PAN certificate and a three-page registration certificate remain two different uploads. <a name="rule-limits"></a>The limit applies separately to each file. Files at the limit are allowed. Use the same byte threshold and unit label in UI and API.

## Saving and changing files

1. <a name="rule-first-save"></a>Uploading a file saves it to the draft immediately. If the first successful action is an upload, create the case and application draft and attach that file. Opening the form alone need not create a record.
2. <a name="rule-wrong-slot"></a>An applicant can remove a file and leave its slot empty while saving a draft. The other slots remain populated. The applicant can return later and continue.
3. <a name="rule-required"></a>Submit validates each required field and slot. Show which slot needs attention and preserve the draft if validation fails.
4. Submitted fields and documents become read-only. During the [one correction per rejected section](application-lifecycle.md#correcting-and-resubmitting), the applicant can replace just the back image and keep the front image and personal photo.
5. A replacement becomes the current file once the upload succeeds. Preserve the existing file reference if the replacement fails. An old rejection still shows the reason the admin entered.

Keep format and size validation in one upload policy keyed by document slot. <a name="rule-true-type"></a>Check the actual uploaded type as well as the supplied extension on the server. <a name="rule-storage"></a>Store the bytes in private file storage and the reference in the database. Serve files through an access check tied to their application. The storage provider and physical cleanup strategy are implementation details.

## Citizenship number conflicts

| Personal application status | Effect on another account trying to submit the same number |
|---|---|
| Draft | Both accounts may keep drafts. Check the number when each submits. |
| Pending review | The number is reserved. The second submission fails and its draft remains editable. |
| Approved | The number remains reserved. It is not released by a business rejection or transfer. |
| Rejected | The number is released at rejection. On resubmission, check availability again. |

If two accounts submit the same number concurrently, only one can reserve it. Validate the resubmitting account against other owners so it never conflicts with its own personal application. The citizenship rule applies to the person.

## Business identifier conflicts

Store the PAN and registration number in lowercase and compare each exactly after lowercasing. For example, `REG-001` matches `reg-001`, but `reg-01` and `reg001` are different. Each identifier is independently unique across businesses, regardless of owner, municipality or unit types. Exclude the current application from its own check.

- **Before continuing:** Check both identifiers before opening the rest of the business form. Block progress if either is unavailable. Show all conflicting fields together without identifying another applicant or disclosing case details. Passing this check does not reserve anything.
- **Submission:** Recheck both identifiers and reserve both in the same transaction as submission. If either conflicts, reserve neither new identifier. Concurrent applications sharing either identifier cannot both succeed.
- **Business correction:** Allow the applicant to fix either identifier. Recheck availability on resubmission. A conflict keeps the correction editable and does not use the correction allowance.
- **Approval:** Both identifiers stay with the Business. Its units use that identity without reserving their own copies.
- **Permanent rejection:** Release both reservations and retain the application and decision history.

**Deferred:** Whether a temporary rejection of either section releases the business identifiers while a correction is available. The separate [citizenship number rule](#citizenship-number-conflicts) still applies to Personal KYC.
