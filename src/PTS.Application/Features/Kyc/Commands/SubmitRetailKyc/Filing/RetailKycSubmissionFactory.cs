using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Dates;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Filing;

internal sealed record RetailKycSubmissionResult(
    KycSubmission Submission,
    BusinessProfile? NewProfile
);

internal static class RetailKycSubmissionFactory
{
    public static RetailKycSubmissionResult Create(
        Guid applicantId,
        RetailKycFields fields,
        RetailKycDates dates,
        RetailKycLocations locations,
        BusinessProfile? profile,
        RetailKycDocuments documents,
        string fingerprint
    )
    {
        BusinessProfile? newProfile = null;
        var resolvedProfile = profile;
        if (resolvedProfile is null)
        {
            newProfile = new BusinessProfile(
                applicantId,
                BusinessType.Retail,
                fields.BusinessNameEn,
                fields.BusinessNameNp,
                locations.BusinessWard.Id
            );
            resolvedProfile = newProfile;
        }

        var personal = new PersonalKycApplication(
            fields.LegalNameEn,
            fields.LegalNameNp,
            locations.PersonalWard.Id,
            dates.BirthDate.Bs,
            dates.BirthDate.Ad,
            dates.CitizenshipIssueDate.Bs,
            dates.CitizenshipIssueDate.Ad,
            fields.CitizenshipIssuingDistrictId,
            [
                documents.Create(KycDocumentCategory.Citizenship, fields.CitizenshipNumber),
                documents.Create(KycDocumentCategory.Portrait),
            ]
        );

        var business = new BusinessKycApplication(
            resolvedProfile,
            [
                documents.Create(
                    KycDocumentCategory.ShopRegistration,
                    fields.ShopRegistrationNumber
                ),
                documents.Create(KycDocumentCategory.PanVat, fields.PanVatNumber),
            ]
        );

        var submission = new KycSubmission(
            resolvedProfile,
            fields.RequestId,
            fingerprint,
            locations.BusinessWard.MunicipalityId,
            personal,
            business
        );

        return new(submission, newProfile);
    }
}
