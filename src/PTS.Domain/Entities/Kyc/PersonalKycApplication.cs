namespace PTS.Domain.Entities.Kyc;

public class PersonalKycApplication
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public KycApplicationStatus Status { get; private set; }

    public string? LegalName { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public string? CitizenshipNumber { get; private set; }
    public int? ResidentialMunicipalityId { get; private set; }
    public int? ResidentialWardId { get; private set; }
    public string? ResidentialAddressLine { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private PersonalKycApplication() { }

    public PersonalKycApplication(
        Guid userId,
        string? legalName = null,
        DateOnly? dateOfBirth = null,
        string? citizenshipNumber = null,
        int? residentialMunicipalityId = null,
        int? residentialWardId = null,
        string? residentialAddressLine = null)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Status = KycApplicationStatus.Draft;
        LegalName = legalName;
        DateOfBirth = dateOfBirth;
        CitizenshipNumber = citizenshipNumber;
        ResidentialMunicipalityId = residentialMunicipalityId;
        ResidentialWardId = residentialWardId;
        ResidentialAddressLine = residentialAddressLine;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }
}
