namespace PTS.Application.Features.Kyc.Queries.GetMyKyc;

public sealed record MyKycDraft(
    Guid? CaseId,
    Guid PersonalKycApplicationId,
    string Status,
    string? LegalName,
    DateOnly? DateOfBirth,
    string? CitizenshipNumber,
    int? ResidentialMunicipalityId,
    int? ResidentialWardId,
    string? ResidentialAddressLine,
    IReadOnlyList<KycDocumentMetadata> Documents,
    string? RejectionReason,
    BusinessDetails? Business = null
);
