using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.UploadKycDocument;

public sealed class UploadKycDocumentHandler(
    IAuthenticatedCurrentUser currentUser,
    IKycDocumentWriter writer
) : ICommandHandler<UploadKycDocumentCommand, UploadedKycDocument>
{
    public async Task<Result<UploadedKycDocument>> Handle(
        UploadKycDocumentCommand command,
        CancellationToken ct
    )
    {
        if (CollectorAccess.Check(currentUser) is { } denied)
            return denied;

        if (
            KycDocumentFilePolicy.ValidateFile(command.Slot, command.FileName, command.Content) is
            { } invalid
        )
            return invalid;

        return await writer.SaveAsync(currentUser.Id, command, ct);
    }
}
