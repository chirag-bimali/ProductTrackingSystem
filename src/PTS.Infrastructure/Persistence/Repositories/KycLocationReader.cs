using Microsoft.EntityFrameworkCore;
using PTS.Application.Features.Kyc.Queries.GetKycLocations;

namespace PTS.Infrastructure.Persistence.Repositories;

public sealed class KycLocationReader(AppDbContext db) : IKycLocationReader
{
    public Task<List<MunicipalityChoice>> ListAsync(CancellationToken ct) =>
        db
            .Municipalities.AsNoTracking()
            .OrderBy(m => m.NameEn)
            .ThenBy(m => m.Id)
            .Select(m => new MunicipalityChoice(
                m.Id,
                m.NameEn + " · " + m.District.NameEn,
                m.NameNp + " · " + m.District.NameNp,
                m.Wards.OrderBy(w => w.Number).Select(w => new WardChoice(w.Id, w.Number)).ToList()
            ))
            .ToListAsync(ct);
}
