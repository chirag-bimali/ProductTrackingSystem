using FluentValidation;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;
using PTS.Application.Common.Security;

namespace PTS.Application.Features.Kyc.Review;

[RequirePermission(Permissions.Kyc.Review)]
public sealed record GetKycReviewQueueQuery(int PageNumber = 1, int PageSize = 10)
    : IQuery<KycReviewQueue>;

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

public sealed class GetKycReviewQueueQueryValidator : AbstractValidator<GetKycReviewQueueQuery>
{
    public GetKycReviewQueueQueryValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetKycReviewQueueQueryHandler(
    IKycSubmissionRepository submissions,
    ILocalAdminRepository localAdmins,
    ICurrentUser user
) : IQueryHandler<GetKycReviewQueueQuery, KycReviewQueue>
{
    public async Task<Result<KycReviewQueue>> Handle(
        GetKycReviewQueueQuery request,
        CancellationToken ct
    )
    {
        if (user.Id is not { } reviewerId || await localAdmins.GetByIdAsync(reviewerId, ct) is null)
            return Error.Forbidden(
                "kyc.review_assignment_required",
                "A Local Admin municipality assignment is required to review KYC."
            );

        return await submissions.GetReviewQueueAsync(
            reviewerId,
            request.PageNumber,
            request.PageSize,
            ct
        );
    }
}
