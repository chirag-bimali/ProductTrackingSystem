namespace PTS.Domain.Entities.Kyc;

public sealed class KycDocument
{
    public Guid Id { get; private set; }
    public Guid PersonalKycApplicationId { get; private set; }
    public Guid? BusinessKycApplicationId { get; private set; }
    public KycDocumentType DocumentType { get; private set; }
    public string FileReference { get; private set; } = null!;
    public DateTime UploadedAt { get; private set; }

    private KycDocument() { }

    public KycDocument(
        Guid personalKycApplicationId,
        KycDocumentType documentType,
        string fileReference,
        Guid? businessApplicationId = null
    )
    {
        if (!Enum.IsDefined(documentType))
            throw new ArgumentOutOfRangeException(nameof(documentType));

        Id = Guid.NewGuid();
        PersonalKycApplicationId = personalKycApplicationId;
        if ((documentType > KycDocumentType.PersonalPhoto) != businessApplicationId.HasValue)
            throw new ArgumentException(
                "Business evidence must identify its business application."
            );
        BusinessKycApplicationId = businessApplicationId;
        DocumentType = documentType;
        ReplaceFile(fileReference);
    }

    public void ChangeLandProof(KycDocumentType slot)
    {
        if (
            DocumentType is not (KycDocumentType.LandLease or KycDocumentType.LandOwnership)
            || slot is not (KycDocumentType.LandLease or KycDocumentType.LandOwnership)
        )
            throw new InvalidOperationException("Only land proof kinds are interchangeable.");
        DocumentType = slot;
    }

    public void ReplaceFile(string fileReference)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileReference);
        FileReference = fileReference;
        UploadedAt = DateTime.UtcNow;
    }
}
