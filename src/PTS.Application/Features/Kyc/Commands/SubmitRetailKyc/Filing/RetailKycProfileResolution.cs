using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Response;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Filing;

internal sealed record RetailKycProfileResolutionResult(
    BusinessProfile? Profile,
    bool AlreadyFiled
);

internal static class RetailKycProfileResolution
{
    public static async Task<Result<RetailKycProfileResolutionResult>> ResolveAsync(
        IKycSubmissionRepository submissions,
        Guid applicantId,
        RetailKycFields fields,
        CancellationToken ct
    )
    {
        if (fields.BusinessProfileId is not { } profileId)
            return new RetailKycProfileResolutionResult(null, AlreadyFiled: false);

        var businessProfile = await submissions.FindBusinessProfileOwnedByApplicantAsync(
            applicantId,
            profileId,
            ct
        );
        if (businessProfile is null)
            return RetailKycErrors.BusinessProfileNotFound();

        if (await submissions.HasKycSubmissionForBusinessProfileAsync(profileId, ct))
            return new RetailKycProfileResolutionResult(businessProfile, AlreadyFiled: true);

        if (businessProfile.Type != BusinessType.Retail)
            return RetailKycErrors.Invalid(
                RetailKycFieldNames.BusinessProfileId,
                "Select a Retail Business Profile."
            );

        if (businessProfile.PrimaryWardId != fields.BusinessPrimaryWardId)
            return RetailKycErrors.Invalid(
                RetailKycFieldNames.BusinessPrimaryWardId,
                "Enter the Business Profile's primary ward."
            );

        if (businessProfile.NameEn != fields.BusinessNameEn)
            return RetailKycErrors.Invalid(
                RetailKycFieldNames.BusinessNameEn,
                "Enter the Business Profile's English name."
            );

        if (businessProfile.NameNp != fields.BusinessNameNp)
            return RetailKycErrors.Invalid(
                RetailKycFieldNames.BusinessNameNp,
                "Enter the Business Profile's Nepali name."
            );

        return new RetailKycProfileResolutionResult(businessProfile, AlreadyFiled: false);
    }
}
