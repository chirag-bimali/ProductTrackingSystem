using PTS.Application.Features.Kyc.Queries.GetKycReviewQueue;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycSubmissionRepository
{
    Task<BusinessProfile?> FindBusinessProfileOwnedByApplicantAsync(
        Guid applicantId,
        Guid profileId,
        CancellationToken ct
    );
    Task<bool> HasKycSubmissionForBusinessProfileAsync(Guid profileId, CancellationToken ct);
    Task<KycSubmission?> FindByRequestIdAsync(
        Guid applicantId,
        Guid requestId,
        CancellationToken ct
    );
    Task<KycSubmission?> FindByReferenceAsync(
        Guid applicantId,
        Guid reference,
        CancellationToken ct
    );
    Task<KycReviewQueue> GetReviewQueueAsync(
        Guid reviewerId,
        int pageNumber,
        int pageSize,
        CancellationToken ct
    );
    Task<KycSubmission?> FindForReviewAsync(Guid reviewerId, Guid reference, CancellationToken ct);
    Task<Guid?> FindApplicantForReviewAsync(Guid reviewerId, Guid reference, CancellationToken ct);
    Task<bool> TryDecidePersonalAsync(
        Guid reviewerId,
        Guid reference,
        Guid applicationId,
        KycStatus decision,
        string? rejectionReason,
        CancellationToken ct
    );
    Task<KycEvidenceFile?> OpenEvidenceAsync(
        Guid viewerId,
        bool canReview,
        Guid reference,
        Guid documentId,
        int pageNumber,
        CancellationToken ct
    );

    // Returns false for a concurrent initial filing or reuse of the applicant's request ID.
    Task<bool> TryFileAsync(
        KycSubmission submission,
        BusinessProfile? newProfile,
        IReadOnlyList<KycFileWrite> files,
        CancellationToken ct
    );
}

public sealed record KycFileWrite(Guid StorageKey, Func<Stream> OpenReadStream);

public sealed record KycEvidenceFile(Stream Content, string ContentType);
