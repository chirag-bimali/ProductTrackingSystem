using PTS.Domain.Entities;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Queries.GetKycSubmissionReceipt;

public sealed record KycSubmissionReceipt(
    Guid SubmissionReference,
    Guid BusinessProfileId,
    int ReviewMunicipalityId,
    PersonalKycReceipt PersonalKyc,
    BusinessKycReceipt BusinessKyc
)
{
    internal static KycSubmissionReceipt From(
        KycSubmission submission,
        Ward? personalWard = null,
        Ward? businessWard = null
    )
    {
        var personal = submission.Applications.OfType<PersonalKycApplication>().Single();
        var business = submission.Applications.OfType<BusinessKycApplication>().Single();

        return new(
            submission.Reference,
            submission.BusinessProfileId,
            submission.ReviewMunicipalityId,
            new(
                personal.Id,
                personal.Status.ToString(),
                personal.BirthDateBs,
                personal.BirthDateAd,
                personal.CitizenshipIssueDateBs,
                personal.CitizenshipIssueDateAd,
                personal.CitizenshipIssuingDistrictId,
                KycWardLocation.From(personalWard ?? personal.Ward),
                GetDocuments(personal),
                personal.RejectionReason
            ),
            new(
                business.Id,
                business.Status.ToString(),
                business.Status == KycStatus.Pending && personal.Status != KycStatus.Approved,
                KycWardLocation.From(businessWard ?? business.Ward),
                GetDocuments(business)
            )
        );
    }

    private static IReadOnlyList<KycDocumentReceipt> GetDocuments(KycApplication application) =>
        application
            .Documents.OrderBy(document => document.Category)
            .Select(document => new KycDocumentReceipt(
                document.Id,
                document.Category.ToString(),
                KycPageReceipt.FromDocument(document)
            ))
            .ToList();
}

public sealed record PersonalKycReceipt(
    Guid ApplicationId,
    string Status,
    string BirthDateBs,
    DateOnly BirthDateAd,
    string CitizenshipIssueDateBs,
    DateOnly CitizenshipIssueDateAd,
    int CitizenshipIssuingDistrictId,
    KycWardLocation Address,
    IReadOnlyList<KycDocumentReceipt> Documents,
    string? RejectionReason
);

public sealed record BusinessKycReceipt(
    Guid ApplicationId,
    string Status,
    bool WaitingForPersonalKycApproval,
    KycWardLocation PrimaryLocation,
    IReadOnlyList<KycDocumentReceipt> Documents
);

public sealed record KycDocumentReceipt(
    Guid DocumentId,
    string Category,
    IReadOnlyList<KycPageReceipt> Pages
);

public sealed record KycPageReceipt(int PageNumber, string Label)
{
    internal static IReadOnlyList<KycPageReceipt> FromDocument(KycDocument document) =>
        document
            .Pages.OrderBy(page => page.PageNumber)
            .Select(page => new KycPageReceipt(page.PageNumber, page.Label.ToString()))
            .ToList();
}

public sealed record KycWardLocation(int WardId, int MunicipalityId, int DistrictId, int ProvinceId)
{
    internal static KycWardLocation From(Ward ward) =>
        new(
            ward.Id,
            ward.MunicipalityId,
            ward.Municipality.DistrictId,
            ward.Municipality.District.ProvinceId
        );
}
