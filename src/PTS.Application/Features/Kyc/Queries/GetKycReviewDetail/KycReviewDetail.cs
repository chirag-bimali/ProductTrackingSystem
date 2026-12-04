using PTS.Application.Features.Kyc.Queries.GetKycSubmissionReceipt;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Queries.GetKycReviewDetail;

public sealed record KycReviewDetail(
    Guid SubmissionReference,
    Guid BusinessProfileId,
    int ReviewMunicipalityId,
    DateTimeOffset SubmittedAt,
    PersonalKycReviewDetail PersonalKyc,
    BusinessKycReviewDetail BusinessKyc
)
{
    internal static KycReviewDetail From(KycSubmission submission)
    {
        var personal = submission.Applications.OfType<PersonalKycApplication>().Single();
        var business = submission.Applications.OfType<BusinessKycApplication>().Single();
        return new(
            submission.Reference,
            submission.BusinessProfileId,
            submission.ReviewMunicipalityId,
            submission.SubmittedAt,
            new(
                personal.Id,
                personal.Status.ToString(),
                personal.NameEn,
                personal.NameNp,
                personal.BirthDateBs,
                personal.BirthDateAd,
                personal.CitizenshipIssueDateBs,
                personal.CitizenshipIssueDateAd,
                personal.CitizenshipIssuingDistrictId,
                KycWardLocation.From(personal.Ward),
                GetDocuments(personal),
                personal.ReviewedById,
                personal.DecidedAt,
                personal.RejectionReason
            ),
            new(
                business.Id,
                business.Status.ToString(),
                submission.BusinessProfile.Type.ToString(),
                business.NameEn,
                business.NameNp,
                KycWardLocation.From(business.Ward),
                GetDocuments(business)
            )
        );
    }

    private static IReadOnlyList<KycReviewDocument> GetDocuments(KycApplication application) =>
        application
            .Documents.OrderBy(document => document.Category)
            .Select(document => new KycReviewDocument(
                document.Id,
                document.Category.ToString(),
                document.Number,
                KycPageReceipt.FromDocument(document)
            ))
            .ToList();
}

public sealed record PersonalKycReviewDetail(
    Guid ApplicationId,
    string Status,
    string LegalNameEn,
    string LegalNameNp,
    string BirthDateBs,
    DateOnly BirthDateAd,
    string CitizenshipIssueDateBs,
    DateOnly CitizenshipIssueDateAd,
    int CitizenshipIssuingDistrictId,
    KycWardLocation Address,
    IReadOnlyList<KycReviewDocument> Documents,
    Guid? ReviewedById,
    DateTimeOffset? DecidedAt,
    string? RejectionReason
);

public sealed record BusinessKycReviewDetail(
    Guid ApplicationId,
    string Status,
    string BusinessType,
    string BusinessNameEn,
    string BusinessNameNp,
    KycWardLocation PrimaryLocation,
    IReadOnlyList<KycReviewDocument> Documents
);

public sealed record KycReviewDocument(
    Guid DocumentId,
    string Category,
    string? Number,
    IReadOnlyList<KycPageReceipt> Pages
);
