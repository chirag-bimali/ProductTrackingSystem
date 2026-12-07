using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Response;
using PTS.Application.Features.Authentication.Commands.Login;
using PTS.Application.Features.Kyc.Commands.SaveKycDraft;
using PTS.Application.Features.Kyc.Queries.GetMyKyc;
using Xunit;

namespace PTS.API.Tests;

public sealed class KycDraftIdentityTests
{
    private const string OwnerId = "9ab63698-28e8-4450-bafb-a4df663c62a0";
    private const string Email = "collector@example.test";

    [Theory]
    [InlineData(null, null, null, HttpStatusCode.Unauthorized)] // No token
    [InlineData(null, Email, "Collector", HttpStatusCode.Unauthorized)]
    [InlineData("not-a-guid", Email, "Collector", HttpStatusCode.Unauthorized)]
    [InlineData(OwnerId, null, "Collector", HttpStatusCode.Unauthorized)]
    [InlineData(OwnerId, " ", "Collector", HttpStatusCode.Unauthorized)]
    [InlineData(OwnerId, Email, "Farmer", HttpStatusCode.Forbidden)]
    [InlineData(OwnerId, Email, "Collector", HttpStatusCode.OK)]
    public async Task SaveDraft_checks_identity_before_saving(
        string? subject, string? email, string? role, HttpStatusCode expected)
    {
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var repository = new RecordingRepository();
        using var factory = CreateFactory(key, repository);
        using var client = factory.CreateClient();
        if (role is not null)
        {
            var claims = new List<Claim> { new("role", role) };
            if (subject is not null)
                claims.Add(new Claim("sub", subject));
            if (email is not null)
                claims.Add(new Claim("email", email));

            var token = new JwtSecurityToken(
                issuer: "test-issuer",
                audience: "test-audience",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(5),
                signingCredentials: new SigningCredentials(
                    new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(key)),
                    SecurityAlgorithms.HmacSha256)
            );
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        }

        using var response = await client.PostAsJsonAsync("/api/kyc/drafts", new SaveKycDraftCommand());

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.OK)
            Assert.Equal(Guid.Parse(OwnerId), repository.OwnerId);
        else
            Assert.Null(repository.OwnerId);
    }

    [Fact]
    public async Task Anonymous_login_reaches_command_validation()
    {
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        using var factory = CreateFactory(key, new RecordingRepository());
        using var client = factory.CreateClient();
        var command = new LoginCommand(null, null, "test-password");

        using var response = await client.PostAsJsonAsync("/api/auth/login", command);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Validation.Failed", await response.Content.ReadAsStringAsync());
    }

    private static WebApplicationFactory<Program> CreateFactory(string key, RecordingRepository repository) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=unused");
            builder.UseSetting("Jwt:SigningKey", key);
            builder.UseSetting("Jwt:Issuer", "test-issuer");
            builder.UseSetting("Jwt:Audience", "test-audience");
            builder.ConfigureServices(services => services.AddSingleton<IKycDraftRepository>(repository));
        });

    private sealed class RecordingRepository : IKycDraftRepository
    {
        public Task<string?> GetOwnedDocumentKeyAsync(Guid ownerId, Guid documentId, CancellationToken ct) =>
            throw new InvalidOperationException("Saving a draft must not open a document.");

        public Guid? OwnerId { get; private set; }

        public Task<MyKycDraft?> GetCollectorDraftAsync(Guid ownerId, CancellationToken ct) =>
            throw new InvalidOperationException("The first-save endpoint must not read a draft.");

        public Task<Result<SavedKycDraft>> UpdateCollectorDraftAsync(
            Guid ownerId, Guid caseId, SaveKycDraftCommand draft, CancellationToken ct) =>
            throw new InvalidOperationException("The first-save endpoint must not update an existing case.");

        public Task<Result<SavedKycDraft>> CreateCollectorDraftAsync(
            Guid ownerId, SaveKycDraftCommand draft, CancellationToken ct)
        {
            OwnerId = ownerId;
            return Task.FromResult<Result<SavedKycDraft>>(new SavedKycDraft(Guid.NewGuid(), Guid.NewGuid()));
        }
    }
}
