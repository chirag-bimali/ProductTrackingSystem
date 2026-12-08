using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.ApproveKyc;

public sealed class ApproveKycHandler(IAuthenticatedCurrentUser user, IKycReviewWriter reviews)
    : ICommandHandler<ApproveKycCommand>
{
    public async Task<Result<Unit>> Handle(ApproveKycCommand command, CancellationToken ct)
    {
        if (!user.IsInRole("LocalAdmin"))
            return Error.Forbidden("kyc.local_admin_required", "Only local admins can review KYC applications.");

        return await reviews.ApprovePersonalAsync(user.Id, command, ct);
    }
}
