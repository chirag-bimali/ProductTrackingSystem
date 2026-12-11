namespace PTS.Application.Features.Kyc.Queries.GetKycLocations;

public interface IKycLocationReader
{
    Task<List<MunicipalityChoice>> ListAsync(CancellationToken ct);
}
