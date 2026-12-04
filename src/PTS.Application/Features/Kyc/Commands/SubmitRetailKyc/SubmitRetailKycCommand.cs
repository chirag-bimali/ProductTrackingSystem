using PTS.Application.Abstractions.Messaging;
using PTS.Application.Features.Kyc.Queries.GetKycSubmissionReceipt;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;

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
)
{
    public const int MaximumTextLength = 200;

    public RetailKycFields Normalize() =>
        this with
        {
            LegalNameEn = LegalNameEn.Trim(),
            LegalNameNp = LegalNameNp.Trim(),
            CitizenshipNumber = CitizenshipNumber.Trim(),
            BusinessNameEn = BusinessNameEn.Trim(),
            BusinessNameNp = BusinessNameNp.Trim(),
            ShopRegistrationNumber = ShopRegistrationNumber.Trim(),
            PanVatNumber = PanVatNumber.Trim(),
        };
}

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
