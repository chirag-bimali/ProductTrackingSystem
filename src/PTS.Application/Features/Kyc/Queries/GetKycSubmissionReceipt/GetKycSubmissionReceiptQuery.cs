using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.GetKycSubmissionReceipt;

public sealed record GetKycSubmissionReceiptQuery(Guid Reference) : IQuery<KycSubmissionReceipt>;

public sealed class GetKycSubmissionReceiptQueryHandler(
    IKycSubmissionRepository submissions,
    ICurrentUser user
) : IQueryHandler<GetKycSubmissionReceiptQuery, KycSubmissionReceipt>
{
    public async Task<Result<KycSubmissionReceipt>> Handle(
        GetKycSubmissionReceiptQuery request,
        CancellationToken ct
    )
    {
        if (user.Id is not { } applicantId)
            return Error.Unauthorized(
                "auth.unauthenticated",
                "You must be logged in to retrieve a KYC receipt."
            );

        var submission = await submissions.FindByReferenceAsync(applicantId, request.Reference, ct);
        return submission is null
            ? Error.NotFound("kyc.submission_not_found", "The KYC Submission was not found.")
            : KycSubmissionReceipt.From(submission);
    }
}
