using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;

internal sealed class KycEvidenceBudget
{
    private long _totalBytes;

    public Error? Charge(KycUpload upload)
    {
        if (upload.Length <= 0 || upload.Length > RetailKycUploadLimits.MaximumFileBytes)
            return RetailKycErrors.Invalid(
                upload.FieldName,
                $"The file must be non-empty and no larger than {RetailKycUploadLimits.MaximumFileMebibytes} MiB."
            );

        _totalBytes += upload.Length;
        return _totalBytes > RetailKycUploadLimits.MaximumTotalFileBytes
            ? RetailKycErrors.Invalid(
                RetailKycFieldNames.Evidence,
                $"The combined evidence files cannot exceed {RetailKycUploadLimits.MaximumTotalFileMebibytes} MiB."
            )
            : null;
    }
}
