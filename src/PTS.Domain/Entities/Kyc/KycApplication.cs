namespace PTS.Domain.Entities.Kyc;

public abstract class KycApplication
{
    private readonly List<KycDocument> _documents = [];

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SubmissionReference { get; private set; }
    public KycStatus Status { get; private set; } = KycStatus.Pending;
    public string NameEn { get; private set; } = null!;
    public string NameNp { get; private set; } = null!;
    public int WardId { get; private set; }
    public Ward Ward { get; private set; } = null!;
    public IReadOnlyList<KycDocument> Documents => _documents;

    protected KycApplication() { }

    protected KycApplication(
        string nameEn,
        string nameNp,
        int wardId,
        IEnumerable<KycDocument> documents
    )
    {
        NameEn = nameEn;
        NameNp = nameNp;
        WardId = wardId;
        _documents.AddRange(documents);
    }
}

