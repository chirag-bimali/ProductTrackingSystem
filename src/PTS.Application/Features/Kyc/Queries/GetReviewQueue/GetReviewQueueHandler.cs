using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.GetReviewQueue;

public sealed class GetReviewQueueHandler(IAuthenticatedCurrentUser currentUser, IKycReviewReader reader)
    : IQueryHandler<GetReviewQueueQuery, List<ReviewQueueItem>>
{
    public async Task<Result<List<ReviewQueueItem>>> Handle(GetReviewQueueQuery query, CancellationToken ct)
    {
        if (!currentUser.IsInRole("LocalAdmin"))
            return Error.Forbidden("kyc.local_admin_required", "Only local admins can review KYC applications.");

        return await reader.GetQueueAsync(currentUser.Id, ct);
    }
}
