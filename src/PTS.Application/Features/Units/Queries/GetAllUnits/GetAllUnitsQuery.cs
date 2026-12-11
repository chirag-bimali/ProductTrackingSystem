using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Units.Queries.GetAllUnits;

[DenyAccess]
public sealed record GetAllUnitsQuery() : IQuery<List<UnitResult>>;
