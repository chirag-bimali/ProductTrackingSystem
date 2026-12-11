using Microsoft.EntityFrameworkCore;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Features.Kyc;
using PTS.Application.Features.Kyc.Queries.GetApplicantReview;
using PTS.Application.Features.Kyc.Queries.GetReviewQueue;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

public sealed class KycReviewReader(AppDbContext db) : IKycReviewReader
{
    private sealed class EligibleCase
    {
        public required BusinessKycApplication Business { get; init; }
        public Guid CaseId { get; init; }
        public required PersonalKycApplication Personal { get; init; }
    }

    private IQueryable<EligibleCase> AssignedCases(Guid reviewerId) =>
        from reviewer in db.LocalAdmins.AsNoTracking()
        join kycCase in db.KycCases on reviewer.MunicipalityId equals kycCase.ReviewMunicipalityId
        join personal in db.PersonalKycApplications
            on kycCase.PersonalKycApplicationId equals personal.Id
        where
            reviewer.UserId == reviewerId && kycCase.Business != null && kycCase.SubmittedAt != null
        select new EligibleCase
        {
            CaseId = kycCase.Id,
            Personal = personal,
            Business = kycCase.Business!,
        };

    private IQueryable<EligibleCase> EligibleCases(Guid reviewerId) =>
        AssignedCases(reviewerId)
            .Where(row =>
                row.Personal.Status == KycApplicationStatus.PendingReview
                || row.Business.Status == KycApplicationStatus.PendingReview
            );

    public Task<bool> IsAssignedToApplicationAsync(
        Guid reviewerId,
        Guid applicationId,
        CancellationToken ct
    ) =>
        AssignedCases(reviewerId)
            .AnyAsync(
                row => row.Personal.Id == applicationId || row.Business.Id == applicationId,
                ct
            );

    public Task<string?> GetReviewDocumentKeyAsync(
        Guid reviewerId,
        Guid documentId,
        CancellationToken ct
    ) =>
        (
            from row in AssignedCases(reviewerId)
            join document in db.KycDocuments
                on row.Personal.Id equals document.PersonalKycApplicationId
            where document.Id == documentId
            select document.FileReference
        ).SingleOrDefaultAsync(ct);

    public Task<List<ReviewQueueItem>> GetQueueAsync(Guid reviewerId, CancellationToken ct) =>
        EligibleCases(reviewerId)
            .OrderBy(row =>
                row.Personal.Status == KycApplicationStatus.PendingReview
                    ? row.Personal.ReadyForReviewAt
                    : row.Business.ReadyForReviewAt
            )
            .ThenBy(row => row.Personal.UserId)
            .Select(row => new ReviewQueueItem(
                row.Personal.UserId,
                row.Personal.LegalName,
                1,
                row.Personal.Status == KycApplicationStatus.PendingReview ? "Personal" : "Business",
                row.Personal.Status == KycApplicationStatus.PendingReview
                    ? row.Personal.ReadyForReviewAt
                    : row.Business.ReadyForReviewAt
            ))
            .ToListAsync(ct);

    public Task<ApplicantReview?> GetApplicantAsync(
        Guid reviewerId,
        Guid applicantId,
        CancellationToken ct
    ) =>
        AssignedCases(reviewerId)
            .Where(row => row.Personal.UserId == applicantId)
            .Select(row => new ApplicantReview(
                row.Personal.UserId,
                row.CaseId,
                row.Personal.Id,
                row.Personal.Status.ToString(),
                row.Personal.Version,
                row.Personal.LegalName,
                row.Personal.DateOfBirth,
                row.Personal.CitizenshipNumber,
                row.Personal.ResidentialMunicipalityId,
                row.Personal.ResidentialWardId,
                row.Personal.ResidentialAddressLine,
                row.Personal.Status == KycApplicationStatus.PendingReview,
                row.Personal.Status == KycApplicationStatus.PendingReview
                    || row.Business.TransferredForReview
                        && row.Business.Status == KycApplicationStatus.PendingReview,
                db.KycDocuments.Where(d => d.PersonalKycApplicationId == row.Personal.Id)
                    .OrderBy(d => d.DocumentType)
                    .Select(d => new KycDocumentMetadata(
                        d.Id,
                        d.DocumentType.ToString(),
                        d.UploadedAt
                    ))
                    .ToList(),
                db.KycReviewHistory.Where(review =>
                        review.PersonalKycApplicationId == row.Personal.Id
                        && review.Decision == KycReviewDecision.Rejected
                    )
                    .OrderByDescending(review => review.ReviewedAt)
                    .ThenByDescending(review => review.Id)
                    .Select(review => review.Reason)
                    .FirstOrDefault(),
                BusinessDetails.From(row.Business),
                db.KycReviewHistory.Where(h => h.PersonalKycApplicationId == row.Personal.Id)
                    .OrderBy(h => h.ReviewedAt)
                    .ThenBy(h => h.Id)
                    .Select(h => new ReviewEntry(
                        h.BusinessKycApplicationId == null ? "Personal" : "Business",
                        h.Decision.ToString(),
                        h.Reason,
                        h.ReviewedByUserId,
                        h.ReviewMunicipalityId,
                        h.ReviewedAt
                    ))
                    .ToList()
            ))
            .SingleOrDefaultAsync(ct);
}
