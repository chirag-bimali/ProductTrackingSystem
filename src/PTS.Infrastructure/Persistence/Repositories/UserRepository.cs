using Microsoft.EntityFrameworkCore;
using Npgsql;
using PTS.Application.Abstractions.Persistence;
using PTS.Domain.Entities.Identities;

namespace PTS.Infrastructure.Persistence.Repositories;

public class UserRepository : Repository<User>, IUserRepository
{
    public UserRepository(AppDbContext db)
        : base(db) { }

    public async Task<RegistrationConflict?> RegisterAsync(User user, CancellationToken ct)
    {
        Db.Users.Add(user);
        try
        {
            await Db.SaveChangesAsync(ct);
            return null;
        }
        // Another registration can commit after the availability checks.
        catch (DbUpdateException ex)
            when (ex.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "IX_Users_Email" or "IX_Users_Contact",
                    } conflict
            )
        {
            return conflict.ConstraintName == "IX_Users_Email"
                ? RegistrationConflict.Email
                : RegistrationConflict.Contact;
        }
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        Db.Users.AnyAsync(u => u.Email == email.Trim().ToLowerInvariant(), ct);

    public Task<bool> ContactExistsAsync(string contact, CancellationToken ct = default) =>
        Db.Users.AnyAsync(u => u.Contact == contact.Trim(), ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        return Db
            .Users.Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == email.Trim().ToLowerInvariant(), ct);
    }

    public Task<User?> GetByContactAsync(string contact, CancellationToken ct = default)
    {
        return Db
            .Users.Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Contact == contact.Trim(), ct);
    }
}
