using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Kyc.Commands.RejectKyc;

public sealed record RejectKycCommand(Guid ApplicationId, uint ExpectedVersion, string Reason) : ICommand;
