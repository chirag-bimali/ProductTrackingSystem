using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Kyc.Commands.ApproveKyc;

public sealed record ApproveKycCommand(Guid ApplicationId, uint ExpectedVersion) : ICommand;
