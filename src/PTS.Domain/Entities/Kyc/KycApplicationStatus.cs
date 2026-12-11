namespace PTS.Domain.Entities.Kyc;

public enum KycApplicationStatus
{
    Draft = 0,
    PendingReview = 1,
    Approved = 2,
    Rejected = 3,
    WaitingForPersonalApproval = 4,
}
