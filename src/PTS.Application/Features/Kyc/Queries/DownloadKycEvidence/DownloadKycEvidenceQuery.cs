using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;
using PTS.Application.Common.Security;
using SE.Application.Abstractions.Security;

namespace PTS.Application.Features.Kyc.Queries.DownloadKycEvidence;

public sealed record DownloadKycEvidenceQuery(Guid Reference, Guid DocumentId, int PageNumber)
    : IQuery<KycEvidenceFile>;

public sealed class DownloadKycEvidenceQueryHandler(
    IKycSubmissionRepository submissions,
    IPermissionService permissions,
    ICurrentUser user
) : IQueryHandler<DownloadKycEvidenceQuery, KycEvidenceFile>
{
    public async Task<Result<KycEvidenceFile>> Handle(
        DownloadKycEvidenceQuery request,
        CancellationToken ct
    )
    {
        if (user.Id is not { } viewerId)
            return Error.Unauthorized(
                "auth.unauthenticated",
                "You must be logged in to download KYC evidence."
            );

        var canReview = await permissions.HasPermissionAsync(viewerId, Permissions.Kyc.Review, ct);
        var evidence = await submissions.OpenEvidenceAsync(
            viewerId,
            canReview,
            request.Reference,
            request.DocumentId,
            request.PageNumber,
            ct
        );
        return evidence is null
            ? Error.NotFound("kyc.evidence_not_found", "The KYC evidence was not found.")
            : evidence;
    }
}
