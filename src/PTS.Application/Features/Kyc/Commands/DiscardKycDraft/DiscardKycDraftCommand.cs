using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Authorization;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.DiscardKycDraft;

[RequirePermission(Permissions.Kyc.Apply)]
public sealed record DiscardKycDraftCommand(Guid CaseId) : ICommand;

public sealed class DiscardKycDraftHandler(
    IAuthenticatedCurrentUser user,
    IKycDraftRepository drafts
) : ICommandHandler<DiscardKycDraftCommand>
{
    public Task<Result<Unit>> Handle(DiscardKycDraftCommand command, CancellationToken ct) =>
        drafts.DiscardAsync(user.Id, command.CaseId, ct);
}
