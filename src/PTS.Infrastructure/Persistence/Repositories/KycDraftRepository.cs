using Microsoft.EntityFrameworkCore;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc;
using PTS.Application.Features.Kyc.Commands.SaveKycDraft;
using PTS.Application.Features.Kyc.Policies;
using PTS.Application.Features.Kyc.Queries.GetMyKyc;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

public sealed class KycDraftRepository(AppDbContext db, IUserRoleRepository assignments)
    : IKycDraftRepository
{
    public Task<string?> GetOwnedDocumentKeyAsync(
        Guid ownerId,
        Guid documentId,
        CancellationToken ct
    ) =>
        (
            from d in db.KycDocuments
            join p in db.PersonalKycApplications on d.PersonalKycApplicationId equals p.Id
            where d.Id == documentId && p.UserId == ownerId
            select d.FileReference
        ).SingleOrDefaultAsync(ct);

    public Task<MyKycDraft?> GetOwnerDraftAsync(Guid ownerId, CancellationToken ct) =>
        (
            from p in db.PersonalKycApplications.AsNoTracking()
            join candidate in db.KycCases
                on p.Id equals candidate.PersonalKycApplicationId
                into cases
            from c in cases.DefaultIfEmpty()
            where
                p.UserId == ownerId
                && (c.Business != null || p.Status == KycApplicationStatus.Draft)
            select new MyKycDraft(
                c.Business == null ? null : c.Id,
                p.Id,
                p.Status.ToString(),
                p.LegalName,
                p.DateOfBirth,
                p.CitizenshipNumber,
                p.ResidentialMunicipalityId,
                p.ResidentialWardId,
                p.ResidentialAddressLine,
                db.KycDocuments.Where(d => d.PersonalKycApplicationId == p.Id)
                    .OrderBy(d => d.DocumentType)
                    .Select(d => new KycDocumentMetadata(
                        d.Id,
                        d.DocumentType.ToString(),
                        d.UploadedAt
                    ))
                    .ToList(),
                p.Status == KycApplicationStatus.Rejected
                || c.Business.Status == KycApplicationStatus.Rejected
                    ? db
                        .KycReviewHistory.Where(h =>
                            h.PersonalKycApplicationId == p.Id
                            && h.Decision == KycReviewDecision.Rejected
                        )
                        .OrderByDescending(h => h.ReviewedAt)
                        .Select(h => h.Reason)
                        .FirstOrDefault()
                    : null,
                c.Business == null ? null : BusinessDetails.From(c.Business)
            )
        ).SingleOrDefaultAsync(ct);

    public async Task<Result<SavedKycDraft>> CreateOwnerDraftAsync(
        Guid ownerId,
        SaveKycDraftCommand draft,
        CancellationToken ct
    )
    {
        await using var transaction =
            db.Database.CurrentTransaction == null
                ? await db.Database.BeginTransactionAsync(ct)
                : null;
        // Serialize even when there is no personal application row to lock yet.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM \"Users\" WHERE \"Id\" = {ownerId} FOR UPDATE",
            ct
        );
        var kind = KycApplicantRequirements.ForOwner(
            await assignments.GetRoleNamesAsync(ownerId, ct)
        );
        if (kind == null)
            return Error.Forbidden("kyc.owner_role", "One eligible business role is required.");

        var personal = await db.PersonalKycApplications.SingleOrDefaultAsync(
            p => p.UserId == ownerId,
            ct
        );
        if (personal == null)
        {
            personal = new PersonalKycApplication(ownerId);
            db.PersonalKycApplications.Add(personal);
        }
        var c = await db
            .KycCases.Include(c => c.Business)
            .SingleOrDefaultAsync(c => c.PersonalKycApplicationId == personal.Id, ct);
        if (c?.Business is not null)
        {
            if (c.Business.Kind != kind || c.Business.Status != KycApplicationStatus.Draft)
                return KycApplicationLock.NotEditable;
            return new SavedKycDraft(c.Id, personal.Id, c.Business.Id);
        }
        if (personal.Status != KycApplicationStatus.Draft)
            return Error.Conflict(
                "kyc.legacy_case",
                "A previous personal review cannot be submitted as a new business draft."
            );
        if (c == null)
        {
            c = new KycCase(personal.Id);
            db.KycCases.Add(c);
        }
        var business = new BusinessKycApplication(kind.Value);
        c.Attach(business);
        db.BusinessKycApplications.Add(business);
        var result = await SaveAsync(personal, c, draft, ct);
        if (result.IsSuccess && transaction != null)
            await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<Result<SavedKycDraft>> UpdateOwnerDraftAsync(
        Guid ownerId,
        Guid caseId,
        SaveKycDraftCommand draft,
        CancellationToken ct
    )
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var locked = await db.LockOwnedApplicationAsync(ownerId, caseId, ct);
        if (!locked.TryGetValue(out var p, out var error))
            return error;
        var c = await db.KycCases.Include(c => c.Business).SingleAsync(c => c.Id == caseId, ct);
        if (
            c.Business!.Kind
            != KycApplicantRequirements.ForOwner(await assignments.GetRoleNamesAsync(ownerId, ct))
        )
            return Error.Forbidden(
                "kyc.owner_role",
                "Business type must match the assigned owner role."
            );
        var result = await SaveAsync(p, c, draft, ct);
        if (result.IsSuccess)
            await tx.CommitAsync(ct);
        return result;
    }

    private async Task<Result<SavedKycDraft>> SaveAsync(
        PersonalKycApplication p,
        KycCase c,
        SaveKycDraftCommand draft,
        CancellationToken ct
    )
    {
        var business = c.Business!;
        bool editsPersonal =
            draft.ReplacePersonal
            || draft.Business == null
            || draft.LegalName != null
            || draft.DateOfBirth != null
            || draft.CitizenshipNumber != null
            || draft.ResidentialMunicipalityId != null
            || draft.ResidentialWardId != null
            || draft.ResidentialAddressLine != null;
        if (
            editsPersonal
                && p.Status is not (KycApplicationStatus.Draft or KycApplicationStatus.Rejected)
            || draft.Business != null
                && business.Status
                    is not (KycApplicationStatus.Draft or KycApplicationStatus.Rejected)
        )
            return KycApplicationLock.NotEditable;

        if (
            !await ValidAddressAsync(draft.ResidentialMunicipalityId, draft.ResidentialWardId, ct)
            || !await ValidAddressAsync(draft.Business?.MunicipalityId, draft.Business?.WardId, ct)
        )
            return Error.Validation(
                "kyc.invalid_address",
                "Select an existing municipality and ward."
            );

        if (editsPersonal)
            p.ApplyDraftDetails(
                draft.LegalName,
                draft.DateOfBirth,
                draft.CitizenshipNumber,
                draft.ResidentialMunicipalityId,
                draft.ResidentialWardId,
                draft.ResidentialAddressLine,
                draft.ReplacePersonal
            );
        if (draft.Business is { } b)
        {
            if (
                business.Kind == BusinessKind.Farm
                    && (b.PanNumber != null || b.RegistrationNumber != null)
                || business.Kind is BusinessKind.Retail or BusinessKind.Wholesale
                    && b.Classification != null
            )
                return Error.Validation(
                    "kyc.business_fields",
                    "These fields do not belong to the assigned business type."
                );
            business.Edit(
                b.Name,
                b.MunicipalityId,
                b.WardId,
                b.AddressLine,
                b.PanNumber,
                b.RegistrationNumber,
                b.Classification,
                b.ReplaceFields
            );
        }
        await db.SaveChangesAsync(ct);
        return new SavedKycDraft(c.Id, p.Id, business.Id);
    }

    private async Task<bool> ValidAddressAsync(
        int? municipality,
        int? ward,
        CancellationToken ct
    ) =>
        (municipality == null || await db.Municipalities.AnyAsync(m => m.Id == municipality, ct))
        && (ward == null || await db.Wards.AnyAsync(w => w.Id == ward, ct));

    public async Task<Result<Unit>> DiscardAsync(Guid ownerId, Guid caseId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var locked = await db.LockOwnedApplicationAsync(ownerId, caseId, ct);
        if (!locked.TryGetValue(out var personal, out var error))
            return error;
        var c = await db.KycCases.Include(c => c.Business).SingleAsync(c => c.Id == caseId, ct);
        if (c.SubmittedAt != null || c.Business!.Status != KycApplicationStatus.Draft)
            return KycApplicationLock.NotEditable;
        await db
            .KycDocuments.Where(d =>
                d.PersonalKycApplicationId == personal.Id
                && d.DocumentType > KycDocumentType.PersonalPhoto
            )
            .ExecuteDeleteAsync(ct);
        db.KycCases.Remove(c);
        db.BusinessKycApplications.Remove(c.Business);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Unit.Value;
    }
}
