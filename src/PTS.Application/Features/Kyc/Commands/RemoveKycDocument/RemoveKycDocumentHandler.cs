using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.RemoveKycDocument;

public sealed class RemoveKycDocumentHandler(
    IAuthenticatedCurrentUser currentUser,
    IKycDocumentWriter writer
) : ICommandHandler<RemoveKycDocumentCommand>
{
    public async Task<Result<Unit>> Handle(RemoveKycDocumentCommand command, CancellationToken ct)
    {
        if (CollectorAccess.Check(currentUser) is { } denied)
            return denied;

        return await writer.RemoveAsync(currentUser.Id, command.CaseId, command.DocumentId, ct);
    }
}
