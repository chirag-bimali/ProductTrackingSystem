using FluentValidation;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.DecidePersonalKyc;

public sealed class DecidePersonalKycCommandValidator : AbstractValidator<DecidePersonalKycCommand>
{
    public DecidePersonalKycCommandValidator()
    {
        RuleFor(command => command.Decision)
            .Must(decision => decision is KycStatus.Approved or KycStatus.Rejected)
            .WithMessage("Select Approved or Rejected.");
        RuleFor(command => command.RejectionReason)
            .NotEmpty()
            .WithMessage("Give the Applicant a reason for rejecting this Personal KYC version.")
            .MaximumLength(PersonalKycApplication.MaximumRejectionReasonLength)
            .Must(reason => reason is null || !reason.Contains('\0'))
            .WithMessage("The rejection reason must not contain a null character.")
            .When(command => command.Decision == KycStatus.Rejected);
    }
}
