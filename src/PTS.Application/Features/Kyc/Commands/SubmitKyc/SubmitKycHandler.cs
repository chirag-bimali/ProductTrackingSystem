using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.SubmitKyc;

public sealed class SubmitKycHandler(
    IAuthenticatedCurrentUser currentUser,
    IKycSubmissionRepository submissions
) : ICommandHandler<SubmitKycCommand>
{
    public async Task<Result<Unit>> Handle(SubmitKycCommand command, CancellationToken ct)
    {
        if (CollectorAccess.Check(currentUser) is { } denied)
            return denied;

        return await submissions.SubmitCollectorAsync(currentUser.Id, command.CaseId, ct);
    }
}
