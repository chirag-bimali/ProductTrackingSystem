namespace PTS.Domain.Entities.Kyc;

public enum KycDocumentCategory
{
    Citizenship,
    Portrait,
    ShopRegistration,
    PanVat,
}

public enum KycPageLabel
{
    Front,
    Back,
    Page,
    Portrait,
}

public sealed class KycDocument
{
    private readonly List<KycDocumentPage> _pages = [];

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ApplicationId { get; private set; }
    public KycDocumentCategory Category { get; private set; }
    public string? Number { get; private set; }
    public IReadOnlyList<KycDocumentPage> Pages => _pages;

    private KycDocument() { }

    public KycDocument(
        KycDocumentCategory category,
        string? number,
        IEnumerable<KycDocumentPage> pages
    )
    {
        Category = category;
        Number = number;
        _pages.AddRange(pages);
    }
}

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
