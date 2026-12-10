using FluentValidation;

namespace PTS.Application.Features.Kyc.Commands.SaveKycDraft;

public sealed class SaveKycDraftCommandValidator : AbstractValidator<SaveKycDraftCommand>
{
    public SaveKycDraftCommandValidator()
    {
        RuleFor(command => command.CaseId)
            .NotEqual(Guid.Empty)
            .WithMessage("The KYC case ID must not be empty.");

        RuleFor(command => command.LegalName)
            .NotEmpty()
            .WithMessage("Legal name must not be blank when provided.")
            .When(command => command.LegalName is not null);

        RuleFor(command => command.DateOfBirth)
            .Must(date => date is null || date <= DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("Date of birth must not be in the future.");

        RuleFor(command => command.CitizenshipNumber)
            .NotEmpty()
            .WithMessage("Citizenship number must not be blank when provided.")
            .When(command => command.CitizenshipNumber is not null);

        RuleFor(command => command.ResidentialMunicipalityId)
            .GreaterThan(0)
            .WithMessage("The home municipality ID must be greater than zero.")
            .When(command => command.ResidentialMunicipalityId is not null);

        RuleFor(command => command.ResidentialWardId)
            .GreaterThan(0)
            .WithMessage("The home ward ID must be greater than zero.")
            .When(command => command.ResidentialWardId is not null);

        RuleFor(command => command.ResidentialAddressLine)
            .NotEmpty()
            .WithMessage("The address line must not be blank when provided.")
            .When(command => command.ResidentialAddressLine is not null);
    }
}
