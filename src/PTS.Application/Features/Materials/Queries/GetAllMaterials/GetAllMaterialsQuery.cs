using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Materials.Queries.GetAllMaterials;

[DenyAccess]
public sealed record GetAllMaterialsQuery() : IQuery<List<MaterialResult>>;
