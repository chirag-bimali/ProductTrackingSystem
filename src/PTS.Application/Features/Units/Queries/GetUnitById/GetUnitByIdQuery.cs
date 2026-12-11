using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;
using PTS.Application.Features.Units.Queries.GetAllUnits;

namespace PTS.Application.Features.Units.Queries.GetUnitById;

[DenyAccess]
public sealed record GetUnitByIdQuery(Guid UnitId) : IQuery<UnitResult>;
