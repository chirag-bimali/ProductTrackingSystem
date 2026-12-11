using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc;
using PTS.Application.Features.Kyc.Commands.SubmitKyc;
using PTS.Application.Features.Kyc.Policies;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

public sealed class KycSubmissionRepository(
    AppDbContext db,
    IUserRoleRepository assignments,
    IValidator<SavedPersonalKycSubmission> validator
) : IKycSubmissionRepository
{
    public async Task<Result<Unit>> SubmitOwnerAsync(
        Guid ownerId,
        Guid caseId,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var locked = await db.LockOwnedApplicationAsync(ownerId, caseId, ct);

        if (!locked.TryGetValue(out var personal, out var error))
            return error;

        var kycCase = await db
            .KycCases.Include(c => c.Business)
            .SingleAsync(c => c.Id == caseId, ct);
        var business = kycCase.Business!;
        if (
            business.Kind
            != KycApplicantRequirements.ForOwner(await assignments.GetRoleNamesAsync(ownerId, ct))
        )
            return Error.Forbidden(
                "kyc.owner_role",
                "Business type must match the assigned owner role."
            );
        var initial =
            personal.Status == KycApplicationStatus.Draft
            && business.Status == KycApplicationStatus.Draft;
        var submitPersonal = initial || personal.Status == KycApplicationStatus.Rejected;
        var submitBusiness = initial || business.Status == KycApplicationStatus.Rejected;
        if (!submitPersonal && !submitBusiness)
            return Unit.Value;

        var slots = await db
            .KycDocuments.Where(d => d.PersonalKycApplicationId == personal.Id)
            .Select(d => d.DocumentType)
            .ToListAsync(ct);
        var errors = new Dictionary<string, string[]>();
        if (submitPersonal)
        {
            var ward = await db.Wards.SingleOrDefaultAsync(
                w => w.Id == personal.ResidentialWardId,
                ct
            );
            var validation = await validator.ValidateAsync(
                new SavedPersonalKycSubmission(personal, ward, slots),
                ct
            );
            foreach (var pair in validation.ToDictionary())
                errors[pair.Key] = pair.Value;
        }
        if (submitBusiness)
        {
            var addressValid = await db.Wards.AnyAsync(
                w => w.Id == business.WardId && w.MunicipalityId == business.MunicipalityId,
                ct
            );
            foreach (var pair in BusinessKycRequirements.Missing(business, slots, addressValid))
                errors[pair.Key] = pair.Value;
        }
        if (errors.Count != 0)
            return Error.Validation(
                "kyc.incomplete_submission",
                "Complete the required KYC fields and evidence.",
                errors
            );

        var now = DateTime.UtcNow;
        if (submitBusiness)
        {
            var municipality = business.MunicipalityId!.Value;
            var transferred =
                kycCase.ReviewMunicipalityId != null
                && kycCase.ReviewMunicipalityId != municipality;
            business.Submit(now, personal.Status == KycApplicationStatus.Approved, transferred);
            kycCase.RouteForReview(municipality, now);
            personal.Touch(now); // One concurrency token covers both sections and their assignment.
        }
        if (submitPersonal)
            personal.SubmitForReview(now);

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
