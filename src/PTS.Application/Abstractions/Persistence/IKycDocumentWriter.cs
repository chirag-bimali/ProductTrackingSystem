using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.UploadKycDocument;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycDocumentWriter
{
    Task<Result<UploadedKycDocument>> SaveAsync(
        Guid ownerId,
        UploadKycDocumentCommand command,
        CancellationToken ct
    );
}
