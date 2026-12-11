using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.MaterialCategories.Queries.GetAllMaterialCategories;

[DenyAccess]
public sealed record GetAllMaterialCategoriesQuery()
    : IQuery<List<MaterialCategoryResult>>;
