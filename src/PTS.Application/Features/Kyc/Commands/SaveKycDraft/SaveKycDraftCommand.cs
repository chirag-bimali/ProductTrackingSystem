using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Kyc.Commands.SaveKycDraft;

public sealed record SaveKycDraftCommand(
    string? LegalName = null,
    DateOnly? DateOfBirth = null,
    string? CitizenshipNumber = null,
    int? ResidentialMunicipalityId = null,
    int? ResidentialWardId = null,
    string? ResidentialAddressLine = null
) : ICommand<SavedKycDraft>
{
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid? CaseId { get; init; }
}

public sealed record SavedKycDraft(Guid CaseId, Guid PersonalKycApplicationId);
