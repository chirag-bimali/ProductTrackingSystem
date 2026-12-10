using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Kyc.Queries.GetMyKyc;

public sealed record GetMyKycQuery : IQuery<MyKycDraft>;

public sealed record MyKycDraft(
    Guid CaseId,
    Guid PersonalKycApplicationId,
    string Status,
    string? LegalName,
    DateOnly? DateOfBirth,
    string? CitizenshipNumber,
    int? ResidentialMunicipalityId,
    int? ResidentialWardId,
    string? ResidentialAddressLine,
    IReadOnlyList<KycDocumentMetadata> Documents,
    string? RejectionReason
);
