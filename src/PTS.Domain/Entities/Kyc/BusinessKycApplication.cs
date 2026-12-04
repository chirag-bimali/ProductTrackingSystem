namespace PTS.Domain.Entities.Kyc;

public sealed class BusinessKycApplication : KycApplication
{
    private BusinessKycApplication() { }

    public BusinessKycApplication(BusinessProfile profile, IEnumerable<KycDocument> documents)
        : base(profile.NameEn, profile.NameNp, profile.PrimaryWardId, documents) { }
}
