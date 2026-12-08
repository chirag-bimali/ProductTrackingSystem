using Microsoft.EntityFrameworkCore;
using Npgsql;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc;
using PTS.Application.Features.Kyc.Commands.SaveKycDraft;
using PTS.Application.Features.Kyc.Queries.GetMyKyc;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

public sealed class KycDraftRepository(AppDbContext db, IUnitOfWork unitOfWork)
    : IKycDraftRepository
{
    public Task<string?> GetOwnedDocumentKeyAsync(
        Guid ownerId,
        Guid documentId,
        CancellationToken ct
    ) =>
        (
            from document in db.KycDocuments
            join personal in db.PersonalKycApplications
                on document.PersonalKycApplicationId equals personal.Id
            where document.Id == documentId && personal.UserId == ownerId
            select document.FileReference
        ).SingleOrDefaultAsync(ct);

    public Task<MyKycDraft?> GetCollectorDraftAsync(Guid ownerId, CancellationToken ct) =>
        (
            from kycCase in db.KycCases
            join personal in db.PersonalKycApplications
                on kycCase.PersonalKycApplicationId equals personal.Id
            where personal.UserId == ownerId && kycCase.BusinessKycApplicationId == null
            select new MyKycDraft(
                kycCase.Id,
                personal.Id,
                personal.Status.ToString(),
                personal.LegalName,
                personal.DateOfBirth,
                personal.CitizenshipNumber,
                personal.ResidentialMunicipalityId,
                personal.ResidentialWardId,
                personal.ResidentialAddressLine,
                db.KycDocuments.Where(d => d.PersonalKycApplicationId == personal.Id)
                    .OrderBy(d => d.DocumentType)
                    .Select(d => new KycDocumentMetadata(
                        d.Id,
                        d.DocumentType.ToString(),
                        d.UploadedAt
                    ))
                    .ToList(),
                personal.Status == KycApplicationStatus.Rejected
                    ? db.KycReviewHistory
                        .Where(review => review.PersonalKycApplicationId == personal.Id
                            && review.Decision == KycReviewDecision.Rejected)
                        .OrderByDescending(review => review.ReviewedAt)
                        .ThenByDescending(review => review.Id)
                        .Select(review => review.Reason)
                        .FirstOrDefault()
                    : null
            )
        ).SingleOrDefaultAsync(ct);

    public async Task<Result<SavedKycDraft>> CreateCollectorDraftAsync(
        Guid ownerId,
        SaveKycDraftCommand draft,
        CancellationToken ct
    )
    {
        // A first upload already owns a transaction that must include its file reference.
        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(ct)
            : null;
        var result = await FindOrCreateDraftAsync(ownerId, draft, ct);
        if (result.IsSuccess && transaction is not null)
            await transaction.CommitAsync(ct);
        return result;
    }

    private async Task<Result<SavedKycDraft>> FindOrCreateDraftAsync(
        Guid ownerId,
        SaveKycDraftCommand draft,
        CancellationToken ct
    )
    {
        var personal = await db
            .PersonalKycApplications.FromSql(
                $"""SELECT *, xmin FROM "PersonalKycApplications" WHERE "UserId" = {ownerId} FOR UPDATE"""
            )
            .SingleOrDefaultAsync(ct);
        if (personal is null)
        {
            personal = new PersonalKycApplication(ownerId);
            db.PersonalKycApplications.Add(personal);
        }
        else
        {
            if (
                personal.Status is not (KycApplicationStatus.Draft or KycApplicationStatus.Rejected)
            )
                return KycApplicationLock.NotEditable;
            var existing = await FindCollectorDraftAsync(ownerId, ct);
            if (existing is not null)
                return existing;
        }

        var collectorCase = new KycCase(personal.Id);
        db.KycCases.Add(collectorCase);
        try
        {
            return await SaveDetailsAsync(personal, collectorCase.Id, draft, ct);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "IX_PersonalKycApplications_UserId"
                            or "IX_KycCases_PersonalKycApplicationId"
                    }
            )
        {
            // Another first save committed while this request was creating the draft.
            // A first upload can still save a document in this context. Drop the losing
            // draft changes so its next SaveChanges does not retry the failed insert.
            db.Entry(collectorCase).State = EntityState.Detached;
            db.Entry(personal).State = EntityState.Detached;
            var existing = await FindCollectorDraftAsync(ownerId, ct);
            if (existing is null)
                throw;
            var editable = await db.LockEditableApplicationAsync(ownerId, existing.CaseId, ct);
            if (!editable.TryGetValue(out _, out var error))
                return error;
            return existing;
        }
    }

    private Task<SavedKycDraft?> FindCollectorDraftAsync(Guid ownerId, CancellationToken ct) =>
        (
            from kycCase in db.KycCases
            join personal in db.PersonalKycApplications
                on kycCase.PersonalKycApplicationId equals personal.Id
            where personal.UserId == ownerId && kycCase.BusinessKycApplicationId == null
            select new SavedKycDraft(kycCase.Id, personal.Id)
        ).SingleOrDefaultAsync(ct);

    public async Task<Result<SavedKycDraft>> UpdateCollectorDraftAsync(
        Guid ownerId,
        Guid caseId,
        SaveKycDraftCommand draft,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var editable = await db.LockEditableApplicationAsync(ownerId, caseId, ct);
        if (!editable.TryGetValue(out var personal, out var error))
            return error;

        var result = await SaveDetailsAsync(personal, caseId, draft, ct);
        if (result.IsSuccess)
            await transaction.CommitAsync(ct);
        return result;
    }

    private async Task<Result<SavedKycDraft>> SaveDetailsAsync(
        PersonalKycApplication personal,
        Guid caseId,
        SaveKycDraftCommand draft,
        CancellationToken ct
    )
    {
        personal.ApplyDraftDetails(
            draft.LegalName,
            draft.DateOfBirth,
            draft.CitizenshipNumber,
            draft.ResidentialMunicipalityId,
            draft.ResidentialWardId,
            draft.ResidentialAddressLine
        );

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.ForeignKeyViolation,
                        ConstraintName: "FK_PersonalKycApplications_Municipalities_ResidentialMunicipal~"
                            or "FK_PersonalKycApplications_Wards_ResidentialWardId"
                    }
            )
        {
            return Error.Validation(
                "kyc.invalid_address",
                "The selected municipality or ward does not exist."
            );
        }

        return new SavedKycDraft(caseId, personal.Id);
    }
}
