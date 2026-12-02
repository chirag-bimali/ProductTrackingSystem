namespace PTS.Application.Features.Kyc.Queries.GetKycReviewQueue;

public sealed record KycReviewQueue(
    IReadOnlyList<KycReviewQueueItem> Items,
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages
);

public sealed record KycReviewQueueItem(
    Guid SubmissionReference,
    string BusinessNameEn,
    string BusinessNameNp,
    DateTimeOffset SubmittedAt,
    string PersonalKycStatus,
    string BusinessKycStatus
);
