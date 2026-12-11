using Microsoft.EntityFrameworkCore;
using PTS.Application.Common.Response;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

internal static class KycApplicationLock
{
    internal static readonly Error NotEditable = Error.Conflict(
        "kyc.not_editable",
        "This section is not editable."
    );

    internal static async Task<Result<PersonalKycApplication>> LockOwnedApplicationAsync(
        this AppDbContext db,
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
                  AND c."BusinessKycApplicationId" IS NOT NULL
                FOR UPDATE OF p
                """
            )
            .SingleOrDefaultAsync(ct);
        if (personal is null)
            return Error.NotFound("kyc.case_not_found", "The KYC case was not found.");
        return personal;
    }
}
