using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Security;

namespace PTS.Application.Features.Kyc.Queries.GetKycReviewQueue;

[RequirePermission(Permissions.Kyc.Review)]
public sealed record GetKycReviewQueueQuery(int PageNumber = 1, int PageSize = 10)
    : IQuery<KycReviewQueue>;
