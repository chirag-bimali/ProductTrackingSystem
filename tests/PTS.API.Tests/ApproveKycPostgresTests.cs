using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using PTS.Application.Features.Kyc.Commands.ApproveKyc;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Response;
using Unit = PTS.Application.Abstractions.Messaging.Unit;
using PTS.Domain.Entities;
using PTS.Domain.Entities.Identities;
using PTS.Domain.Entities.Kyc;
using PTS.Infrastructure.Persistence;
using Xunit;

namespace PTS.API.Tests;

public sealed class ApproveKycPostgresTests(ApprovalDatabase database) : IClassFixture<ApprovalDatabase>
{
    [PostgresFact]
    public async Task Only_a_granted_reviewer_in_the_assigned_municipality_can_approve()
    {
        var application = await database.NewPendingApplication();
        Assert.Equal(HttpStatusCode.Unauthorized, await database.Approve(null, application));
        Assert.Equal(HttpStatusCode.Forbidden, await database.Approve(database.SuperAdmin, application));
        Assert.Equal(HttpStatusCode.Forbidden, await database.Approve(database.OtherMunicipality, application));
        Assert.Equal(HttpStatusCode.Forbidden, await database.Approve(database.Reviewer, application with { ApplicationId = Guid.NewGuid() }));
        await database.AssertState(application.ApplicationId, KycApplicationStatus.PendingReview, 0);

        Assert.Equal(HttpStatusCode.NoContent, await database.Approve(database.Reviewer, application));
        await database.AssertState(application.ApplicationId, KycApplicationStatus.Approved, 1);
    }

    [PostgresFact]
    public async Task A_stale_version_cannot_change_a_pending_application()
    {
        var application = await database.NewPendingApplication();
        var stale = application with { ExpectedVersion = application.ExpectedVersion + 1 };
        Assert.Equal(HttpStatusCode.Conflict, await database.Approve(database.Reviewer, stale));
        await database.AssertState(application.ApplicationId, KycApplicationStatus.PendingReview, 0);
    }

    [PostgresFact]
    public async Task Writer_rechecks_municipality_if_assignment_changes_after_authorization()
    {
        var application = await database.NewPendingApplication();
        using var scope = database.CreateScope();
        var reader = scope.ServiceProvider.GetRequiredService<IKycReviewReader>();
        Assert.True(await reader.IsAssignedToApplicationAsync(database.Reviewer, application.ApplicationId, default));

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.KycCases.Where(c => c.PersonalKycApplicationId == application.ApplicationId)
            .ExecuteUpdateAsync(update => update.SetProperty(c => c.ReviewMunicipalityId, 2));

        var writer = scope.ServiceProvider.GetRequiredService<IKycReviewWriter>();
        var result = await writer.ApproveAsync(database.Reviewer, application, default);
        Assert.Equal("kyc.review_not_found", Assert.IsType<Result<Unit>.Err>(result).Error.Code);
        await database.AssertState(application.ApplicationId, KycApplicationStatus.PendingReview, 0);
    }

    [PostgresFact]
    public async Task Competing_requests_save_one_decision()
    {
        var application = await database.NewPendingApplication();
        var results = await Task.WhenAll(database.Approve(database.Reviewer, application),
            database.Approve(database.Reviewer, application));
        Assert.Contains(HttpStatusCode.NoContent, results);
        Assert.Contains(HttpStatusCode.Conflict, results);
        await database.AssertState(application.ApplicationId, KycApplicationStatus.Approved, 1);
    }
}

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ApprovalDatabase.ServerVariable)))
            Skip = $"Set {ApprovalDatabase.ServerVariable} to a PostgreSQL server that permits test database creation.";
    }
}

public class ApprovalDatabase : IAsyncLifetime
{
    protected virtual bool ServeBrowser => false;
    internal const string ServerVariable = "PTS_AUTH_TEST_POSTGRES";
    private readonly string signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    private WebApplicationFactory<Program>? host;
    private bool createdDatabase;
    private readonly string evidenceRoot = Path.Combine(Path.GetTempPath(),"pts-kyc-tests-" + Guid.NewGuid().ToString("N"));

    public Guid Reviewer { get; private set; }
    public Guid OtherMunicipality { get; private set; }
    public Guid SuperAdmin { get; private set; }

    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable(ServerVariable);
        if (string.IsNullOrWhiteSpace(server))
            return;

