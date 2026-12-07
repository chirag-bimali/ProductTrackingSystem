namespace PTS.Application.Features.Kyc;

public sealed record KycDocumentMetadata(Guid DocumentId, string Slot, DateTime UploadedAt);
