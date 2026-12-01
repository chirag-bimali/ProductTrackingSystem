using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PTS.Application.Common.Security;
using PTS.Domain.Entities.Identities;
using PTS.Domain.Entities.Kyc;
using PTS.Infrastructure.Persistence;
using PTS.Infrastructure.Persistence.Seedings.Seeders;
using Xunit;

namespace PTS.API.Tests.Kyc;

public sealed class KycApiFixture : IAsyncLifetime
{
    private const string Password = "SyntheticApplicant123!";
    private readonly string _database = $"pts_kyc_{Guid.NewGuid():N}";
    private string? _serverConnection;
    private string _testConnection = null!;
    private DirectoryInfo? _workspace;
    private WebApplicationFactory<Program>? _factory;
    private bool _createdDatabase;

    public string StorageRoot => Path.Combine(_workspace!.FullName, "evidence");

    public Task InitializeAsync() => InitializeDatabaseAsync(targetMigration: null);

    public Task InitializeLegacyAsync() => InitializeDatabaseAsync("PreKycBaseline");

    public Task InitializeBeforePersonalReviewAsync() => InitializeDatabaseAsync("AddRetailKyc");

    public async Task UpgradeLegacyAsync()
    {
        // Simulate an installation whose schema was created before this repository tracked migrations.
        await ExecuteAsync(
            _testConnection,
            """DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" LIKE '%_PreKycBaseline';"""
        );
        await MigrateAsync();
    }

