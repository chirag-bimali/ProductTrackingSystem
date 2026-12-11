namespace PTS.Application.Features.Kyc.Queries.GetKycLocations;

public sealed record MunicipalityChoice(
    int Id,
    string NameEn,
    string NameNp,
    IReadOnlyList<WardChoice> Wards
);
