using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.RejectKyc;

public sealed class RejectKycHandler(IAuthenticatedCurrentUser user, IKycReviewWriter reviews)
    : ICommandHandler<RejectKycCommand>
{
    public Task<Result<Unit>> Handle(RejectKycCommand command, CancellationToken ct) =>
        reviews.RejectAsync(user.Id, command, ct);
}
