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
                    .ToList()
            )
        ).SingleOrDefaultAsync(ct);

    public async Task<Result<SavedKycDraft>> CreateCollectorDraftAsync(
        Guid ownerId,
        SaveKycDraftCommand draft,
        CancellationToken ct
    )
    {
        var personal = await db.PersonalKycApplications.SingleOrDefaultAsync(
            p => p.UserId == ownerId,
            ct
        );
        if (personal is null)
        {
            personal = new PersonalKycApplication(ownerId);
            db.PersonalKycApplications.Add(personal);
        }
        else
        {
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
        var personal = await (
            from kycCase in db.KycCases
            join application in db.PersonalKycApplications
                on kycCase.PersonalKycApplicationId equals application.Id
            where
                kycCase.Id == caseId
                && kycCase.BusinessKycApplicationId == null
                && application.UserId == ownerId
            select application
        ).SingleOrDefaultAsync(ct);

        if (personal is null)
            return Error.NotFound("kyc.case_not_found", "The KYC case was not found.");

        if (personal.Status != KycApplicationStatus.Draft)
            return Error.Conflict("kyc.not_editable", "The personal application is not editable.");

        return await SaveDetailsAsync(personal, caseId, draft, ct);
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
