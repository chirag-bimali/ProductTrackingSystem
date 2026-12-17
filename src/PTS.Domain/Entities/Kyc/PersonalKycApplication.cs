namespace PTS.Domain.Entities.Kyc;

public enum KycApplicantPath
{
    Farmer,
    BusinessAccount,
    Collector,
}

public class PersonalKycApplication
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }

    // Survives business draft discard. Applications from before account paths have no value.
    public KycApplicantPath? ApplicantPath { get; private set; }
    public KycApplicationStatus Status { get; private set; }
    public uint Version { get; private set; }

    public string? LegalName { get; private set; }
    public DateOnly? DateOfBirth { get; private set; }
    public string? CitizenshipNumber { get; private set; }
    public int? ResidentialMunicipalityId { get; private set; }
    public int? ResidentialWardId { get; private set; }
    public string? ResidentialAddressLine { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? SubmittedAt { get; private set; }
    public DateTime? ReadyForReviewAt { get; private set; }

    public void SubmitForReview(DateTime submittedAt)
    {
        Status = KycApplicationStatus.PendingReview;
        SubmittedAt = submittedAt;
        ReadyForReviewAt = submittedAt;
        UpdatedAt = submittedAt;
    }

    private PersonalKycApplication() { }

    public void Touch(DateTime now) => UpdatedAt = now;

    public void Reject(DateTime reviewedAt, bool reassessTransferredApproval = false)
    {
        if (
            Status != KycApplicationStatus.PendingReview
            && !(reassessTransferredApproval && Status == KycApplicationStatus.Approved)
        )
            throw new InvalidOperationException("Personal review is not available.");
        Status = KycApplicationStatus.Rejected;
        UpdatedAt = reviewedAt;
    }

    public void Approve(DateTime reviewedAt)
    {
        if (Status != KycApplicationStatus.PendingReview)
            throw new InvalidOperationException("Only a pending application can be approved.");
        Status = KycApplicationStatus.Approved;
        UpdatedAt = reviewedAt;
    }

    public PersonalKycApplication(
        Guid userId,
        string? legalName = null,
        DateOnly? dateOfBirth = null,
        string? citizenshipNumber = null,
        int? residentialMunicipalityId = null,
        int? residentialWardId = null,
        string? residentialAddressLine = null,
        KycApplicantPath? applicantPath = null
    )
    {
        Id = Guid.NewGuid();
        UserId = userId;
        ApplicantPath = applicantPath;
        Status = KycApplicationStatus.Draft;
        CreatedAt = DateTime.UtcNow;
        ApplyDraftDetails(
            legalName,
            dateOfBirth,
            citizenshipNumber,
            residentialMunicipalityId,
            residentialWardId,
            residentialAddressLine
        );
        UpdatedAt = CreatedAt;
    }

    public void ApplyDraftDetails(
        string? legalName,
        DateOnly? dateOfBirth,
        string? citizenshipNumber,
        int? residentialMunicipalityId,
        int? residentialWardId,
        string? residentialAddressLine,
        bool replace = false
    )
    {
        LegalName = replace ? legalName : legalName ?? LegalName;
        DateOfBirth = replace ? dateOfBirth : dateOfBirth ?? DateOfBirth;
        CitizenshipNumber = replace ? citizenshipNumber : citizenshipNumber ?? CitizenshipNumber;
        ResidentialMunicipalityId = replace
            ? residentialMunicipalityId
            : residentialMunicipalityId ?? ResidentialMunicipalityId;
        ResidentialWardId = replace ? residentialWardId : residentialWardId ?? ResidentialWardId;
        ResidentialAddressLine = replace
            ? residentialAddressLine
            : residentialAddressLine ?? ResidentialAddressLine;
        UpdatedAt = DateTime.UtcNow;
    }
}
