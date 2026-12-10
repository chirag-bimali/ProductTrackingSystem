using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Kyc.Queries.GetReviewQueue;

public sealed record GetReviewQueueQuery : IQuery<List<ReviewQueueItem>>;

public sealed record ReviewQueueItem(
    Guid UserId, string? LegalName, int ReadyApplicationCount, string ApplicationKind, DateTime? ReadyForReviewAt
);
