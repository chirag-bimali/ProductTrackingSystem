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
    private sealed class ApplicantCase
    {
        public required PersonalKycApplication Personal { get; init; }
        public KycCase? Case { get; init; }
    }

    private IQueryable<ApplicantCase> ForApplicant(Guid ownerId, BusinessKind? kind) =>
        from p in db.PersonalKycApplications.AsNoTracking()
        join candidate in db.KycCases on p.Id equals candidate.PersonalKycApplicationId into cases
        from c in cases.DefaultIfEmpty()
        where
            p.UserId == ownerId
            && (
                c == null
                    ? p.Status == KycApplicationStatus.Draft
                    : (BusinessKind?)c.Business!.Kind == kind
            )
        select new ApplicantCase { Personal = p, Case = c };

    public async Task<string?> GetOwnedDocumentKeyAsync(
        Guid ownerId,
        Guid documentId,
        CancellationToken ct
    )
    {
        var applicant = await KycApplicantRequirements.ForUserAsync(assignments, ownerId, ct);
        if (applicant == null)
            return null;
        return await (
            from d in db.KycDocuments
            join row in ForApplicant(ownerId, applicant.Kind)
                on d.PersonalKycApplicationId equals row.Personal.Id
            where d.Id == documentId
            select d.FileReference
        ).SingleOrDefaultAsync(ct);
    }

    public async Task<MyKycDraft?> GetOwnerDraftAsync(Guid ownerId, CancellationToken ct)
    {
        var applicant = await KycApplicantRequirements.ForUserAsync(assignments, ownerId, ct);
        if (applicant == null)
            return null;
        return await (
            from row in ForApplicant(ownerId, applicant.Kind)
            let p = row.Personal
            let c = row.Case
            select new MyKycDraft(
                c == null ? null : c.Id,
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
                || c != null
                    && c.Business != null
                    && c.Business.Status == KycApplicationStatus.Rejected
                    ? db
                        .KycReviewHistory.Where(h =>
                            h.PersonalKycApplicationId == p.Id
                            && h.Decision == KycReviewDecision.Rejected
                        )
                        .OrderByDescending(h => h.ReviewedAt)
                        .Select(h => h.Reason)
                        .FirstOrDefault()
                    : null,
                c == null || c.Business == null ? null : BusinessDetails.From(c.Business)
            )
        ).SingleOrDefaultAsync(ct);
    }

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
        var applicant = await KycApplicantRequirements.ForUserAsync(assignments, ownerId, ct);
        if (applicant is null || applicant.Kind is null && draft.Business != null)
            return KycApplicationLock.WrongAccount;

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
        if (c != null)
        {
            if (c.Business?.Kind != applicant.Kind)
                return KycApplicationLock.WrongAccount;
            if (personal.Status != KycApplicationStatus.Draft || c.SubmittedAt != null)
                return KycApplicationLock.NotEditable;
            return new SavedKycDraft(c.Id, personal.Id, c.BusinessKycApplicationId);
        }
        if (personal.Status != KycApplicationStatus.Draft)
            return Error.Conflict(
                "kyc.legacy_case",
                "A previous personal review cannot be submitted as a new business draft."
            );
        c = new KycCase(personal.Id);
        db.KycCases.Add(c);
        if (applicant.Kind is { } kind)
        {
            var business = new BusinessKycApplication(kind);
            c.Attach(business);
            db.BusinessKycApplications.Add(business);
        }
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
        var locked = await db.LockOwnedApplicationAsync(assignments, ownerId, caseId, ct);
        if (!locked.TryGetValue(out var owned, out var error))
            return error;
        var result = await SaveAsync(owned.Personal, owned.Case, draft, ct);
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
        var business = c.Business;
        if (draft.Business != null && business == null)
            return KycApplicationLock.WrongAccount;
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
                && business?.Status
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
        if (draft.Business is { } b && business != null)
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
        return new SavedKycDraft(c.Id, p.Id, c.BusinessKycApplicationId);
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
        var locked = await db.LockOwnedApplicationAsync(assignments, ownerId, caseId, ct);
        if (!locked.TryGetValue(out var owned, out var error))
            return error;
        var (personal, c) = owned;
        if (c.Business is null)
            return KycApplicationLock.WrongAccount;
        if (c.SubmittedAt != null || c.Business.Status != KycApplicationStatus.Draft)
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
