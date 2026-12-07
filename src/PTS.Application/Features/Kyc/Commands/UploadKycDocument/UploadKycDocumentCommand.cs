using PTS.Application.Abstractions.Messaging;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.UploadKycDocument;

public sealed record UploadKycDocumentCommand(
    Guid? CaseId,
    KycDocumentType Slot,
    string FileName,
    byte[] Content
) : ICommand<UploadedKycDocument>;
