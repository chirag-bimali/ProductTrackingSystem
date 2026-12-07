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
        if (
            !currentUser.IsInRole("Collector")
            || currentUser.Roles.Any(role =>
                role is "Farmer" or "FactoryAdmin" or "Retailer" or "Wholesaler"
            )
        )
            return Task.FromResult<Result<SavedKycDraft>>(
                Error.Forbidden("kyc.collector_required", "This draft is for Collectors only.")
            );

        if (command.CaseId is Guid caseId)
            return repository.UpdateCollectorDraftAsync(currentUser.Id, caseId, command, ct);

        return repository.CreateCollectorDraftAsync(currentUser.Id, command, ct);
    }
}
