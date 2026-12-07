using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.SaveKycDraft;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycDraftRepository
{
    Task<Result<SavedKycDraft>> CreateCollectorDraftAsync(Guid ownerId, SaveKycDraftCommand draft, CancellationToken ct);
    Task<Result<SavedKycDraft>> UpdateCollectorDraftAsync(Guid ownerId, Guid caseId, SaveKycDraftCommand draft, CancellationToken ct);
}
