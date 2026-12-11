using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Kyc.Commands.SaveKycDraft;

[RequirePermission(Permissions.Kyc.Apply)]
public sealed record SaveKycDraftCommand(
    string? LegalName = null,
    DateOnly? DateOfBirth = null,
    string? CitizenshipNumber = null,
    int? ResidentialMunicipalityId = null,
    int? ResidentialWardId = null,
    string? ResidentialAddressLine = null,
    BusinessDraft? Business = null,
    bool ReplacePersonal = false
) : ICommand<SavedKycDraft>
{
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid? CaseId { get; init; }
}

public sealed record SavedKycDraft(
    Guid CaseId,
    Guid PersonalKycApplicationId,
    Guid? BusinessKycApplicationId = null
);
