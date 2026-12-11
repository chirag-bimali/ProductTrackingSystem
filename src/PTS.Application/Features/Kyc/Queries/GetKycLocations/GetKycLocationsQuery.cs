using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Kyc.Queries.GetKycLocations;

[RequirePermission(Permissions.Kyc.Locations)]
public sealed record GetKycLocationsQuery : IQuery<List<MunicipalityChoice>>;
