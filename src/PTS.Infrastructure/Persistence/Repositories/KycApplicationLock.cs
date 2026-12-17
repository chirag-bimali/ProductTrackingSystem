using Microsoft.EntityFrameworkCore;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Policies;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

internal static class KycApplicationLock
{
    internal static readonly Error NotEditable = Error.Conflict(
        "kyc.not_editable",
        "This section is not editable."
    );

    internal static readonly Error WrongAccount = Error.Forbidden(
        "kyc.account_path",
        "This application is not available for the current account."
    );

    internal static async Task<
        Result<(PersonalKycApplication Personal, KycCase Case)>
    > LockOwnedApplicationAsync(
        this AppDbContext db,
        IUserRoleRepository assignments,
        Guid ownerId,
        Guid caseId,
        CancellationToken ct
    )
    {
        var personal = await db
            .PersonalKycApplications.FromSql(
                $"""
                SELECT p.*, p.xmin FROM "PersonalKycApplications" p
                JOIN "KycCases" c ON c."PersonalKycApplicationId" = p."Id"
                WHERE c."Id" = {caseId} AND p."UserId" = {ownerId}
                FOR UPDATE OF p
                """
            )
            .SingleOrDefaultAsync(ct);
        if (personal is null)
            return Error.NotFound("kyc.case_not_found", "The KYC case was not found.");
        var current = await db
            .KycCases.Include(c => c.Business)
            .SingleAsync(c => c.Id == caseId, ct);
        var applicant = await KycApplicantRequirements.ForUserAsync(assignments, ownerId, ct);
        if (
            applicant is null
            || !applicant.CanResume(personal)
            || current.Business?.Kind != applicant.Kind
        )
            return WrongAccount;
        return (personal, current);
    }
}
