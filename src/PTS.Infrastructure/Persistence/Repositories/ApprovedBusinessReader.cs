using Microsoft.EntityFrameworkCore;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Features.Kyc.Policies;
using PTS.Application.Features.Kyc.Queries.GetMyBusiness;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

public sealed class ApprovedBusinessReader(AppDbContext db, IUserRoleRepository assignments)
    : IApprovedBusinessReader
{
    public async Task<ActiveBusiness?> FindAsync(Guid ownerId, CancellationToken ct)
    {
        var applicant = await KycApplicantRequirements.ForUserAsync(assignments, ownerId, ct);
        if (applicant?.Kind is not { } kind)
            return null;

        return await (
            from b in db.ApprovedBusinesses
            join c in db.KycCases on b.ApplicationId equals c.BusinessKycApplicationId
            join p in db.PersonalKycApplications on c.PersonalKycApplicationId equals p.Id
            where
                b.OwnerId == ownerId
                && p.UserId == ownerId
                && p.Status == KycApplicationStatus.Approved
                && c.Business!.Kind == kind
                && c.Business.Status == KycApplicationStatus.Approved
            select new ActiveBusiness(
                b.Id,
                c.Business!.Name!,
                c.Business.Kind.ToString(),
                b.FactoryId
            )
        ).SingleOrDefaultAsync(ct);
    }
}
