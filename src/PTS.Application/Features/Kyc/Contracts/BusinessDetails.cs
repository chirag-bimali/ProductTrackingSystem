using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc;

public sealed record BusinessDraft(
    string? Name = null,
    int? MunicipalityId = null,
    int? WardId = null,
    string? AddressLine = null,
    string? PanNumber = null,
    string? RegistrationNumber = null,
    string? Classification = null,
    bool ReplaceFields = false
);

public sealed record BusinessDetails(
    Guid Id,
    string Kind,
    string Status,
    string? Name,
    int? MunicipalityId,
    int? WardId,
    string? AddressLine,
    string? PanNumber,
    string? RegistrationNumber,
    string? Classification,
    bool TransferredForReview
)
{
    public static BusinessDetails From(BusinessKycApplication b) =>
        new(
            b.Id,
            b.Kind.ToString(),
            b.Status.ToString(),
            b.Name,
            b.MunicipalityId,
            b.WardId,
            b.AddressLine,
            b.PanNumber,
            b.RegistrationNumber,
            b.Classification,
            b.TransferredForReview
        );
}

public sealed record ReviewEntry(
    string Section,
    string Decision,
    string? Reason,
    Guid ReviewerId,
    int MunicipalityId,
    DateTime ReviewedAt
);
