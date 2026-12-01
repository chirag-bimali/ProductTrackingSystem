namespace PTS.Domain.Entities.Kyc;

public enum KycStatus
{
    Pending,
    Approved,
    Rejected,
}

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

public sealed class PersonalKycApplication : KycApplication
{
    public const int MaximumRejectionReasonLength = 1000;

    public string BirthDateBs { get; private set; } = null!;
    public DateOnly BirthDateAd { get; private set; }
    public string CitizenshipIssueDateBs { get; private set; } = null!;
    public DateOnly CitizenshipIssueDateAd { get; private set; }
    public int CitizenshipIssuingDistrictId { get; private set; }
    public Guid? ReviewedById { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    private PersonalKycApplication() { }

    public PersonalKycApplication(
        string legalNameEn,
        string legalNameNp,
        int personalAddressWardId,
        string birthDateBs,
        DateOnly birthDateAd,
        string citizenshipIssueDateBs,
        DateOnly citizenshipIssueDateAd,
        int citizenshipIssuingDistrictId,
        IEnumerable<KycDocument> documents
    )
        : base(legalNameEn, legalNameNp, personalAddressWardId, documents)
    {
        BirthDateBs = birthDateBs;
        BirthDateAd = birthDateAd;
        CitizenshipIssueDateBs = citizenshipIssueDateBs;
        CitizenshipIssueDateAd = citizenshipIssueDateAd;
        CitizenshipIssuingDistrictId = citizenshipIssuingDistrictId;
    }
}

public sealed class BusinessKycApplication : KycApplication
{
    private BusinessKycApplication() { }

    public BusinessKycApplication(BusinessProfile profile, IEnumerable<KycDocument> documents)
        : base(profile.NameEn, profile.NameNp, profile.PrimaryWardId, documents) { }
}
