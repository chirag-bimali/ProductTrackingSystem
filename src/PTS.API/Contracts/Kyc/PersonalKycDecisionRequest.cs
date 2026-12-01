using System.Text.Json.Serialization;
using PTS.Domain.Entities.Kyc;

namespace PTS.API.Contracts.Kyc;

public sealed record PersonalKycDecisionRequest(
    [property: JsonConverter(typeof(JsonStringEnumConverter<KycStatus>))] KycStatus Decision,
    string? RejectionReason
);
