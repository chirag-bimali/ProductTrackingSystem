using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Security;

namespace PTS.Application.Features.Kyc.Queries.GetKycReviewDetail;

[RequirePermission(Permissions.Kyc.Review)]
public sealed record GetKycReviewDetailQuery(Guid Reference) : IQuery<KycReviewDetail>;
