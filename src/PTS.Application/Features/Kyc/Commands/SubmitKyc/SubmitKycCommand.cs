using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Kyc.Commands.SubmitKyc;

[RequirePermission(Permissions.Kyc.Apply)]
public sealed record SubmitKycCommand(Guid CaseId) : ICommand;
