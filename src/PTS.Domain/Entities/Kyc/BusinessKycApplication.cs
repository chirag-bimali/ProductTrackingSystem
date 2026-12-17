namespace PTS.Domain.Entities.Kyc;

public enum BusinessKind
{
    Farm,
    Retail,
    Wholesale,
    Factory,

    // Keep the earlier values distinct from an application with no unit type selected at sign-up.
    BusinessAccount,
}

public sealed class BusinessKycApplication
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public BusinessKind Kind { get; private set; }
    public string? Name { get; private set; }
    public int? MunicipalityId { get; private set; }
    public int? WardId { get; private set; }
    public string? AddressLine { get; private set; }
    public string? PanNumber { get; private set; }
    public string? RegistrationNumber { get; private set; }
    public string? Classification { get; private set; }
    public KycApplicationStatus Status { get; private set; }
    public DateTime? SubmittedAt { get; private set; }
    public DateTime? ReadyForReviewAt { get; private set; }
    public bool TransferredForReview { get; private set; }

    public BusinessKycApplication(BusinessKind kind) => Kind = kind;

    public void Edit(
        string? name,
        int? municipality,
        int? ward,
        string? address,
        string? pan,
        string? registration,
        string? classification,
        bool replace = false
    )
    {
        if (Status is not (KycApplicationStatus.Draft or KycApplicationStatus.Rejected))
            throw new InvalidOperationException("Business details are locked.");
        Name = replace ? name?.Trim() : name?.Trim() ?? Name;
        MunicipalityId = replace ? municipality : municipality ?? MunicipalityId;
        WardId = replace ? ward : ward ?? WardId;
        AddressLine = replace ? address?.Trim() : address?.Trim() ?? AddressLine;
        PanNumber = replace ? pan?.Trim() : pan?.Trim() ?? PanNumber;
        RegistrationNumber = replace
            ? registration?.Trim()
            : registration?.Trim() ?? RegistrationNumber;
        Classification = replace
            ? classification?.Trim()
            : classification?.Trim() ?? Classification;
    }

    public void Submit(DateTime now, bool identityApproved, bool transferred)
    {
        if (Status is not (KycApplicationStatus.Draft or KycApplicationStatus.Rejected))
            throw new InvalidOperationException("Business has already been submitted.");
        SubmittedAt = now;
        TransferredForReview = transferred;
        Status = KycApplicationStatus.WaitingForPersonalApproval;
        if (identityApproved)
            Release(now);
    }

    public void Release(DateTime now)
    {
        if (Status != KycApplicationStatus.WaitingForPersonalApproval)
            throw new InvalidOperationException("Business is not waiting for identity approval.");
        Status = KycApplicationStatus.PendingReview;
        ReadyForReviewAt = now;
    }

    public void ReturnToPersonalReview()
    {
        if (!TransferredForReview || Status != KycApplicationStatus.PendingReview)
            throw new InvalidOperationException("Not a transferred business under review.");
        Status = KycApplicationStatus.WaitingForPersonalApproval;
        TransferredForReview = false;
        ReadyForReviewAt = null;
    }

    public void Decide(KycReviewDecision decision)
    {
        if (Status != KycApplicationStatus.PendingReview)
            throw new InvalidOperationException("Business is not ready for review.");
        Status =
            decision == KycReviewDecision.Approved
                ? KycApplicationStatus.Approved
                : KycApplicationStatus.Rejected;
        TransferredForReview = false;
    }
}

public sealed class ApprovedBusiness
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid OwnerId { get; private set; }
    public Guid ApplicationId { get; private set; }
    public Guid? FactoryId { get; private set; }

    public ApprovedBusiness(Guid ownerId, Guid applicationId, Guid? factoryId) =>
        (OwnerId, ApplicationId, FactoryId) = (ownerId, applicationId, factoryId);
}
