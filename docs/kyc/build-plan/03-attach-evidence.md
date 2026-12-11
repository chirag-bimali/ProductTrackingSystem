# 3. Attach the right evidence for each owner

[Plan index](../build-plan.md) · Depends on [owner drafts](02-save-and-resume.md)

**Outcome:** The owner can upload evidence in any order and return later without losing a successful upload.

| Section | Current evidence slots |
|---|---|
| Personal, for all four owner roles | Citizenship front, citizenship back, personal photo: three separate images |
| Retail, Wholesale, Factory | PAN certificate and business registration certificate: two separate slots |
| Farm | One **Proof of Land Use** slot. Its kind is **Land Ownership Document** or **Land Lease Agreement**. |

- [x] Apply the [format and size rules](../forms-and-documents.md#which-file-goes-in-which-slot) to the actual content as well as its extension. Personal slots accept JPEG or PNG up to 5 MB each. A one-page business document uses an image up to 5 MB; an eligible multi-page document uses one ordered PDF up to 15 MB.
- [x] Allow the first successful upload to create the owner draft. Store bytes privately and serve them through a case-authorized read. Persist one current file per slot; removing a file from an editable section does not disturb other slots.
- [x] For a farm, allow an empty draft slot but require exactly one proof on submission. Store the selected kind with its file; a failed ownership-to-lease replacement must preserve the old kind **and** the old file.
- [x] Show upload, replacement and removal results in the applicant form. Reuse the existing [file policy tests](../../../tests/PTS.Application.Tests/KycDocumentFilePolicyTests.cs) for common image checks; exercise business formats and typed farm evidence separately.

**Verify:** For personal images and business PDFs, try the exact limit, one byte over, and a file with the wrong content for its extension. Reopen the draft after a failed replacement. For Farm, try neither proof, either proof alone, and both together; only either kind alone satisfies the submission rule. Verify these checks through Submit in [phase 4](04-submit-and-route.md).
