using FluentValidation;

namespace PTS.Application.Features.Kyc.Commands.RejectKyc;

public sealed class RejectKycCommandValidator : AbstractValidator<RejectKycCommand>
{
    public RejectKycCommandValidator()
    {
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.ExpectedVersion).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().WithMessage("Enter a reason for rejecting this application.");
    }
}
