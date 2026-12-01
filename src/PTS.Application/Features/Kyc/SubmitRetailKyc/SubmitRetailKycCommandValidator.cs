using System.Linq.Expressions;
using FluentValidation;

namespace PTS.Application.Features.Kyc.SubmitRetailKyc;

public sealed class SubmitRetailKycCommandValidator : AbstractValidator<SubmitRetailKycCommand>
{
    public SubmitRetailKycCommandValidator()
    {
        RuleFor(x => x.Fields.RequestId)
            .NotEmpty()
            .OverridePropertyName(nameof(RetailKycFields.RequestId));
        RuleFor(x => x.Fields.BusinessProfileId)
            .NotEqual(Guid.Empty)
            .OverridePropertyName(nameof(RetailKycFields.BusinessProfileId));
        RuleFor(x => x.Fields.CitizenshipIssuingDistrictId)
            .GreaterThan(0)
            .OverridePropertyName(nameof(RetailKycFields.CitizenshipIssuingDistrictId));
        RuleFor(x => x.Fields.PersonalAddressWardId)
            .GreaterThan(0)
            .OverridePropertyName(nameof(RetailKycFields.PersonalAddressWardId));
        RuleFor(x => x.Fields.BusinessPrimaryWardId)
            .GreaterThan(0)
            .OverridePropertyName(nameof(RetailKycFields.BusinessPrimaryWardId));

        RequireText(x => x.Fields.LegalNameEn, nameof(RetailKycFields.LegalNameEn));
        RequireText(x => x.Fields.LegalNameNp, nameof(RetailKycFields.LegalNameNp));
        RequireText(x => x.Fields.CitizenshipNumber, nameof(RetailKycFields.CitizenshipNumber));
        RequireText(x => x.Fields.BusinessNameEn, nameof(RetailKycFields.BusinessNameEn));
        RequireText(x => x.Fields.BusinessNameNp, nameof(RetailKycFields.BusinessNameNp));
        RequireText(
            x => x.Fields.ShopRegistrationNumber,
            nameof(RetailKycFields.ShopRegistrationNumber)
        );
        RequireText(x => x.Fields.PanVatNumber, nameof(RetailKycFields.PanVatNumber));
    }

    private void RequireText(
        Expression<Func<SubmitRetailKycCommand, string>> select,
        string field
    ) =>
        RuleFor(select)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(200)
            .Must(value => !value.Any(char.IsControl))
            .WithMessage("{PropertyName} must not contain control characters.")
            .OverridePropertyName(field);
}
