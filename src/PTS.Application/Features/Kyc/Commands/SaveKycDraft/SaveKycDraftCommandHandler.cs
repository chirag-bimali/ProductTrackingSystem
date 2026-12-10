using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.SaveKycDraft;

public sealed class SaveKycDraftCommandHandler(
    IAuthenticatedCurrentUser currentUser,
    IKycDraftRepository repository
) : ICommandHandler<SaveKycDraftCommand, SavedKycDraft>
{
    public Task<Result<SavedKycDraft>> Handle(SaveKycDraftCommand command, CancellationToken ct)
    {
        if (CollectorAccess.Check(currentUser) is { } error)
            return Task.FromResult<Result<SavedKycDraft>>(error);

        if (command.CaseId is Guid caseId)
            return repository.UpdateCollectorDraftAsync(currentUser.Id, caseId, command, ct);

        return repository.CreateCollectorDraftAsync(currentUser.Id, command, ct);
    }
}
