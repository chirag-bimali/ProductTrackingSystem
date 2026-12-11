using PTS.Domain.Entities;
using PTS.Domain.Entities.Identities;

namespace PTS.Application.Abstractions.Persistence;

public interface IUserRoleRepository : IRepository<UserRole>
{
    Task<List<string>> GetRoleNamesAsync(Guid userId, CancellationToken ct);
}
