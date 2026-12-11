using PTS.Application.Abstractions.Persistence;

namespace PTS.Application.Authorization.Policies.Kyc;

internal sealed class ReviewerAssignedToApplication(IKycReviewReader reviews) : IAuthorizationRule
{
    public Task<bool> IsSatisfiedAsync(AuthorizationContext context, CancellationToken ct)
    {
        if (context.ResourceId is not Guid applicationId)
            return Task.FromResult(false);

        return reviews.IsAssignedToApplicationAsync(context.UserId, applicationId, ct);
    }
}
