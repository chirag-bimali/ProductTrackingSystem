using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Kyc.Commands.RemoveKycDocument;

public sealed record RemoveKycDocumentCommand(Guid CaseId, Guid DocumentId) : ICommand;
