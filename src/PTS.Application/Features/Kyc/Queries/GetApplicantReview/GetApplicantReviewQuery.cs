using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Kyc.Queries.GetApplicantReview;

public sealed record GetApplicantReviewQuery(Guid UserId) : IQuery<ApplicantReview>;

public sealed record ApplicantReview(
    Guid UserId,
    Guid CaseId,
    Guid PersonalKycApplicationId,
    string Status,
    uint Version,
    string? LegalName,
    DateOnly? DateOfBirth,
    string? CitizenshipNumber,
    int? ResidentialMunicipalityId,
    int? ResidentialWardId,
    string? ResidentialAddressLine,
    bool CanApprove,
    bool CanReject,
    IReadOnlyList<KycDocumentMetadata> Documents,
    string? PreviousRejectionReason
);
