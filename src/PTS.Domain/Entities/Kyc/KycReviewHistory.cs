namespace PTS.Domain.Entities.Kyc;

public sealed class KycReviewHistory
{
    public Guid Id { get; private set; }
    public Guid PersonalKycApplicationId { get; private set; }
    public Guid? BusinessKycApplicationId { get; private set; }
    public Guid ReviewedByUserId { get; private set; }
    public int ReviewMunicipalityId { get; private set; }
    public KycReviewDecision Decision { get; private set; }
    public string? Reason { get; private set; }
    public DateTime ReviewedAt { get; private set; }

    private KycReviewHistory() { }

    public KycReviewHistory(
        Guid personalKycApplicationId,
        Guid reviewedByUserId,
        int reviewMunicipalityId,
        KycReviewDecision decision,
        string? reason = null,
        Guid? businessId = null
    )
    {
        if (personalKycApplicationId == Guid.Empty)
            throw new ArgumentException(
                "A reviewed application is required.",
                nameof(personalKycApplicationId)
            );
        if (!Enum.IsDefined(decision))
            throw new ArgumentOutOfRangeException(nameof(decision));
        if (decision == KycReviewDecision.Rejected)
            ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        Id = Guid.NewGuid();
        PersonalKycApplicationId = personalKycApplicationId;
        ReviewedByUserId = reviewedByUserId;
        ReviewMunicipalityId = reviewMunicipalityId;
        BusinessKycApplicationId = businessId;
        Decision = decision;
        Reason = reason;
        ReviewedAt = DateTime.UtcNow;
    }
}
