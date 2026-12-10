using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.SaveKycDraft;
using PTS.Application.Features.Kyc.Queries.GetMyKyc;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycDraftRepository
{
    Task<string?> GetOwnedDocumentKeyAsync(Guid ownerId, Guid documentId, CancellationToken ct);
    Task<MyKycDraft?> GetCollectorDraftAsync(Guid ownerId, CancellationToken ct);
    Task<Result<SavedKycDraft>> CreateCollectorDraftAsync(Guid ownerId, SaveKycDraftCommand draft, CancellationToken ct);
    Task<Result<SavedKycDraft>> UpdateCollectorDraftAsync(Guid ownerId, Guid caseId, SaveKycDraftCommand draft, CancellationToken ct);
}