        // Never migrate or remove the database supplied by the caller.
        var connection = new NpgsqlConnectionStringBuilder(server)
        {
            Database = $"pts_auth_test_{Guid.NewGuid():N}", Pooling = false
        };
        host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("FileStorage:PrivateRoot",evidenceRoot);
            builder.UseSetting("FileStorage:Folders:Kyc","documents");
            builder.UseSetting("ConnectionStrings:DefaultConnection", connection.ConnectionString);
            builder.UseSetting("Jwt:SigningKey", signingKey);
            builder.UseSetting("Jwt:Issuer", "test-issuer");
            builder.UseSetting("Jwt:Audience", "test-audience");
        });
        if (ServeBrowser) host.UseKestrel(options => options.Listen(System.Net.IPAddress.Loopback,0));
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(connection.Database, db.Database.GetDbConnection().Database);
        await db.GetService<IRelationalDatabaseCreator>().CreateAsync();
        createdDatabase = true;
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            Assert.True(await db.Database.EnsureCreatedAsync());

        var local = await db.Roles.SingleAsync(r => r.NameEn == "LocalAdmin");
        var admin = await db.Roles.SingleAsync(r => r.NameEn == "SuperAdmin");
        var first = NewUser();
        var second = NewUser();
        var third = NewUser();
        Reviewer = first.Id;
        OtherMunicipality = second.Id;
        SuperAdmin = third.Id;
        db.AddRange(
            new Province(1, "Province", "Province"),
            new District(1, 1, "District", "District"),
            new Municipality(1, 1, 1, "First", "First"),
            new Municipality(2, 1, 1, "Second", "Second"),
            new Ward(1, 1, 1),
            new Ward(2, 2, 1),
            first,
            second,
            third,
            new UserRole(Reviewer, local.Id),
            new UserRole(OtherMunicipality, local.Id),
            new UserRole(SuperAdmin, admin.Id),
            new LocalAdmin { UserId = Reviewer, MunicipalityId = 1 },
            new LocalAdmin { UserId = OtherMunicipality, MunicipalityId = 2 },
            new LocalAdmin { UserId = SuperAdmin, MunicipalityId = 1 }
        );
        await db.SaveChangesAsync();
    }

    public IServiceScope CreateScope() => host!.Services.CreateScope();

    internal static async Task<HttpResponseMessage> UploadDocument(
        HttpClient client,
        string url,
        KycDocumentType slot
    )
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(slot.ToString()), "slot");
        form.Add(
            new ByteArrayContent(
                Convert.FromBase64String(
                    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2ZkAAAAASUVORK5CYII="
                )
            ),
            "file",
            "sample.png"
        );
        return await client.PostAsync(url, form);
    }

    public async Task<ApproveKycCommand> NewPendingApplication()
    {
        using var scope = host!.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var applicant = NewUser();
        var personal = new PersonalKycApplication(applicant.Id);
        personal.SubmitForReview(DateTime.UtcNow);
        var kycCase = new KycCase(personal.Id);
        var business = new BusinessKycApplication(BusinessKind.Retail);
        business.Submit(DateTime.UtcNow, false, false);
        kycCase.Attach(business);
        kycCase.RouteForReview(1, DateTime.UtcNow);
        db.AddRange(applicant, personal, kycCase);
        await db.SaveChangesAsync();
        return new(personal.Id, personal.Version);
    }

    public async Task<HttpStatusCode> Approve(Guid? user, ApproveKycCommand application)
    {
        using var client = Client(user);
        using var response = await client.PostAsJsonAsync($"/api/kycreview/personal/{application.ApplicationId}/approve", new { application.ExpectedVersion });
        return response.StatusCode;
    }

    public HttpClient Client(Guid? user)
    {
        var client = host!.CreateClient();
        if (user is Guid id)
        {
            // A role claim alone must not grant the permission.
            Claim[] claims = [new("sub", id.ToString()), new("email", "actor@example.test"), new("role", "LocalAdmin")];
            var token = new JwtSecurityToken("test-issuer", "test-audience", claims, expires: DateTime.UtcNow.AddMinutes(5),
                signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                    SecurityAlgorithms.HmacSha256));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        }
        return client;
    }

    public async Task AssertState(Guid applicationId, KycApplicationStatus status, int decisions)
    {
        using var scope = host!.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(status, await db.PersonalKycApplications.Where(p => p.Id == applicationId).Select(p => p.Status).SingleAsync());
        var history = await db.KycReviewHistory.Where(row => row.PersonalKycApplicationId == applicationId).ToListAsync();
        Assert.Equal(decisions, history.Count);
        Assert.All(history, row =>
        {
            Assert.Equal(Reviewer, row.ReviewedByUserId);
            Assert.Equal(1, row.ReviewMunicipalityId);
            Assert.Equal(KycReviewDecision.Approved, row.Decision);
        });
    }

    public async Task DisposeAsync()
    {
        if (host is null)
            return;
        try
        {
            if (createdDatabase)
            {
                using var scope = host.Services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureDeletedAsync();
            }
        }
        finally
        {
            await host.DisposeAsync();
            if (Directory.Exists(evidenceRoot)) Directory.Delete(evidenceRoot, recursive: true);
        }
    }

    public async Task<Guid> NewOwner(string roleName)
    {
        using var scope = CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var role = await db.Roles.SingleOrDefaultAsync(r => r.NameEn == roleName);
        if (role == null) db.Roles.Add(role = new Role(roleName, roleName));
        var owner = NewUser();
        db.AddRange(owner,new UserRole(owner.Id, role.Id));
        await db.SaveChangesAsync();
        return owner.Id;
    }

    public string TestPassword { get; } = Guid.NewGuid().ToString("N") + "Aa1";
    private string? passwordHash;
    public async Task<string> EmailAsync(Guid id)
    {
        using var scope = CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.Where(u => u.Id == id).Select(u => u.Email).SingleAsync();
    }

    private User NewUser()
    {
        var name = Guid.NewGuid().ToString("N");
        if (ServeBrowser)
            passwordHash ??= BCrypt.Net.BCrypt.HashPassword(TestPassword, 4);
        return new User(name, name, name[..16], $"{name}@example.test", passwordHash ?? "unused");
    }
}
