using PTS.Application.Features.Kyc.Queries.GetApplicantReview;
using PTS.Application.Features.Kyc.Queries.GetReviewQueue;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycReviewReader
{
    Task<bool> IsAssignedToApplicationAsync(Guid reviewerId, Guid applicationId, CancellationToken ct);
    Task<string?> GetReviewDocumentKeyAsync(Guid reviewerId, Guid documentId, CancellationToken ct);
    Task<List<ReviewQueueItem>> GetQueueAsync(Guid reviewerId, CancellationToken ct);
    Task<ApplicantReview?> GetApplicantAsync(Guid reviewerId, Guid applicantId, CancellationToken ct);
}
