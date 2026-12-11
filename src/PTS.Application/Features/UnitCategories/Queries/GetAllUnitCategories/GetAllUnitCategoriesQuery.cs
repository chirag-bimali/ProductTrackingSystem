using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.UnitCategories.Queries.GetAllUnitCategories;

[DenyAccess]
public sealed record GetAllUnitCategoriesQuery() : IQuery<List<UnitCategoryResult>>;
