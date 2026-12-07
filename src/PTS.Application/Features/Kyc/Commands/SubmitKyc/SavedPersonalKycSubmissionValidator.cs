using FluentValidation;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.SubmitKyc;

public sealed class SavedPersonalKycSubmissionValidator : AbstractValidator<SavedPersonalKycSubmission>
{
    public SavedPersonalKycSubmissionValidator()
    {
        RuleFor(x => x.Application.LegalName)
            .NotEmpty().WithMessage("Enter your legal name.")
            .OverridePropertyName(nameof(PersonalKycApplication.LegalName));

        RuleFor(x => x.Application.DateOfBirth)
            .NotNull().WithMessage("Enter your date of birth.")
            .OverridePropertyName(nameof(PersonalKycApplication.DateOfBirth));

        RuleFor(x => x.Application.CitizenshipNumber)
            .NotEmpty().WithMessage("Enter your citizenship number.")
            .OverridePropertyName(nameof(PersonalKycApplication.CitizenshipNumber));

        RuleFor(x => x.Application.ResidentialMunicipalityId)
            .NotNull().WithMessage("Select your home municipality.")
            .OverridePropertyName(nameof(PersonalKycApplication.ResidentialMunicipalityId));

        RuleFor(x => x.Application.ResidentialWardId)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Select your home ward.")
            .Must((submission, wardId) =>
                submission.SavedWard?.Id == wardId &&
                submission.SavedWard?.MunicipalityId == submission.Application.ResidentialMunicipalityId)
            .WithMessage("Select a ward in your home municipality.")
            .When(x => x.Application.ResidentialMunicipalityId.HasValue, ApplyConditionTo.CurrentValidator)
            .OverridePropertyName(nameof(PersonalKycApplication.ResidentialWardId));

        RequireSlot(KycDocumentType.CitizenshipFront, "Upload the front of your citizenship card.");
        RequireSlot(KycDocumentType.CitizenshipBack, "Upload the back of your citizenship card.");
        RequireSlot(KycDocumentType.PersonalPhoto, "Upload your personal photo.");
    }

    private void RequireSlot(KycDocumentType slot, string message) =>
        RuleFor(x => x.UploadedSlots)
            .Must(slots => slots.Contains(slot))
            .WithMessage(message)
            .OverridePropertyName(slot.ToString());
}
