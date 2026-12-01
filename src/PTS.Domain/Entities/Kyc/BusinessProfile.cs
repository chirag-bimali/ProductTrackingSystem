namespace PTS.Domain.Entities.Kyc;

public enum BusinessType
{
    Retail,
}

public sealed class BusinessProfile(
    Guid ownerId,
    BusinessType type,
    string nameEn,
    string nameNp,
    int primaryWardId
)
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OwnerId { get; private set; } = ownerId;
    public BusinessType Type { get; private set; } = type;
    public string NameEn { get; private set; } = nameEn;
    public string NameNp { get; private set; } = nameNp;
    public int PrimaryWardId { get; private set; } = primaryWardId;
}
