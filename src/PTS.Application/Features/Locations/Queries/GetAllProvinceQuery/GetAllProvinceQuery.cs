using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;
using PTS.Domain.Entities;

namespace PTS.Application.Features.Locations.Queries.GetAllProvinceQuery;

[DenyAccess]
public record GetAllProvinceQuery() : IQuery<List<ProvinceResult>>;
