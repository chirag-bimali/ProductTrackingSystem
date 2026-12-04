using Microsoft.EntityFrameworkCore;
using Npgsql;
using PTS.Application.Abstractions.FileStorage;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Features.Kyc.Queries.GetKycReviewQueue;
using PTS.Domain.Entities.Kyc;
using PTS.Infrastructure.Persistence.Configurations;

namespace PTS.Infrastructure.Persistence.Repositories;

internal sealed class KycSubmissionRepository(AppDbContext db, IKycFileStorage storage)
    : IKycSubmissionRepository
{
    public Task<BusinessProfile?> FindBusinessProfileOwnedByApplicantAsync(
        Guid applicantId,
        Guid profileId,
        CancellationToken ct
    ) =>
        db
            .BusinessProfiles.AsNoTracking()
            .SingleOrDefaultAsync(
                profile => profile.OwnerId == applicantId && profile.Id == profileId,
                ct
            );

    public Task<bool> HasKycSubmissionForBusinessProfileAsync(
        Guid profileId,
        CancellationToken ct
    ) => db.KycSubmissions.AnyAsync(submission => submission.BusinessProfileId == profileId, ct);

    public Task<KycSubmission?> FindByRequestIdAsync(
        Guid applicantId,
        Guid requestId,
        CancellationToken ct
    ) =>
        WithApplications(SubmissionsInScope(applicantId, reviewerId: null))
            .SingleOrDefaultAsync(submission => submission.RequestId == requestId, ct);

    public Task<KycSubmission?> FindByReferenceAsync(
        Guid applicantId,
        Guid reference,
        CancellationToken ct
    ) =>
        WithApplications(SubmissionsInScope(applicantId, reviewerId: null))
            .SingleOrDefaultAsync(submission => submission.Reference == reference, ct);

    public Task<KycSubmission?> FindForReviewAsync(
        Guid reviewerId,
        Guid reference,
        CancellationToken ct
    ) =>
        WithApplications(SubmissionsInScope(applicantId: null, reviewerId))
            .Include(submission => submission.BusinessProfile)
            .SingleOrDefaultAsync(submission => submission.Reference == reference, ct);

    public Task<Guid?> FindApplicantForReviewAsync(
        Guid reviewerId,
        Guid reference,
        CancellationToken ct
    ) =>
        SubmissionsInScope(applicantId: null, reviewerId)
            .Where(submission => submission.Reference == reference)
            .Select(submission => (Guid?)submission.ApplicantId)
            .SingleOrDefaultAsync(ct);

    public async Task<bool> TryDecidePersonalAsync(
        Guid reviewerId,
        Guid reference,
        Guid applicationId,
        KycStatus decision,
        string? rejectionReason,
        CancellationToken ct
    )
    {
        var scoped = SubmissionsInScope(applicantId: null, reviewerId);
        var decidedAt = DateTimeOffset.UtcNow;
        // The unique submission/kind row is the current version. Check Pending in the UPDATE.
        var updated = await db.Set<PersonalKycApplication>()
            .Where(application =>
                application.SubmissionReference == reference
                && application.Id == applicationId
                && application.Status == KycStatus.Pending
                && scoped.Any(submission =>
                    submission.Reference == application.SubmissionReference
                    && submission.ApplicantId != reviewerId
                )
            )
            .ExecuteUpdateAsync(
                setters =>
                    setters
                        .SetProperty(application => application.Status, decision)
                        .SetProperty(application => application.ReviewedById, reviewerId)
                        .SetProperty(application => application.DecidedAt, decidedAt)
                        .SetProperty(application => application.RejectionReason, rejectionReason),
                ct
            );
        return updated == 1;
    }

    private static IQueryable<KycSubmission> WithApplications(
        IQueryable<KycSubmission> submissions
    ) =>
        submissions
            .AsNoTracking()
            .AsSplitQuery()
            .Include(submission => submission.Applications)
                .ThenInclude(application => application.Documents)
                    .ThenInclude(document => document.Pages)
            .Include(submission => submission.Applications)
                .ThenInclude(application => application.Ward)
                    .ThenInclude(ward => ward.Municipality)
                        .ThenInclude(municipality => municipality.District);

    private IQueryable<KycSubmission> SubmissionsInScope(Guid? applicantId, Guid? reviewerId) =>
        db.KycSubmissions.Where(submission =>
            submission.ApplicantId == applicantId
            || db.LocalAdmins.Any(assignment =>
                assignment.UserId == reviewerId
                && assignment.MunicipalityId == submission.ReviewMunicipalityId
            )
        );

    public async Task<KycReviewQueue> GetReviewQueueAsync(
        Guid reviewerId,
        int pageNumber,
        int pageSize,
        CancellationToken ct
    )
    {
        var scoped = SubmissionsInScope(applicantId: null, reviewerId);
        var totalCount = await scoped.CountAsync(ct);
        var offset = (pageNumber - 1L) * pageSize;
        List<KycReviewQueueItem> items = [];
        if (offset < totalCount)
        {
            items = await scoped
                .OrderByDescending(submission => submission.SubmittedAt)
                .ThenBy(submission => submission.Reference)
                .Skip((int)offset)
                .Take(pageSize)
                .Select(submission => new KycReviewQueueItem(
                    submission.Reference,
                    submission.Applications.OfType<BusinessKycApplication>().Single().NameEn,
                    submission.Applications.OfType<BusinessKycApplication>().Single().NameNp,
                    submission.SubmittedAt,
                    submission
                        .Applications.OfType<PersonalKycApplication>()
                        .Single()
                        .Status.ToString(),
                    submission
                        .Applications.OfType<BusinessKycApplication>()
                        .Single()
                        .Status.ToString()
                ))
                .ToListAsync(ct);
        }

        return new(
            items,
            pageNumber,
            pageSize,
            totalCount,
            (int)Math.Ceiling((double)totalCount / pageSize)
        );
    }

    public async Task<KycEvidenceFile?> OpenEvidenceAsync(
        Guid viewerId,
        bool canReview,
        Guid reference,
        Guid documentId,
        int pageNumber,
        CancellationToken ct
    )
    {
        var page = await (
            from submission in SubmissionsInScope(viewerId, reviewerId: canReview ? viewerId : null)
            where submission.Reference == reference
            from application in submission.Applications
            from document in application.Documents
            where document.Id == documentId
            from evidence in document.Pages
            where evidence.PageNumber == pageNumber
            select new { evidence.StorageKey, evidence.ContentType }
        ).SingleOrDefaultAsync(ct);

        return page is not null && storage.OpenRead(page.StorageKey) is { } content
            ? new(content, page.ContentType)
            : null;
    }

    public async Task<bool> TryFileAsync(
        KycSubmission submission,
        BusinessProfile? newProfile,
        IReadOnlyList<KycFileWrite> files,
        CancellationToken ct
    )
    {
        var written = new List<Guid>(files.Count);
        var mayHaveCommitted = false;
        try
        {
            foreach (var file in files)
            {
                await using var source = file.OpenReadStream();
                await storage.WriteAsync(file.StorageKey, source, ct);
                written.Add(file.StorageKey);
            }

            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            if (newProfile is not null)
                db.BusinessProfiles.Add(newProfile);
            db.KycSubmissions.Add(submission);
            await db.SaveChangesAsync(ct);

            // Once COMMIT is sent, a lost connection can conceal a successful commit. Keep the files in that case.
            ct.ThrowIfCancellationRequested();
            mayHaveCommitted = true;
            try
            {
                await transaction.CommitAsync(CancellationToken.None);
            }
            catch (PostgresException exception)
                when (exception.InvariantSeverity == "ERROR"
                    && !exception.SqlState.StartsWith("08", StringComparison.Ordinal)
                    && exception.SqlState != PostgresErrorCodes.StatementCompletionUnknown
                )
            {
                // PostgreSQL rejected COMMIT and rolled back, so the staged files are unreferenced.
                mayHaveCommitted = false;
                throw;
            }

            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: KycConfiguration.InitialFilingIndex
                            or KycConfiguration.ApplicantRequestIndex,
                    }
            )
        {
            return false;
        }
        finally
        {
            if (!mayHaveCommitted)
            {
                foreach (var key in written)
                    storage.TryDelete(key);
            }
        }
    }
}
