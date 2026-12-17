using Microsoft.EntityFrameworkCore;
using PTS.Domain.Entities.Identities;

namespace PTS.Infrastructure.Persistence.Seedings.Seeders;

public class RoleSeeder(AppDbContext _db) : ISeeder
{
    public int Order => 0;
    public static readonly (string NameEn, string NameNp)[] Roles =
    [
        ("SuperAdmin", "सुपर एडमिन"),
        ("BusinessAccount", "व्यावसायिक खाता"),
        ("FactoryAdmin", "फ्याक्ट्री एडमिन"),
        ("Farmer", "किसान"),
        ("LocalAdmin", "स्थानीय एडमिन"),
        ("Collector", "संग्रहकर्ता"),
    ];

    public void Seed()
    {
        AddMissing(_db.Roles.Select(r => r.NameEn).ToHashSet());
        _db.SaveChanges();
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        AddMissing(await _db.Roles.Select(r => r.NameEn).ToHashSetAsync(ct));
        await _db.SaveChangesAsync(ct);
    }

    private void AddMissing(HashSet<string> existingNameEns)
    {
        foreach (var (nameEn, nameNp) in Roles)
        {
            if (!existingNameEns.Contains(nameEn))
                _db.Roles.Add(new Role(nameEn, nameNp));
        }
    }
}
