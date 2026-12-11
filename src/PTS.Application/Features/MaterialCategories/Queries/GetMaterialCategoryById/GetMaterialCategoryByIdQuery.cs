using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;
using PTS.Application.Features.MaterialCategories.Queries.GetAllMaterialCategories;

namespace PTS.Application.Features.MaterialCategories.Queries.GetMaterialCategoryById;

[DenyAccess]
public sealed record GetMaterialCategoryByIdQuery(Guid MaterialCategoryId)
    : IQuery<MaterialCategoryResult>;
