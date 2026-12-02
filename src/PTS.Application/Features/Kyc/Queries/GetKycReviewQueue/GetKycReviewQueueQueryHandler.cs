using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.GetKycReviewQueue;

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
