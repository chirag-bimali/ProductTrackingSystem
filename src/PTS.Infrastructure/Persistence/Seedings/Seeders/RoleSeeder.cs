using Microsoft.EntityFrameworkCore;
using PTS.Application.Common.Abstractions.Security;
using PTS.Domain.Entities.Identities;

namespace PTS.Infrastructure.Persistence.Seedings.Seeders;

public class RoleSeeder(AppDbContext _db) : ISeeder
{
    public int Order => 0;
    public static readonly (string NameEn, string NameNp)[] Roles =
    [
        ("SuperAdmin", "सुपर एडमिन"),
        ("FactoryAdmin", "फ्याक्ट्री एडमिन"),
        ("Farmer", "किसान"),
        ("LocalAdmin", "स्थानीय एडमिन"),
        ("Retailer", "खुद्रा विक्रेता"),
        ("Wholesaler", "थोक विक्रेता"),
        ("Collector", "संग्रहकर्ता"),
    ];

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var seedRoleNameEns = Roles.Select(r => r.NameEn).ToList();

        var existingNameEns = await _db
            .Roles.Where(r => seedRoleNameEns.Contains(r.NameEn))
            .Select(r => r.NameEn)
            .ToListAsync(ct);

        foreach (var (nameEn, nameNp) in Roles)
        {
            if (!existingNameEns.Contains(nameEn))
                _db.Roles.Add(new Role(nameEn, nameNp));
        }

        await _db.SaveChangesAsync(ct);
    }
}
