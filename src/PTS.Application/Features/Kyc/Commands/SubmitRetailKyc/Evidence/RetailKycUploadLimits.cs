namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;

public static class RetailKycUploadLimits
{
    public const int BytesPerMebibyte = 1024 * 1024;

    public const int MaximumFileBytes = 5 * BytesPerMebibyte;
    public const int MaximumTotalFileBytes = 25 * BytesPerMebibyte;
    public const int MaximumRequestBytes = 26 * BytesPerMebibyte;

    public const int MaximumFileMebibytes = MaximumFileBytes / BytesPerMebibyte;
    public const int MaximumTotalFileMebibytes = MaximumTotalFileBytes / BytesPerMebibyte;
}
