using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;
using PTS.Application.Common.Security;

namespace PTS.Application.Features.Kyc.Review;

[RequirePermission(Permissions.Kyc.Review)]
public sealed record GetKycReviewDetailQuery(Guid Reference) : IQuery<KycReviewDetail>;

public sealed class GetKycReviewDetailQueryHandler(
    IKycSubmissionRepository submissions,
    ICurrentUser user
) : IQueryHandler<GetKycReviewDetailQuery, KycReviewDetail>
{
    public async Task<Result<KycReviewDetail>> Handle(
        GetKycReviewDetailQuery request,
        CancellationToken ct
    )
    {
        if (user.Id is not { } reviewerId)
            return Error.Unauthorized(
                "auth.unauthenticated",
                "You must be logged in to review KYC."
            );

        var submission = await submissions.FindForReviewAsync(reviewerId, request.Reference, ct);
        return submission is null
            ? Error.NotFound("kyc.submission_not_found", "The KYC Submission was not found.")
            : KycReviewDetail.From(submission);
    }
}
