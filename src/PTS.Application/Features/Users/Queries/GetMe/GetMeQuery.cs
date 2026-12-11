using PTS.Application.Authorization;
using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Users.Queries.GetMe;

[DenyAccess]
public record GetMeQuery() : IQuery<GetMeQueryResult>;
