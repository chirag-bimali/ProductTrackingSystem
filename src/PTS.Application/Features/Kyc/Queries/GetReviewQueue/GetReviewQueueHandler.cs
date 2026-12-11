using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.GetReviewQueue;

public sealed class GetReviewQueueHandler(
    IAuthenticatedCurrentUser currentUser,
    IKycReviewReader reader
) : IQueryHandler<GetReviewQueueQuery, List<ReviewQueueItem>>
{
    public async Task<Result<List<ReviewQueueItem>>> Handle(
        GetReviewQueueQuery query,
        CancellationToken ct
    )
    {
        return await reader.GetQueueAsync(currentUser.Id, ct);
    }
}
