using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.SubmitKyc;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

public sealed class KycSubmissionRepository(
    AppDbContext db,
    IValidator<SavedPersonalKycSubmission> validator
) : IKycSubmissionRepository
{
    public async Task<Result<Unit>> SubmitCollectorAsync(
        Guid ownerId,
        Guid caseId,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var locked = await db.LockOwnedApplicationAsync(ownerId, caseId, ct);

        if (!locked.TryGetValue(out var personal, out var error))
            return error;

        if (personal.Status is KycApplicationStatus.PendingReview or KycApplicationStatus.Approved)
            return Unit.Value;
        if (personal.Status is not (KycApplicationStatus.Draft or KycApplicationStatus.Rejected))
            return KycApplicationLock.NotEditable;

        var ward = await db
            .Wards.AsNoTracking()
            .SingleOrDefaultAsync(w => w.Id == personal.ResidentialWardId, ct);

        var slots = await db
            .KycDocuments.Where(d => d.PersonalKycApplicationId == personal.Id)
            .Select(d => d.DocumentType)
            .ToListAsync(ct);

        var validation = await validator.ValidateAsync(
            new SavedPersonalKycSubmission(personal, ward, slots),
            ct
        );
        if (!validation.IsValid)
            return Error.Validation(
                "kyc.incomplete_submission",
                "Complete the personal KYC form.",
                validation.ToDictionary()
            );

        var kycCase = await db.KycCases.SingleAsync(c => c.Id == caseId, ct);

        var now = DateTime.UtcNow;

        personal.SubmitForReview(now);

        kycCase.RouteForReview(ward!.MunicipalityId, now);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "IX_PersonalKycApplications_CitizenshipNumber"
                    }
            )
        {
            return Error.Conflict(
                "kyc.citizenship_number_reserved",
                "This citizenship number is already in use."
            );
        }

        await transaction.CommitAsync(ct);
        return Unit.Value;
    }
}
