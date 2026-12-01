using FluentValidation;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;
using PTS.Application.Common.Security;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Review;

[RequirePermission(Permissions.Kyc.Review)]
public sealed record DecidePersonalKycCommand(
    Guid Reference,
    Guid ApplicationId,
    KycStatus Decision,
    string? RejectionReason
) : ICommand<Unit>;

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

public sealed class DecidePersonalKycCommandHandler(
    IKycSubmissionRepository submissions,
    ICurrentUser user
) : ICommandHandler<DecidePersonalKycCommand, Unit>
{
    public async Task<Result<Unit>> Handle(DecidePersonalKycCommand request, CancellationToken ct)
    {
        if (user.Id is not { } reviewerId)
            return Error.Unauthorized(
                "auth.unauthenticated",
                "You must be logged in to review KYC."
            );

        var applicantId = await submissions.FindApplicantForReviewAsync(
            reviewerId,
            request.Reference,
            ct
        );
        if (applicantId is null)
            return Error.NotFound("kyc.submission_not_found", "The KYC Submission was not found.");
        if (applicantId == reviewerId)
            return Error.Forbidden(
                "kyc.self_review",
                "You cannot decide your own Personal KYC Application."
            );

        var reason =
            request.Decision == KycStatus.Rejected ? request.RejectionReason?.Trim() : null;
        var decided = await submissions.TryDecidePersonalAsync(
            reviewerId,
            request.Reference,
            request.ApplicationId,
            request.Decision,
            reason,
            ct
        );
        if (!decided)
            return Error.Conflict(
                "kyc.personal_decision_conflict",
                "Only the current pending Personal KYC version can be decided."
            );

        return Unit.Value;
    }
}
