using FluentValidation;

namespace PTS.Application.Features.Kyc.Commands.SubmitKyc;

public sealed class SubmitKycCommandValidator : AbstractValidator<SubmitKycCommand>
{
    public SubmitKycCommandValidator()
    {
        RuleFor(command => command.CaseId).NotEmpty().WithMessage("A KYC case ID is required.");
    }
}
