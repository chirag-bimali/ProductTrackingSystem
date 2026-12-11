using PTS.Application.Authorization;

namespace PTS.Application.Features.Locations.Queries.GetAllMunicipalityByDistrictIdQuery;

using PTS.Application.Abstractions.Messaging;

[DenyAccess]
public record GetAllMunicipalityByDistrictIdQuery(int DistrictId)
    : IQuery<List<MunicipalityResult>>;
