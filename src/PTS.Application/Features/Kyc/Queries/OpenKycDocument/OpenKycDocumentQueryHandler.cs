using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Abstractions.Storage;
using PTS.Application.Authorization;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.OpenKycDocument;

public sealed class OpenKycDocumentQueryHandler(
    IAuthenticatedCurrentUser user,
    IKycDraftRepository repository,
    IKycReviewReader reviews,
    IUserRoleRepository assignments,
    IPrivateFileStore files
) : IQueryHandler<OpenKycDocumentQuery, Stream>
{
    public async Task<Result<Stream>> Handle(OpenKycDocumentQuery query, CancellationToken ct)
    {
        var roles = await assignments.GetRoleNamesAsync(user.Id, ct);
        var key = roles.Any(r => RoleGrants.Allows(r, Permissions.Kyc.Apply))
            ? await repository.GetOwnedDocumentKeyAsync(user.Id, query.DocumentId, ct)
            : null;
        if (key is null && roles.Any(r => RoleGrants.Allows(r, Permissions.Kyc.Approve)))
            key = await reviews.GetReviewDocumentKeyAsync(user.Id, query.DocumentId, ct);

        if (key is not null && files.OpenRead(key) is { } stream)
            return stream;

        return Error.NotFound("kyc.document_not_found", "The KYC document was not found.");
    }
}
