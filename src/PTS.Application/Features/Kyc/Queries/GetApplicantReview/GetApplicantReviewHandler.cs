using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.GetApplicantReview;

public sealed class GetApplicantReviewHandler(IAuthenticatedCurrentUser currentUser, IKycReviewReader reader)
    : IQueryHandler<GetApplicantReviewQuery, ApplicantReview>
{
    public async Task<Result<ApplicantReview>> Handle(GetApplicantReviewQuery query, CancellationToken ct)
    {
        if (!currentUser.IsInRole("LocalAdmin"))
            return Error.Forbidden("kyc.local_admin_required", "Only local admins can review KYC applications.");

        var review = await reader.GetApplicantAsync(currentUser.Id, query.UserId, ct);
        if (review is null)
            return Error.NotFound("kyc.review_not_found", "The applicant review was not found.");
        return review;
    }
}
