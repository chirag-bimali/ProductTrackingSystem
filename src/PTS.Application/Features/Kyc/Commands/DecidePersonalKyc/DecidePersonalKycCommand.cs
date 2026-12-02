using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Security;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.DecidePersonalKyc;

[RequirePermission(Permissions.Kyc.Review)]
public sealed record DecidePersonalKycCommand(
    Guid Reference,
    Guid ApplicationId,
    KycStatus Decision,
    string? RejectionReason
) : ICommand<Unit>;
