# File a first-time Retail KYC Submission

Sign in through `/api/auth/login`. Send the access token as `Authorization: Bearer <token>` when filing or retrieving a receipt.

## File and retrieve a submission

Send `POST /api/kyc/submissions` as `multipart/form-data`. This endpoint files Personal KYC and Retail Business KYC together. Use these text fields:

| Fields | Values |
| --- | --- |
| `requestId` | A caller-generated UUID. Reuse it when retrying the same filing. |
| `businessProfileId` | Optional UUID of an existing Retail Business Profile the Applicant owns. Omit it to create a new profile. |
| `legalNameEn`, `legalNameNp` | Personal legal names in English and Nepali. |
| `birthDateBs`, `citizenshipIssueDateBs` | Bikram Sambat dates as `yyyy-MM-dd`, supported from 1901 to 2199 BS. Dates cannot be after today in Nepal, and issue date cannot precede birth. |
| `citizenshipNumber`, `citizenshipIssuingDistrictId`, `personalAddressWardId` | Citizenship number as text and IDs from the existing location API. |
| `businessNameEn`, `businessNameNp`, `businessPrimaryWardId` | English and Nepali business names and the business's primary ward ID. For an existing profile, match the profile's names and ward. |
| `shopRegistrationNumber`, `panVatNumber` | Identifiers as text; keep leading zeroes, letters and punctuation. |

Use these file fields:

| Field | Files |
| --- | --- |
| `citizenshipFront`, `citizenshipBack` | One distinct file for each side. |
| `citizenshipPage` | Optional, repeat for additional citizenship pages. The citizenship files keep their relative multipart order and front/back labels. |
| `portrait` | One JPEG or PNG. |
| `shopRegistration`, `panVat` | One or more files per category. Repeat a field to include additional pages in order. |

All other evidence accepts JPEG (`.jpg` or `.jpeg`), PNG (`.png`) and PDF (`.pdf`). File signatures must match the extension. Each file must be non-empty and at most 5 MiB; the combined evidence is capped at 25 MiB and the full request at 26 MiB.

A successful POST returns `201 Created` and the receipt URL in `Location`. The `data` in the API response includes `submissionReference`, `businessProfileId`, `reviewMunicipalityId`, `personalKyc` and `businessKyc`. Each application has its own `applicationId` and `Pending` status. `businessKyc.waitingForPersonalKycApproval` is initially `true`. The receipt returns the original BS dates and the converted date-only AD dates, both ward hierarchies, and evidence categories and page labels. The business ward determines the review municipality.

`GET /api/kyc/submissions/{submissionReference}` returns that receipt to the Applicant who filed it. An identical POST with the same Applicant and `requestId` returns the existing receipt. A different payload using that identifier, or a second initial filing for the same Business Profile, receives `409 Conflict`.

## Review Personal KYC and download evidence

Use a Local Admin's bearer token to call the review endpoints. The API checks the `kyc.review` permission and the Local Admin's stored municipality assignment against the filing's review municipality.

| Request | Result |
| --- | --- |
| `GET /api/kyc/review/submissions?pageNumber=1&pageSize=10` | A newest-first page of the municipality's filings, with separate Personal and Business KYC statuses and a scoped total count. `pageSize` is 1–100. |
| `GET /api/kyc/review/submissions/{submissionReference}` | The two applications' submitted inputs, ordered evidence references and statuses. A decided Personal application includes its reviewer ID and decision time. |
| `POST /api/kyc/review/submissions/{submissionReference}/personal/{applicationId}/decision` | Decide the Personal application version identified in the detail. Returns `204 No Content`. |

The decision body is JSON: `{"decision":"Approved"}` or `{"decision":"Rejected","rejectionReason":"The back of the citizenship document is unreadable."}`. A rejection reason is required and must be at most 1,000 characters. Self-review returns `403 Forbidden`; an already-decided or mismatched Personal version returns `409 Conflict`. The Applicant's receipt shows `personalKyc.status` and `personalKyc.rejectionReason`. Business KYC remains pending; after Personal approval its `waitingForPersonalKycApproval` flag becomes `false`.

For each `documentId` and `pageNumber` shown in the detail or receipt, use `GET /api/kyc/submissions/{submissionReference}/documents/{documentId}/pages/{pageNumber}`. The Applicant who owns the filing and authorized Local Admins for its municipality receive the evidence as a private, non-cacheable attachment. A filing or page outside a caller's scope returns `404 Not Found` on these scoped lookups.

## Configure and migrate

Set `KycStorage__RootPath` (configuration key `KycStorage:RootPath`) to an absolute path on a private local volume outside the repository, application content root, and web root. Give the API's service account access to the directory. The API writes the evidence under generated keys; the receipt contains no filenames or storage paths.

Use the normal API connection and JWT settings and apply the EF migrations before serving KYC traffic:

```sh
dotnet ef database update --project src/PTS.Infrastructure --startup-project src/PTS.API
```

`PreKycBaseline` provisions the original schema on an empty database. It adopts a complete pre-KYC installation without running DDL on its existing tables and rejects a partial pre-KYC schema. `AddRetailKyc` adds the KYC tables and references the existing accounts and locations. The baseline cannot be rolled back because it may represent existing data.

`AddPersonalKycReview` adds Personal KYC decision metadata and grants `kyc.review` to the existing `LocalAdmin` role. This grant does not depend on running the development seeders. The migration cannot be rolled back after a decision has been recorded because that would remove its audit data.

If the process stops during a filing or the database connection is lost during commit, staged evidence may remain on disk. After an uncertain commit, the service retains those files so a committed receipt cannot lose its evidence. Check database references before removing any such files.

## Run the API integration tests

Set `PTS_TEST_POSTGRES` to a PostgreSQL connection string to an existing maintenance database, for example `Host=127.0.0.1;Port=<port>;Username=<user>;Password=<password>;Database=postgres`. The role needs `CREATEDB`. The tests create and clean up their own databases and temporary storage directories and use the real HTTP and JWT endpoints. Run:

```sh
dotnet test PTS.slnx
```
