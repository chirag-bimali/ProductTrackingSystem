using Microsoft.EntityFrameworkCore;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Features.Kyc.Queries.GetMyBusiness;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

public sealed class ApprovedBusinessReader(AppDbContext db, IUserRoleRepository assignments)
    : IApprovedBusinessReader
{
    public async Task<ActiveBusiness?> FindAsync(Guid ownerId, CancellationToken ct)
    {
        var cases = await KycApplicantCase.ForUserAsync(db, assignments, ownerId, ct);
        return await (
            from row in cases
            join b in db.ApprovedBusinesses
                on row.Case!.BusinessKycApplicationId equals b.ApplicationId
            where
                b.OwnerId == ownerId
                && row.Personal.Status == KycApplicationStatus.Approved
                && row.Case!.Business!.Status == KycApplicationStatus.Approved
            select new ActiveBusiness(
                b.Id,
                row.Case!.Business!.Name!,
                row.Case.Business.Kind.ToString(),
                b.FactoryId
            )
        ).SingleOrDefaultAsync(ct);
    }
}
