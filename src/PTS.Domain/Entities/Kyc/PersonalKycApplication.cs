namespace PTS.Domain.Entities.Kyc;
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

