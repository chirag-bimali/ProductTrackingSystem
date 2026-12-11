using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Locations.Queries.GetAllDistrictByProvinceIdQuery;

[DenyAccess]
public record GetAllDistrictByProvinceIdQuery(int ProvinceId) : IQuery<List<DistrictResult>>;
