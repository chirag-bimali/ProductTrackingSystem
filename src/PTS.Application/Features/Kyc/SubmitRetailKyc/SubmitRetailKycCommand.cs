using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Kyc.SubmitRetailKyc;

public sealed record RetailKycFields(
    Guid RequestId,
    Guid? BusinessProfileId,
    string LegalNameEn,
    string LegalNameNp,
    string BirthDateBs,
    string CitizenshipNumber,
    int CitizenshipIssuingDistrictId,
    string CitizenshipIssueDateBs,
    int PersonalAddressWardId,
    string BusinessNameEn,
    string BusinessNameNp,
    int BusinessPrimaryWardId,
    string ShopRegistrationNumber,
    string PanVatNumber
);

public sealed record SubmitRetailKycCommand(
    RetailKycFields Fields,
    IReadOnlyList<KycUpload> Uploads
) : ICommand<KycSubmissionReceipt>;

// OpenReadStream must return a new readable, seekable stream over the same request file.
public sealed record KycUpload(
    string FieldName,
    string FileName,
    long Length,
    Func<Stream> OpenReadStream
);

public static class RetailKycUploadLimits
{
    public const int MaximumFileBytes = 5 * 1024 * 1024;
    public const int MaximumTotalFileBytes = 25 * 1024 * 1024;
    public const int MaximumRequestBytes = 26 * 1024 * 1024;
}
