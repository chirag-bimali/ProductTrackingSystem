using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Kyc.Commands.RejectKyc;

[RequirePermission(Permissions.Kyc.Approve)]
[RequirePolicy(
    PTS.Application.Authorization.Policies.Kyc.KycPolicyNames.ApplicationReview,
    nameof(ApplicationId)
)]
public sealed record RejectKycCommand(
    Guid ApplicationId,
    uint ExpectedVersion,
    string Reason,
    bool Business = false
) : ICommand;
