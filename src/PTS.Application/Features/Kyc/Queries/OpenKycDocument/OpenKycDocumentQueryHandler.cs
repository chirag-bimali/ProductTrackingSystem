using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Abstractions.Storage;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.OpenKycDocument;

public sealed class OpenKycDocumentQueryHandler(
    IAuthenticatedCurrentUser user,
    IKycDraftRepository repository,
    IKycReviewReader reviews,
    IPrivateFileStore files
) : IQueryHandler<OpenKycDocumentQuery, Stream>
{
    public async Task<Result<Stream>> Handle(OpenKycDocumentQuery query, CancellationToken ct)
    {
        var key = await repository.GetOwnedDocumentKeyAsync(user.Id, query.DocumentId, ct);
        if (key is null && user.IsInRole("LocalAdmin"))
            key = await reviews.GetReviewDocumentKeyAsync(user.Id, query.DocumentId, ct);

        if (key is not null && files.OpenRead(key) is { } stream)
            return stream;

        return Error.NotFound("kyc.document_not_found", "The KYC document was not found.");
    }
}
