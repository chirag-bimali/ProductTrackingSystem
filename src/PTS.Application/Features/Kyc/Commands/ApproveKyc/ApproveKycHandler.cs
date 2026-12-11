using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.ApproveKyc;

public sealed class ApproveKycHandler(IAuthenticatedCurrentUser user, IKycReviewWriter reviews)
    : ICommandHandler<ApproveKycCommand>
{
    public Task<Result<Unit>> Handle(ApproveKycCommand command, CancellationToken ct) =>
        reviews.ApproveAsync(user.Id, command, ct);
}
