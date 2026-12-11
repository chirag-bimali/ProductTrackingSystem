using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;
using PTS.Application.Features.Materials.Queries.GetAllMaterials;

namespace PTS.Application.Features.Materials.Queries.GetMaterialById;

[DenyAccess]
public sealed record GetMaterialByIdQuery(Guid MaterialId) : IQuery<MaterialResult>;
