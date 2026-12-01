using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycSubmissionRepository
{
    Task<BusinessProfile?> FindOwnedProfileAsync(
        Guid applicantId,
        Guid profileId,
        CancellationToken ct
    );
    Task<bool> HasInitialSubmissionAsync(Guid profileId, CancellationToken ct);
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

    // Returns false for a concurrent initial filing or reuse of the applicant's request ID.
    Task<bool> TryFileAsync(
        KycSubmission submission,
        BusinessProfile? newProfile,
        IReadOnlyList<KycFileWrite> files,
        CancellationToken ct
    );
}

public sealed record KycFileWrite(Guid StorageKey, Func<Stream> OpenReadStream);
