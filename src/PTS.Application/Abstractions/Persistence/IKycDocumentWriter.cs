using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.UploadKycDocument;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycDocumentWriter
{
    Task<Result<Unit>> RemoveAsync(Guid ownerId, Guid caseId, Guid documentId, CancellationToken ct);

    Task<Result<UploadedKycDocument>> SaveAsync(
        Guid ownerId,
        UploadKycDocumentCommand command,
        CancellationToken ct
    );
}
