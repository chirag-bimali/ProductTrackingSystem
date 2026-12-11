using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Kyc.Queries.GetReviewQueue;

[RequirePermission(Permissions.Kyc.Approve)]
public sealed record GetReviewQueueQuery : IQuery<List<ReviewQueueItem>>;
