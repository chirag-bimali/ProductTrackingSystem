using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.GetKycLocations;

public sealed class GetKycLocationsHandler(IKycLocationReader reader)
    : IQueryHandler<GetKycLocationsQuery, List<MunicipalityChoice>>
{
    public async Task<Result<List<MunicipalityChoice>>> Handle(
        GetKycLocationsQuery query,
        CancellationToken ct
    ) => await reader.ListAsync(ct);
}
