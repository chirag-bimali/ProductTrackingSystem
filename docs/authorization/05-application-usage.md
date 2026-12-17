# 05 — Existing application usage

[Handbook home](README.md) · [Permissions](03-permissions.md) · [Policies](04-policies.md) · [Tests](08-testing-and-troubleshooting.md)

## Complete request declaration inventory

This inventory was produced from the current `PTS.Application/Features` source by searching every `[PublicAccess]`, `[DenyAccess]`, `[RequirePermission]`, and `[RequirePolicy]`. The request types—not their handlers—carry the application-layer declarations.

### Public requests

| Request | Declaration | Why this mechanism |
|---|---|---|
| [`LoginCommand`](../../src/PTS.Application/Features/Authentication/Commands/Login/LoginCommand.cs#L7) | `[PublicAccess]` | A caller needs to submit credentials before having a token. |
| [`RegisterCommand`](../../src/PTS.Application/Features/Authentication/Commands/Register/RegisterCommand.cs#L6) | `[PublicAccess]` | Registration is an anonymous entry point. |

Both are in [LoginCommand.cs](../../src/PTS.Application/Features/Authentication/Commands/Login/LoginCommand.cs#L7) and [RegisterCommand.cs](../../src/PTS.Application/Features/Authentication/Commands/Register/RegisterCommand.cs#L6). The HTTP `AuthController` is also `[AllowAnonymous]`; see [its route](../../src/PTS.API/Controllers/AuthController.cs#L11). Login credentials are still validated by the login handler; “public” means no authentication/permission gate, not no input or credential checks.

### Explicitly disabled requests

`[DenyAccess]` is a deliberate fail-closed declaration. With a complete identity, `AuthorizationService` returns `auth.forbidden`; anonymous calls normally stop earlier at the authentication decorator and return 401.

| Feature | Disabled query |
|---|---|
| Locations | [`GetAllProvinceQuery`](../../src/PTS.Application/Features/Locations/Queries/GetAllProvinceQuery/GetAllProvinceQuery.cs#L7), [`GetAllDistrictByProvinceIdQuery`](../../src/PTS.Application/Features/Locations/Queries/GetAllDistrictByProvinceIdQuery/GetAllDistrictByProvinceIdQuery.cs#L6), [`GetAllMunicipalityByDistrictIdQuery`](../../src/PTS.Application/Features/Locations/Queries/GetAllMunicipalityByDistrictIdQuery/GetAllMunicipalityByDistrictIdQuery.cs#L7), [`GetAllWardByMunicipalityIdQuery`](../../src/PTS.Application/Features/Locations/Queries/GetAllWardByMunicipalityIdQuery/GetAllWardByMunicipalityIdQuery.cs#L6) |
| Materials | [`GetAllMaterialsQuery`](../../src/PTS.Application/Features/Materials/Queries/GetAllMaterials/GetAllMaterialsQuery.cs#L6), [`GetMaterialByIdQuery`](../../src/PTS.Application/Features/Materials/Queries/GetMaterialById/GetMaterialByIdQuery.cs#L7) |
| Material categories | [`GetAllMaterialCategoriesQuery`](../../src/PTS.Application/Features/MaterialCategories/Queries/GetAllMaterialCategories/GetAllMaterialCategoriesQuery.cs#L6), [`GetMaterialCategoryByIdQuery`](../../src/PTS.Application/Features/MaterialCategories/Queries/GetMaterialCategoryById/GetMaterialCategoryByIdQuery.cs#L7) |
| Units | [`GetAllUnitsQuery`](../../src/PTS.Application/Features/Units/Queries/GetAllUnits/GetAllUnitsQuery.cs#L6), [`GetUnitByIdQuery`](../../src/PTS.Application/Features/Units/Queries/GetUnitById/GetUnitByIdQuery.cs#L7) |
| Unit categories | [`GetAllUnitCategoriesQuery`](../../src/PTS.Application/Features/UnitCategories/Queries/GetAllUnitCategories/GetAllUnitCategoriesQuery.cs#L6) |
| Users | [`GetMeQuery`](../../src/PTS.Application/Features/Users/Queries/GetMe/GetMeQuery.cs#L6) |

The listing does not infer a future reason for each disabled endpoint. It records only current source behavior.

### Permission-protected KYC requests

| Capability | Request types | Additional check after permission |
|---|---|---|
| `kyc.apply` | [`SaveKycDraftCommand`](../../src/PTS.Application/Features/Kyc/Commands/SaveKycDraft/SaveKycDraftCommand.cs#L6), [`UploadKycDocumentCommand`](../../src/PTS.Application/Features/Kyc/Commands/UploadKycDocument/UploadKycDocumentCommand.cs#L7), [`RemoveKycDocumentCommand`](../../src/PTS.Application/Features/Kyc/Commands/RemoveKycDocument/RemoveKycDocumentCommand.cs#L6), [`DiscardKycDraftCommand`](../../src/PTS.Application/Features/Kyc/Commands/DiscardKycDraft/DiscardKycDraftCommand.cs#L9), [`SubmitKycCommand`](../../src/PTS.Application/Features/Kyc/Commands/SubmitKyc/SubmitKycCommand.cs#L6), [`GetMyKycQuery`](../../src/PTS.Application/Features/Kyc/Queries/GetMyKyc/GetMyKycQuery.cs#L6) | Handlers/repositories derive the actor ID from `IAuthenticatedCurrentUser`, scope data to that owner, check role/business kind, editability, document slot, and status as appropriate. |
| `kyc.approve` | [`GetReviewQueueQuery`](../../src/PTS.Application/Features/Kyc/Queries/GetReviewQueue/GetReviewQueueQuery.cs#L6), [`GetApplicantReviewQuery`](../../src/PTS.Application/Features/Kyc/Queries/GetApplicantReview/GetApplicantReviewQuery.cs#L6) | Review reader filters the queue/detail to cases assigned to the caller’s municipality. |
| `kyc.approve` + [`Kyc.ApplicationReview`](04-policies.md#kycapplicationreview) | [`ApproveKycCommand`](../../src/PTS.Application/Features/Kyc/Commands/ApproveKyc/ApproveKycCommand.cs#L7), [`RejectKycCommand`](../../src/PTS.Application/Features/Kyc/Commands/RejectKyc/RejectKycCommand.cs#L6) | Policy verifies current reviewer assignment to the application; writer transaction rechecks assignment, decision state, and version. |
| `kyc.file.read` | [`OpenKycDocumentQuery`](../../src/PTS.Application/Features/Kyc/Queries/OpenKycDocument/OpenKycDocumentQuery.cs#L6) | Handler tries an owner-scoped document lookup for applicant roles, then an assigned-reviewer lookup for roles with review permission. Missing or inaccessible files are returned as `kyc.document_not_found`. |
| `kyc.locations` | [`GetKycLocationsQuery`](../../src/PTS.Application/Features/Kyc/Queries/GetKycLocations/GetKycLocationsQuery.cs#L6) | The [handler](../../src/PTS.Application/Features/Kyc/Queries/GetKycLocations/GetKycLocationsHandler.cs#L6) reads the location choices; no resource policy is declared. |
| `business.operate` + [`Kyc.BusinessAccess`](04-policies.md#kycbusinessaccess) | [`GetMyBusinessQuery`](../../src/PTS.Application/Features/Kyc/Queries/GetMyBusiness/GetMyBusinessQuery.cs#L8) | Policy requires an approved business for the actor; handler returns that actor’s business. |

### Permission-protected non-KYC requests

| Capability | Request types | Allowed roles according to current `RoleGrants` |
|---|---|---|
| `units.create`, `units.update`, `units.delete` | [`CreateUnitCommand`](../../src/PTS.Application/Features/Units/Commands/CreateUnit/CreateUnitCommand.cs#L6), [`UpdateUnitCommand`](../../src/PTS.Application/Features/Units/Commands/UpdateUnit/UpdateUnitCommand.cs#L6), [`DeleteUnitCommand`](../../src/PTS.Application/Features/Units/Commands/DeleteUnit/DeleteUnitCommand.cs#L6) | `SuperAdmin` |
| `material_categories.create`, `.update`, `.delete` | [`CreateMaterialCategoryCommand`](../../src/PTS.Application/Features/MaterialCategories/Commands/CreateMaterialCategory/CreateMaterialCategoryCommand.cs#L6), [`UpdateMaterialCategoryCommand`](../../src/PTS.Application/Features/MaterialCategories/Commands/UpdateMaterialCategory/UpdateMaterialCategoryCommand.cs#L6), [`DeleteMaterialCategoryCommand`](../../src/PTS.Application/Features/MaterialCategories/Commands/DeleteMaterialCategory/DeleteMaterialCategoryCommand.cs#L6) | `SuperAdmin` |
| `materials.create`, `.update`, `.delete` | [`CreateMaterialCommand`](../../src/PTS.Application/Features/Materials/Commands/CreateMaterial/CreateMaterialCommand.cs#L7), [`UpdateMaterialCommand`](../../src/PTS.Application/Features/Materials/Commands/UpdateMaterial/UpdateMaterialCommand.cs#L7), [`DeleteMaterialCommand`](../../src/PTS.Application/Features/Materials/Commands/DeleteMaterial/DeleteMaterialCommand.cs#L6) | `SuperAdmin` |
| `local_admin.create` | [`CreateLocalAdminCommand`](../../src/PTS.Application/Features/Users/Commands/CreateLocalAdmin/CreateLocalAdminCommand.cs#L6) | `SuperAdmin` |
| `local_admin.read_all` | [`GetAllLocalAdminQuery`](../../src/PTS.Application/Features/Users/Queries/GetAllLocalAdmin/GetAllLocalAdminQuery.cs#L6) | `SuperAdmin` |

## KYC review and resource scoping

### Approval and rejection

The request type carries both gates. This is the current declaration from [`ApproveKycCommand.cs`](../../src/PTS.Application/Features/Kyc/Commands/ApproveKyc/ApproveKycCommand.cs#L7):

```csharp
[RequirePermission(Permissions.Kyc.Approve)]
[RequirePolicy(KycPolicyNames.ApplicationReview, nameof(ApplicationId))]
public sealed record ApproveKycCommand(
    Guid ApplicationId,
    uint ExpectedVersion,
    bool Business = false
) : ICommand;
```

`ExpectedVersion` is not the policy resource ID; `ApplicationId` is. The writer uses the version later as a concurrency guard.

1. `KycReviewController` requires an authenticated principal and dispatches approve/reject commands.
2. The command declaration requires `kyc.approve` and the `Kyc.ApplicationReview` policy on `ApplicationId`.
3. The application service obtains role names from the database, requires a role mapped to `kyc.approve`, extracts `ApplicationId`, and evaluates `ReviewerAssignedToApplication`.
4. The rule asks `KycReviewReader` whether the current actor is a Local Admin assigned to the case's current municipality.
5. `ApproveKycHandler`/`RejectKycHandler` pass the current actor ID and command to `KycReviewWriter`.
6. The writer locks the personal application row, rechecks reviewer assignment, checks expected version and valid section status, records the decision/history, then commits.

Failure at steps 1–3 produces HTTP 401/403. A stale version yields conflict (409); a review no longer assigned to the actor can yield not found (404). A successful write returns 204 through the controller. See [review controller](../../src/PTS.API/Controllers/KycReviewController.cs#L11), [review reader](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L19), and [review writer](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewWriter.cs#L43).

### Review reads

`GetReviewQueueQuery` and `GetApplicantReviewQuery` require `kyc.approve` without a named policy. Their handlers pass the caller's ID to `KycReviewReader`. [`AssignedCases`](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L19) matches the caller's Local Admin assignment to the case's review municipality and requires a first submission. Detail returns `null` outside that scope, which the handler maps to `kyc.review_not_found`.

Only the queue requires a section in `PendingReview`. [Applicant detail](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L83) and [file reads](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L51) can still return saved corrections to the assigned reviewer before resubmission. [KYC V1 requires those changes to stay private](../kyc/local-admin-review.md#transfer-and-stale-screens).

The query for an applicant accepts a `UserId`, but that client-supplied ID never establishes authority; the reader still scopes the result to the signed-in reviewer's assignment.

### Actor identity in application handlers

The broad permission only admits a role to the feature. These handlers then use the authenticated actor's ID as the scope passed to persistence:

| Request path | Handler's actor-bound operation |
|---|---|
| Save or update KYC draft | [`SaveKycDraftCommandHandler`](../../src/PTS.Application/Features/Kyc/Commands/SaveKycDraft/SaveKycDraftCommandHandler.cs#L8) passes `currentUser.Id` and the optional case ID to owner-scoped create/update repository methods. |
| Upload/remove document | [`UploadKycDocumentHandler`](../../src/PTS.Application/Features/Kyc/Commands/UploadKycDocument/UploadKycDocumentHandler.cs#L8) validates the file before passing `currentUser.Id` to the writer; [`RemoveKycDocumentHandler`](../../src/PTS.Application/Features/Kyc/Commands/RemoveKycDocument/RemoveKycDocumentHandler.cs#L8) passes actor ID, case ID, and document ID to the same writer. |
| Discard draft | [`DiscardKycDraftHandler`](../../src/PTS.Application/Features/Kyc/Commands/DiscardKycDraft/DiscardKycDraftCommand.cs#L12) passes actor ID and case ID to `IKycDraftRepository.DiscardAsync`. |
| Submit application | [`SubmitKycHandler`](../../src/PTS.Application/Features/Kyc/Commands/SubmitKyc/SubmitKycHandler.cs#L8) passes actor ID and case ID to the submission repository. |
| Read own KYC | [`GetMyKycQueryHandler`](../../src/PTS.Application/Features/Kyc/Queries/GetMyKyc/GetMyKycQueryHandler.cs#L8) reads only the current actor's draft; no draft becomes `kyc.case_not_found`. |
| Review queue/detail | [`GetReviewQueueHandler`](../../src/PTS.Application/Features/Kyc/Queries/GetReviewQueue/GetReviewQueueHandler.cs#L8) and [`GetApplicantReviewHandler`](../../src/PTS.Application/Features/Kyc/Queries/GetApplicantReview/GetApplicantReviewHandler.cs#L8) pass actor ID to reviewer-scoped reads. |
| Approve/reject | [`ApproveKycHandler`](../../src/PTS.Application/Features/Kyc/Commands/ApproveKyc/ApproveKycHandler.cs#L8) and [`RejectKycHandler`](../../src/PTS.Application/Features/Kyc/Commands/RejectKyc/RejectKycHandler.cs#L8) pass actor ID to the review writer. |
| Business read | [`GetMyBusinessHandler`](../../src/PTS.Application/Features/Kyc/Queries/GetMyBusiness/GetMyBusinessHandler.cs#L7) reads the approved business for the current actor. |
| Document open | [`OpenKycDocumentQueryHandler`](../../src/PTS.Application/Features/Kyc/Queries/OpenKycDocument/OpenKycDocumentQueryHandler.cs#L10) uses actor ID in owner/reviewer document-key lookups. |

This binding is why a request's `UserId`/`CaseId`/`DocumentId` is not accepted as proof of ownership by itself. The persistence method pairs the supplied target with the authenticated actor.

### Business document access

`OpenKycDocumentQuery` first passes the generic `kyc.file.read` permission gate. Its handler then looks up role names again:

- If any role grants `kyc.apply`, it tries `GetOwnedDocumentKeyAsync(actorId, documentId)`.
- Only a reviewer with no applicant assignment can use `GetReviewDocumentKeyAsync(actorId, documentId)`. A failed applicant lookup cannot grant access through a second role.
- It opens the file only after one scoped lookup returns a key. Otherwise it returns `kyc.document_not_found`.

The reviewer file lookup joins documents through `PersonalKycApplicationId`. That scopes the lookup to the assigned case's personal application. In the current model, each business-evidence document also stores that same personal application ID alongside its `BusinessKycApplicationId`, so the reviewer query can find both personal and business evidence for the assigned case. If the domain later supports multiple business applications per owner/case, tighten the lookup to the relevant business application too. See [KycDocument](../../src/PTS.Domain/Entities/Kyc/KycDocument.cs#L3), [document relation configuration](../../src/PTS.Infrastructure/Persistence/Configurations/KycDocumentConfiguration.cs#L7), and [review-file query](../../src/PTS.Infrastructure/Persistence/Repositories/Kyc/Reviews/KycReviewReader.cs#L51).

## Role-to-business mapping is adjacent, not a policy

[`KycApplicantRequirements.ForUserAsync`](../../src/PTS.Application/Features/Kyc/Policies/KycApplicantRequirements.cs) requires one current applicant role. `Farmer` selects Farm, `BusinessAccount` starts without a unit type, and `Collector` has no business section. The [applicant read](../../src/PTS.Infrastructure/Persistence/Repositories/KycApplicantCase.cs) and [write lock](../../src/PTS.Infrastructure/Persistence/Repositories/KycApplicationLock.cs) check the saved path as well as ownership. This mapping is separate from named authorization policies.

Applicant access depends on three checks:

```text
kyc.apply grant -> may enter the feature
KycApplicantRequirements.ForUserAsync -> which single account path applies?
repository ownership/state rules -> may this actor edit this specific draft now?
```

The KYC business requirements helper likewise validates document slots and submission completeness; it is not itself an authorization policy. See [BusinessKycRequirements.cs](../../src/PTS.Application/Features/Kyc/Policies/BusinessKycRequirements.cs#L5).

## Controller-level usage

| Controller | ASP.NET declaration | Dispatcher declarations still apply? |
|---|---|---|
| `AuthController` | `[AllowAnonymous]` | Yes. Login/Register requests are additionally `[PublicAccess]` and still use validators/handlers. |
| `KycController` | `[Authorize]` | Yes. Every dispatched command/query still checks its application declaration. |
| `KycReviewController` | `[Authorize]` | Yes. Review command permission and resource policy still run after MVC authorization. |

Other MVC controllers do not carry `[Authorize]` in the current source, but their dispatched requests still pass through the application authentication and authorization decorators. See [controller attribute search results summarized in source reference](06-source-reference.md#http-host-and-controllers).

`GetMeQuery` is marked `[DenyAccess]`, so normal dispatcher use is denied before [`GetMeQueryHandler`](../../src/PTS.Application/Features/Users/Queries/GetMe/GetMeQueryHandler.cs#L8) runs. The handler also contains its own `ICurrentUser` authentication check; that is an additional guard for direct invocation, not the current normal route behavior.
