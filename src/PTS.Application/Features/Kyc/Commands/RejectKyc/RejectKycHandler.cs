using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.RejectKyc;

public sealed class RejectKycHandler(IAuthenticatedCurrentUser user, IKycReviewWriter reviews)
    : ICommandHandler<RejectKycCommand>
{
    public async Task<Result<Unit>> Handle(RejectKycCommand command, CancellationToken ct)
    {
        if (!user.IsInRole("LocalAdmin"))
            return Error.Forbidden("kyc.local_admin_required", "Only local admins can review KYC applications.");

        return await reviews.RejectPersonalAsync(user.Id, command, ct);
    }
}
