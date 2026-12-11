using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;
using PTS.Application.Authorization.Policies.Kyc;

namespace PTS.Application.Features.Kyc.Commands.ApproveKyc;

[RequirePermission(Permissions.Kyc.Approve)]
[RequirePolicy(KycPolicyNames.ApplicationReview, nameof(ApplicationId))]
public sealed record ApproveKycCommand(
    Guid ApplicationId,
    uint ExpectedVersion,
    bool Business = false
) : ICommand;
