using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.SaveKycDraft;
using PTS.Application.Features.Kyc.Queries.GetMyKyc;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycDraftRepository
{
    Task<Result<PTS.Application.Abstractions.Messaging.Unit>> DiscardAsync(Guid ownerId, Guid caseId, CancellationToken ct);
    Task<string?> GetOwnedDocumentKeyAsync(Guid ownerId, Guid documentId, CancellationToken ct);
    Task<MyKycDraft?> GetOwnerDraftAsync(Guid ownerId, CancellationToken ct);
    Task<Result<SavedKycDraft>> CreateOwnerDraftAsync(Guid ownerId, SaveKycDraftCommand draft, CancellationToken ct);
    Task<Result<SavedKycDraft>> UpdateOwnerDraftAsync(Guid ownerId, Guid caseId, SaveKycDraftCommand draft, CancellationToken ct);
}
