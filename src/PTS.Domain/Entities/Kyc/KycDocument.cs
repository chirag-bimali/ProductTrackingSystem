namespace PTS.Domain.Entities.Kyc;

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
