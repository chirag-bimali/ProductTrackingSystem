namespace PTS.Application.Features.Kyc.Queries.GetReviewQueue;

public sealed record ReviewQueueItem(
    Guid UserId,
    string? LegalName,
    int ReadyApplicationCount,
    string ApplicationKind,
    DateTime? ReadyForReviewAt
);
