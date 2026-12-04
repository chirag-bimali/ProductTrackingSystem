namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;

// The request keys that validation errors are reported against. Each constant is
// derived from the field it names, so a rename breaks the build instead of the API.
internal static class RetailKycFieldNames
{
    public const string Evidence = "evidence";

    public const string RequestId = nameof(RetailKycFields.RequestId);
    public const string BusinessProfileId = nameof(RetailKycFields.BusinessProfileId);
    public const string LegalNameEn = nameof(RetailKycFields.LegalNameEn);
    public const string LegalNameNp = nameof(RetailKycFields.LegalNameNp);
    public const string BirthDateBs = nameof(RetailKycFields.BirthDateBs);
    public const string CitizenshipNumber = nameof(RetailKycFields.CitizenshipNumber);
    public const string CitizenshipIssuingDistrictId = nameof(
        RetailKycFields.CitizenshipIssuingDistrictId
    );
    public const string CitizenshipIssueDateBs = nameof(RetailKycFields.CitizenshipIssueDateBs);
    public const string PersonalAddressWardId = nameof(RetailKycFields.PersonalAddressWardId);
    public const string BusinessNameEn = nameof(RetailKycFields.BusinessNameEn);
    public const string BusinessNameNp = nameof(RetailKycFields.BusinessNameNp);
    public const string BusinessPrimaryWardId = nameof(RetailKycFields.BusinessPrimaryWardId);
    public const string ShopRegistrationNumber = nameof(RetailKycFields.ShopRegistrationNumber);
    public const string PanVatNumber = nameof(RetailKycFields.PanVatNumber);
}
