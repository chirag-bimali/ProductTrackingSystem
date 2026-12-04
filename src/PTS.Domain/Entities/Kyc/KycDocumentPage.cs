namespace PTS.Domain.Entities.Kyc;

public sealed class KycDocumentPage(
    int pageNumber,
    KycPageLabel label,
    Guid storageKey,
    string contentType,
    long length
)
{
    public Guid DocumentId { get; private set; }
    public int PageNumber { get; private set; } = pageNumber;
    public KycPageLabel Label { get; private set; } = label;
    public Guid StorageKey { get; private set; } = storageKey;
    public string ContentType { get; private set; } = contentType;
    public long Length { get; private set; } = length;
}
