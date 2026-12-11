using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Locations.Queries.GetAllWardByMunicipalityIdQuery;

[DenyAccess]
public record GetAllWardByMunicipalityIdQuery(int MunicipalityId) : IQuery<List<WardResult>>;
