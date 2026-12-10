namespace PTS.Domain.Entities.Kyc;

public sealed class KycDocument
{
    public Guid Id { get; private set; }
    public Guid PersonalKycApplicationId { get; private set; }
    public KycDocumentType DocumentType { get; private set; }
    public string FileReference { get; private set; } = null!;
    public DateTime UploadedAt { get; private set; }

    private KycDocument() { }

    public KycDocument(Guid personalKycApplicationId, KycDocumentType documentType, string fileReference)
    {
        if (!Enum.IsDefined(documentType))
            throw new ArgumentOutOfRangeException(nameof(documentType));

        Id = Guid.NewGuid();
        PersonalKycApplicationId = personalKycApplicationId;
        DocumentType = documentType;
        ReplaceFile(fileReference);
    }

    public void ReplaceFile(string fileReference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileReference);
        FileReference = fileReference;
        UploadedAt = DateTime.UtcNow;
    }
}
