using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Kyc.Queries.GetApplicantReview;

[RequirePermission(Permissions.Kyc.Approve)]
public sealed record GetApplicantReviewQuery(Guid UserId) : IQuery<ApplicantReview>;
