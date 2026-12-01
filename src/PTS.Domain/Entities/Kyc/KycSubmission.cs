namespace PTS.Domain.Entities.Kyc;

public sealed class KycSubmission
{
    private readonly List<KycApplication> _applications = [];

    public Guid Reference { get; private set; } = Guid.NewGuid();
    public Guid ApplicantId { get; private set; }
    public Guid RequestId { get; private set; }
    public string RequestFingerprint { get; private set; } = null!;
    public Guid BusinessProfileId { get; private set; }
    public BusinessProfile BusinessProfile { get; private set; } = null!;
    public int ReviewMunicipalityId { get; private set; }
    public DateTimeOffset SubmittedAt { get; private set; }
    public IReadOnlyList<KycApplication> Applications => _applications;

    private KycSubmission() { }

    public KycSubmission(
        BusinessProfile profile,
        Guid requestId,
        string requestFingerprint,
        int reviewMunicipalityId,
        PersonalKycApplication personal,
        BusinessKycApplication business
    )
    {
        ApplicantId = profile.OwnerId;
        BusinessProfileId = profile.Id;
        RequestId = requestId;
        RequestFingerprint = requestFingerprint;
        ReviewMunicipalityId = reviewMunicipalityId;
        SubmittedAt = DateTimeOffset.UtcNow;
        _applications.Add(personal);
        _applications.Add(business);
    }
}
