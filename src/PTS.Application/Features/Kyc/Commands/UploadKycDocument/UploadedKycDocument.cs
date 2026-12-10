namespace PTS.Application.Features.Kyc.Commands.UploadKycDocument;

public sealed record UploadedKycDocument(
    Guid CaseId,
    Guid PersonalKycApplicationId,
    KycDocumentMetadata Document
);
