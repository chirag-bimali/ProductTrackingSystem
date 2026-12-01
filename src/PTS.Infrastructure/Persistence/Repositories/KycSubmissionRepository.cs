using Microsoft.EntityFrameworkCore;
using Npgsql;
using PTS.Application.Abstractions.Persistence;
using PTS.Domain.Entities.Kyc;
using PTS.Infrastructure.FileStorage;
using PTS.Infrastructure.Persistence.Configurations;

namespace PTS.Infrastructure.Persistence.Repositories;

internal sealed class KycSubmissionRepository(AppDbContext db, IKycFileStorage storage)
    : IKycSubmissionRepository
{
    public Task<BusinessProfile?> FindOwnedProfileAsync(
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

    public Task<bool> HasInitialSubmissionAsync(Guid profileId, CancellationToken ct) =>
        db.KycSubmissions.AnyAsync(submission => submission.BusinessProfileId == profileId, ct);

    public Task<KycSubmission?> FindByRequestIdAsync(
        Guid applicantId,
        Guid requestId,
        CancellationToken ct
    ) =>
        ReceiptsFor(applicantId)
            .SingleOrDefaultAsync(submission => submission.RequestId == requestId, ct);

    public Task<KycSubmission?> FindByReferenceAsync(
        Guid applicantId,
        Guid reference,
        CancellationToken ct
    ) =>
        ReceiptsFor(applicantId)
            .SingleOrDefaultAsync(submission => submission.Reference == reference, ct);

    private IQueryable<KycSubmission> ReceiptsFor(Guid applicantId) =>
        db
            .KycSubmissions.AsNoTracking()
            .AsSplitQuery()
            .Where(submission => submission.ApplicantId == applicantId)
            .Include(submission => submission.Applications)
                .ThenInclude(application => application.Documents)
                    .ThenInclude(document => document.Pages)
            .Include(submission => submission.Applications)
                .ThenInclude(application => application.Ward)
                    .ThenInclude(ward => ward.Municipality)
                        .ThenInclude(municipality => municipality.District);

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