    public async Task MigrateAsync(string? targetMigration = null)
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync(targetMigration);
    }

    private async Task InitializeDatabaseAsync(string? targetMigration)
    {
        var connectionString = Environment.GetEnvironmentVariable("PTS_TEST_POSTGRES");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Set PTS_TEST_POSTGRES to a PostgreSQL connection string with permission to create disposable databases."
            );

        var options = new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false };
        _serverConnection = options.ConnectionString;
        await ExecuteAsync(_serverConnection, $"CREATE DATABASE \"{_database}\"");
        _createdDatabase = true;

        options.Database = _database;
        _testConnection = options.ConnectionString;
        _workspace = Directory.CreateTempSubdirectory("pts-kyc-");

        await using (var db = CreateDbContext())
            await db.Database.MigrateAsync(targetMigration);

        _factory = CreateHost(StorageRoot);
    }

    public WebApplicationFactory<Program> CreateHost(
        string storageRoot,
        string environment = "Development"
    )
    {
        var signingKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseUrls("http://127.0.0.1:0");
            builder.UseSetting("ConnectionStrings:DefaultConnection", _testConnection);
            builder.UseSetting("Jwt:SigningKey", signingKey);
            builder.UseSetting("Jwt:Issuer", "PTS.Tests");
            builder.UseSetting("Jwt:Audience", "PTS.Tests");
            builder.UseSetting("KycStorage:RootPath", storageRoot);
            builder.UseSetting("Logging:LogLevel:Default", "Warning");
        });
        factory.UseKestrel();
        factory.ClientOptions.AllowAutoRedirect = false;
        return factory;
    }

    public HttpClient CreateClient() => _factory!.CreateClient();

    public async Task<Guid> CreateOwnedRetailProfileAsync(
        Guid ownerId,
        string nameEn,
        string nameNp,
        int wardId
    )
    {
        await using var db = CreateDbContext();
        var profile = new BusinessProfile(ownerId, BusinessType.Retail, nameEn, nameNp, wardId);
        db.BusinessProfiles.Add(profile);
        await db.SaveChangesAsync();
        return profile.Id;
    }

    public async Task AssignMunicipalityAsync(Guid userId, int municipalityId)
    {
        await using var db = CreateDbContext();
        db.LocalAdmins.Add(new LocalAdmin { UserId = userId, MunicipalityId = municipalityId });
        await db.SaveChangesAsync();
    }

    public async Task RemoveMunicipalityAssignmentAsync(Guid userId)
    {
        await using var db = CreateDbContext();
        await db.LocalAdmins.Where(admin => admin.UserId == userId).ExecuteDeleteAsync();
    }

    public async Task RemoveKycReviewPermissionAsync()
    {
        await using var db = CreateDbContext();
        await db.Set<Permission>()
            .Where(permission => permission.Name == Permissions.Kyc.Review)
            .ExecuteDeleteAsync();
    }

    public Task SetDatabaseWriteFailureAsync(bool enabled) =>
        ExecuteAsync(
            _testConnection,
            enabled
                ? """
                CREATE FUNCTION reject_test_page() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF NEW."Length" = 91 THEN
                        RAISE EXCEPTION 'Injected KYC write failure' USING ERRCODE = '23514';
                    END IF;
                    RETURN NEW;
                END;
                $$;
                CREATE CONSTRAINT TRIGGER reject_test_page AFTER INSERT ON "KycDocumentPages"
                    DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION reject_test_page();
                """
                : """
                DROP TRIGGER reject_test_page ON "KycDocumentPages";
                DROP FUNCTION reject_test_page();
                """
        );

    private AppDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(_testConnection).Options);

    public async Task<Guid> RegisterAndLoginAsync(HttpClient client, int accountNumber)
    {
        using var registration = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                NameEn = $"Applicant {accountNumber}",
                NameNp = "परीक्षण आवेदक",
                Contact = $"980{accountNumber:D7}",
                Email = ApplicantEmail(accountNumber),
                Password,
                Role = "Farmer",
            }
        );
        var user = await ReadDataAsync(registration, HttpStatusCode.OK);
        await LoginAsync(client, accountNumber);
        return user.GetProperty("userId").GetGuid();
    }

    public static Task LoginAsync(HttpClient client, int accountNumber) =>
        LoginAsync(client, ApplicantEmail(accountNumber), Password);

    public static Task LoginLocalAdminAsync(HttpClient client, int accountNumber) =>
        LoginAsync(client, ReviewerEmail(accountNumber), Password);

    public async Task<Guid> CreateLocalAdminAndLoginAsync(
        HttpClient client,
        int accountNumber,
        int municipalityId
    )
    {
        using var superAdmin = CreateClient();
        var seededAdmin = UserSeeder.Users.Single(user => user.Email == "admin@admin.com");
        await LoginAsync(superAdmin, seededAdmin.Email, seededAdmin.PasswordHash);
        using var creation = await superAdmin.PostAsJsonAsync(
            "/api/user/localadmin",
            new
            {
                FirstName = $"Reviewer {accountNumber}",
                LastName = "परीक्षण समीक्षक",
                Contact = $"981{accountNumber:D7}",
                Email = ReviewerEmail(accountNumber),
                Password,
                MunicipalityId = municipalityId,
            }
        );
        var userId = (await ReadDataAsync(creation, HttpStatusCode.OK)).GetGuid();
        await LoginLocalAdminAsync(client, accountNumber);
        return userId;
    }

    private static async Task LoginAsync(HttpClient client, string email, string password)
    {
        using var login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password }
        );
        var session = await ReadDataAsync(login, HttpStatusCode.OK);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            session.GetProperty("token").GetString()
        );
    }

    private static string ApplicantEmail(int accountNumber) =>
        $"applicant{accountNumber}@example.test";

    private static string ReviewerEmail(int accountNumber) =>
        $"reviewer{accountNumber}@example.test";

    public static async Task<JsonElement> ReadDataAsync(
        HttpResponseMessage response,
        HttpStatusCode expected
    )
    {
        Assert.Equal(expected, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("success").GetBoolean());
        return json.RootElement.GetProperty("data").Clone();
    }

    public async Task DisposeAsync()
    {
        if (_factory is not null)
            await _factory.DisposeAsync();

        if (_workspace is not null)
            _workspace.Delete(recursive: true);

        if (_createdDatabase)
            await ExecuteAsync(_serverConnection!, $"DROP DATABASE \"{_database}\"");
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
