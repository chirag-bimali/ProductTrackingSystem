using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Queries.GetKycSubmissionReceipt;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Filing;

internal static class RetailKycReplay
{
    public static Result<KycSubmissionReceipt> Resolve(
        KycSubmission submission,
        string fingerprint
    ) =>
        submission.RequestFingerprint == fingerprint
            ? KycSubmissionReceipt.From(submission)
            : RetailKycErrors.RequestIdConflict();
}
