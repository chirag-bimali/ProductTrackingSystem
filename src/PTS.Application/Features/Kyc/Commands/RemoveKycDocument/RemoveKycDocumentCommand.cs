using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Kyc.Commands.RemoveKycDocument;

[RequirePermission(Permissions.Kyc.Apply)]
public sealed record RemoveKycDocumentCommand(Guid CaseId, Guid DocumentId) : ICommand;
