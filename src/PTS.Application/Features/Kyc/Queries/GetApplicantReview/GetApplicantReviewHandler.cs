using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.GetApplicantReview;

public sealed class GetApplicantReviewHandler(
    IAuthenticatedCurrentUser currentUser,
    IKycReviewReader reader
) : IQueryHandler<GetApplicantReviewQuery, ApplicantReview>
{
    public async Task<Result<ApplicantReview>> Handle(
        GetApplicantReviewQuery query,
        CancellationToken ct
    )
    {
        var review = await reader.GetApplicantAsync(currentUser.Id, query.UserId, ct);
        if (review is null)
            return Error.NotFound("kyc.review_not_found", "The applicant review was not found.");
        return review;
    }
}
