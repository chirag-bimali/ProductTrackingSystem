using Microsoft.EntityFrameworkCore;
using PTS.Application.Abstractions.Persistence;
using PTS.Domain.Entities.Identities;

namespace PTS.Infrastructure.Persistence.Repositories;

public class UserRoleRepository : Repository<UserRole>, IUserRoleRepository
{
    public UserRoleRepository(AppDbContext db)
        : base(db) { }

    public Task<List<string>> GetRoleNamesAsync(Guid userId, CancellationToken ct) =>
        Db.Set<UserRole>().Where(assignment => assignment.UserId == userId)
            .Select(assignment => assignment.Role.NameEn)
            .ToListAsync(ct);
}
