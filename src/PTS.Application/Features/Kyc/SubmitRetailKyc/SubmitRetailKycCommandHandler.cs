using System.Security.Cryptography;
using System.Text.Json;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;
using PTS.Domain.Entities.Kyc;
using static PTS.Application.Features.Kyc.SubmitRetailKyc.RetailKycValidation;

namespace PTS.Application.Features.Kyc.SubmitRetailKyc;

public sealed class SubmitRetailKycCommandHandler(
    ICurrentUser user,
    IUserRepository users,
    ILocationRepository locations,
    IKycSubmissionRepository submissions
) : ICommandHandler<SubmitRetailKycCommand, KycSubmissionReceipt>
{
    public async Task<Result<KycSubmissionReceipt>> Handle(
        SubmitRetailKycCommand request,
        CancellationToken ct
    )
    {
        if (user.Id is not { } applicantId || await users.GetByIdAsync(applicantId, ct) is null)
            return Error.Unauthorized("auth.unauthenticated", "You must be logged in to file KYC.");

        var fields = request.Fields with
        {
            LegalNameEn = request.Fields.LegalNameEn.Trim(),
            LegalNameNp = request.Fields.LegalNameNp.Trim(),
            CitizenshipNumber = request.Fields.CitizenshipNumber.Trim(),
            BusinessNameEn = request.Fields.BusinessNameEn.Trim(),
            BusinessNameNp = request.Fields.BusinessNameNp.Trim(),
            ShopRegistrationNumber = request.Fields.ShopRegistrationNumber.Trim(),
            PanVatNumber = request.Fields.PanVatNumber.Trim(),
        };
        var dateError = ValidateDates(fields, out var birthDate, out var issueDate);
        if (dateError is not null)
            return dateError;

        var validation = await RetailKycEvidence.ValidateAsync(request.Uploads, ct);
        if (validation is Result<List<ValidatedKycUpload>>.Err invalidEvidence)
            return invalidEvidence.Error;
        var evidence = ((Result<List<ValidatedKycUpload>>.Ok)validation).Value;

        var fingerprint = Fingerprint(fields, evidence);
        var existing = await submissions.FindByRequestIdAsync(applicantId, fields.RequestId, ct);
        if (existing is not null)
            return FromExisting(existing, fingerprint);

        BusinessProfile? profile = null;
        if (fields.BusinessProfileId is { } profileId)
        {
            profile = await submissions.FindOwnedProfileAsync(applicantId, profileId, ct);
            if (profile is null)
                return Error.NotFound(
                    "kyc.business_profile_not_found",
                    "The Business Profile was not found."
                );
            if (await submissions.HasInitialSubmissionAsync(profileId, ct))
                return await ResolveFilingConflictAsync(
                    applicantId,
                    fields.RequestId,
                    fingerprint,
                    ct
                );
            if (profile.Type != BusinessType.Retail)
                return Invalid(
                    nameof(fields.BusinessProfileId),
                    "Select a Retail Business Profile."
                );
            if (profile.PrimaryWardId != fields.BusinessPrimaryWardId)
                return Invalid(
                    nameof(fields.BusinessPrimaryWardId),
                    "Enter the Business Profile's primary ward."
                );
            if (profile.NameEn != fields.BusinessNameEn)
                return Invalid(
                    nameof(fields.BusinessNameEn),
                    "Enter the Business Profile's English name."
                );
            if (profile.NameNp != fields.BusinessNameNp)
                return Invalid(
                    nameof(fields.BusinessNameNp),
                    "Enter the Business Profile's Nepali name."
                );
        }

        if (!await locations.DistrictExistsAsync(fields.CitizenshipIssuingDistrictId, ct))
            return Invalid(
                nameof(fields.CitizenshipIssuingDistrictId),
                "Select an existing citizenship issuing district."
            );
        var personalWard = await locations.GetWardWithParentsAsync(
            fields.PersonalAddressWardId,
            ct
        );
        if (personalWard is null)
            return Invalid(
                nameof(fields.PersonalAddressWardId),
                "Select an existing personal address ward."
            );
        var businessWard = await locations.GetWardWithParentsAsync(
            fields.BusinessPrimaryWardId,
            ct
        );
        if (businessWard is null)
            return Invalid(
                nameof(fields.BusinessPrimaryWardId),
                "Select an existing primary business ward."
            );

        var fileWrites = new List<KycFileWrite>(evidence.Count);
        KycDocument BuildDocument(KycDocumentCategory category, string? number = null)
        {
            var pages = new List<KycDocumentPage>();
            foreach (var file in evidence.Where(file => file.Category == category))
            {
                var key = Guid.NewGuid();
                fileWrites.Add(new(key, file.Upload.OpenReadStream));
                pages.Add(
                    new(pages.Count + 1, file.Label, key, file.ContentType, file.Upload.Length)
                );
            }

            return new(category, number, pages);
        }

        BusinessProfile? newProfile = null;
        if (profile is null)
        {
            newProfile = new(
                applicantId,
                BusinessType.Retail,
                fields.BusinessNameEn,
                fields.BusinessNameNp,
                businessWard.Id
            );
            profile = newProfile;
        }

        var personal = new PersonalKycApplication(
            fields.LegalNameEn,
            fields.LegalNameNp,
            personalWard.Id,
            fields.BirthDateBs,
            birthDate,
            fields.CitizenshipIssueDateBs,
            issueDate,
            fields.CitizenshipIssuingDistrictId,
            [
                BuildDocument(KycDocumentCategory.Citizenship, fields.CitizenshipNumber),
                BuildDocument(KycDocumentCategory.Portrait),
            ]
        );
        var business = new BusinessKycApplication(
            profile,
            [
                BuildDocument(KycDocumentCategory.ShopRegistration, fields.ShopRegistrationNumber),
                BuildDocument(KycDocumentCategory.PanVat, fields.PanVatNumber),
            ]
        );
        var submission = new KycSubmission(
            profile,
            fields.RequestId,
            fingerprint,
            businessWard.MunicipalityId,
            personal,
            business
        );

        if (await submissions.TryFileAsync(submission, newProfile, fileWrites, ct))
            return KycSubmissionReceipt.From(submission, personalWard, businessWard);

        return await ResolveFilingConflictAsync(applicantId, fields.RequestId, fingerprint, ct);
    }

    private async Task<Result<KycSubmissionReceipt>> ResolveFilingConflictAsync(
        Guid applicantId,
        Guid requestId,
        string fingerprint,
        CancellationToken ct
    )
    {
        var existing = await submissions.FindByRequestIdAsync(applicantId, requestId, ct);
        return existing is null
            ? Error.Conflict(
                "kyc.business_profile_already_filed",
                "The Business Profile already has an initial KYC Submission."
            )
            : FromExisting(existing, fingerprint);
    }

    private static Result<KycSubmissionReceipt> FromExisting(
        KycSubmission existing,
        string fingerprint
    ) =>
        existing.RequestFingerprint == fingerprint
            ? KycSubmissionReceipt.From(existing)
            : Error.Conflict(
                "kyc.request_id_conflict",
                "This request identifier was already used for a different filing."
            );

    private static string Fingerprint(RetailKycFields fields, IEnumerable<ValidatedKycUpload> files)
    {
        var normalized = new
        {
            Fields = fields,
            Evidence = files
                .OrderBy(file => file.Category)
                .Select(file => new
                {
                    Category = file.Category.ToString(),
                    Label = file.Label.ToString(),
                    file.ContentType,
                    file.Sha256,
                }),
        };
        return Convert.ToHexString(
            SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(normalized))
        );
    }
}
