namespace PTS.Domain.Entities.Kyc;

public class KycCase
{
    public Guid Id { get; private set; }
    public Guid PersonalKycApplicationId { get; private set; }
    public Guid? BusinessKycApplicationId { get; private set; }
    public int? ReviewMunicipalityId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? SubmittedAt { get; private set; }

    private KycCase() { }

    public KycCase(Guid personalKycApplicationId)
    {
        Id = Guid.NewGuid();
        PersonalKycApplicationId = personalKycApplicationId;
        CreatedAt = DateTime.UtcNow;
    }
}
