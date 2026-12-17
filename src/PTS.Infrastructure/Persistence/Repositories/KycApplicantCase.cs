using Microsoft.EntityFrameworkCore;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Features.Kyc.Policies;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

// The same scope protects the applicant's form, private files and approved result.
internal sealed class KycApplicantCase
{
    public required PersonalKycApplication Personal { get; init; }
    public KycCase? Case { get; init; }

    public static async Task<IQueryable<KycApplicantCase>> ForUserAsync(
        AppDbContext db,
        IUserRoleRepository assignments,
        Guid ownerId,
        CancellationToken ct
    )
    {
        var applicant = await KycApplicantRequirements.ForUserAsync(assignments, ownerId, ct);
        var path = applicant?.Path;
        var kind = applicant?.Kind;
        var acceptsLegacy = applicant?.AcceptsLegacy == true;
        return from p in db.PersonalKycApplications.AsNoTracking()
            join candidate in db.KycCases
                on p.Id equals candidate.PersonalKycApplicationId
                into cases
            from c in cases.DefaultIfEmpty()
            where
                path != null
                && p.UserId == ownerId
                && (p.ApplicantPath == path || p.ApplicantPath == null && acceptsLegacy)
                && (
                    c == null
                        ? p.Status == KycApplicationStatus.Draft
                        : (BusinessKind?)c.Business!.Kind == kind
                )
            select new KycApplicantCase { Personal = p, Case = c };
    }
}
