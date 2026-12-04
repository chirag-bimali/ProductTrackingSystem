using System.Linq.Expressions;
using FluentValidation;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;

public sealed class SubmitRetailKycCommandValidator : AbstractValidator<SubmitRetailKycCommand>
{
    public SubmitRetailKycCommandValidator()
    {
        RuleFor(x => x.Fields.RequestId)
            .NotEmpty()
            .OverridePropertyName(RetailKycFieldNames.RequestId);
        RuleFor(x => x.Fields.BusinessProfileId)
            .NotEqual(Guid.Empty)
            .OverridePropertyName(RetailKycFieldNames.BusinessProfileId);
        RuleFor(x => x.Fields.CitizenshipIssuingDistrictId)
            .GreaterThan(0)
            .OverridePropertyName(RetailKycFieldNames.CitizenshipIssuingDistrictId);
        RuleFor(x => x.Fields.PersonalAddressWardId)
            .GreaterThan(0)
            .OverridePropertyName(RetailKycFieldNames.PersonalAddressWardId);
        RuleFor(x => x.Fields.BusinessPrimaryWardId)
            .GreaterThan(0)
            .OverridePropertyName(RetailKycFieldNames.BusinessPrimaryWardId);

        RequireText(x => x.Fields.LegalNameEn, RetailKycFieldNames.LegalNameEn);
        RequireText(x => x.Fields.LegalNameNp, RetailKycFieldNames.LegalNameNp);
        RequireText(x => x.Fields.CitizenshipNumber, RetailKycFieldNames.CitizenshipNumber);
        RequireText(x => x.Fields.BusinessNameEn, RetailKycFieldNames.BusinessNameEn);
        RequireText(x => x.Fields.BusinessNameNp, RetailKycFieldNames.BusinessNameNp);
        RequireText(
            x => x.Fields.ShopRegistrationNumber,
            RetailKycFieldNames.ShopRegistrationNumber
        );
        RequireText(x => x.Fields.PanVatNumber, RetailKycFieldNames.PanVatNumber);
    }

    private void RequireText(
        Expression<Func<SubmitRetailKycCommand, string>> select,
        string field
    ) =>
        RuleFor(select)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(RetailKycFields.MaximumTextLength)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("{PropertyName} must not be empty or whitespace.")
            .Must(value => !value.Any(char.IsControl))
            .WithMessage("{PropertyName} must not contain control characters.")
            .OverridePropertyName(field);
}
