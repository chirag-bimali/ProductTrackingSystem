using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Kyc.Commands.SubmitKyc;

public sealed record SubmitKycCommand(Guid CaseId) : ICommand;
