using FluentValidation;

namespace PTS.Application.Features.Kyc.Commands.ApproveKyc;

public sealed class ApproveKycCommandValidator : AbstractValidator<ApproveKycCommand>
{
    public ApproveKycCommandValidator()
    {
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.ExpectedVersion).NotEmpty();
    }
}
