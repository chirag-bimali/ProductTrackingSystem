using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PTS.Domain.Entities.Identities;
using PTS.Domain.Entities.Kyc;
using PTS.Infrastructure.Persistence;
using Xunit;

namespace PTS.API.Tests;

public sealed class KycRegistrationTests(ApprovalDatabase database)
    : IClassFixture<ApprovalDatabase>
{
    private Task<HttpResponseMessage> Register(
        HttpClient client,
        string role,
        string email,
        string contact
    ) =>
        client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                nameEn = "Sita",
                nameNp = "सीता",
                email,
                contact,
                password = database.TestPassword,
                role,
            }
        );

    private async Task SignIn(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password = database.TestPassword }
        );
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new(
            "Bearer",
            body.GetProperty("data").GetProperty("token").GetString()
        );
    }

    private static async Task<JsonElement> ValidationErrors(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("error").GetProperty("details");
    }

    [PostgresFact]
    public async Task Applicants_can_register_and_sign_in_without_choosing_a_unit_type()
    {
        foreach (
            var (role, contact, kind) in new[]
            {
                ("BusinessAccount", "9800000001", "BusinessAccount"),
                ("Farmer", "9800000002", "Farm"),
                ("Collector", "9800000003", (string?)null),
            }
        )
        {
            using var client = database.Client(null);
            var email = $"{role}@example.test";
            var response = await Register(client, role, email, contact);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            await SignIn(client, email);
            Assert.Equal(
                HttpStatusCode.OK,
                (await client.GetAsync("/api/kyc/locations")).StatusCode
            );
            Assert.Equal(
                HttpStatusCode.NotFound,
                (await client.GetAsync("/api/kyc/me")).StatusCode
            );
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await client.GetAsync("/api/kycreview/queue")).StatusCode
            );
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await client.GetAsync("/api/kyc/business")).StatusCode
            );

            (
                await client.PostAsJsonAsync("/api/kyc/drafts", new { legalName = "Sita" })
            ).EnsureSuccessStatusCode();
            var draft = await client.GetFromJsonAsync<JsonElement>("/api/kyc/me");
            var business = draft.GetProperty("data").GetProperty("business");
            if (kind is null)
                Assert.Equal(JsonValueKind.Null, business.ValueKind);
            else
                Assert.Equal(kind, business.GetProperty("kind").GetString());
        }
    }

    [PostgresFact]
    public async Task Public_registration_refuses_legacy_owner_and_staff_roles()
    {
        using var client = database.Client(null);
        foreach (
            var role in new[]
            {
                "FactoryAdmin",
                "Retailer",
                "Wholesaler",
                "LocalAdmin",
                "SuperAdmin",
                "SystemAdmin",
            }
        )
        {
            var response = await Register(client, role, "legacy@example.test", "9800000004");
            Assert.True((await ValidationErrors(response)).TryGetProperty("Role", out _));
        }
    }

    [PostgresFact]
    public async Task A_collector_can_apply_for_personal_kyc_but_not_a_business()
    {
        using var collector = database.Client(await database.NewOwner("Collector"));
        var business = new { business = new { name = "Not a collector field" } };
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await collector.PostAsJsonAsync("/api/kyc/drafts", business)).StatusCode
        );
        var saved = await collector.PostAsJsonAsync("/api/kyc/drafts", new { legalName = "Sita" });
        saved.EnsureSuccessStatusCode();
        var draft = (await saved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal(JsonValueKind.Null, draft.GetProperty("businessKycApplicationId").ValueKind);
        var uri = "/api/kyc/cases/" + draft.GetProperty("caseId").GetGuid();
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await collector.PatchAsJsonAsync(uri + "/draft", business)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await collector.DeleteAsync(uri + "/draft")).StatusCode
        );
        var edit = await collector.PatchAsJsonAsync(
            uri + "/draft",
            new
            {
                dateOfBirth = "1991-08-10",
                citizenshipNumber = "001-234",
                residentialMunicipalityId = 2,
                residentialWardId = 2,
            }
        );
        edit.EnsureSuccessStatusCode();
        var current = await collector.GetFromJsonAsync<JsonElement>("/api/kyc/me");
        Assert.Equal(
            draft.GetProperty("caseId").GetGuid(),
            current.GetProperty("data").GetProperty("caseId").GetGuid()
        );
        Assert.Equal(
            JsonValueKind.Null,
            current.GetProperty("data").GetProperty("business").ValueKind
        );
    }

    [PostgresFact]
    public async Task Only_one_current_applicant_assignment_can_set_the_path()
    {
        using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var staff = await database.NewOwner("FactoryAdmin");
        using var client = database.Client(staff);
        var account = await db.Roles.SingleAsync(r => r.NameEn == "BusinessAccount");
        var collector = await db.Roles.SingleAsync(r => r.NameEn == "Collector");
        var conflicting = new UserRole(staff, collector.Id);
        db.AddRange(new UserRole(staff, account.Id), conflicting);
        await db.SaveChangesAsync();

        Task<HttpResponseMessage> Save() =>
            client.PostAsJsonAsync(
                "/api/kyc/drafts",
                new { business = new { name = "Maya", kind = "Factory" } }
            );
        Assert.Equal(HttpStatusCode.Forbidden, (await Save()).StatusCode);

        db.Remove(conflicting);
        await db.SaveChangesAsync();
        (await Save()).EnsureSuccessStatusCode();
        var draft = await client.GetFromJsonAsync<JsonElement>("/api/kyc/me");
        var business = draft.GetProperty("data").GetProperty("business");
        Assert.Equal("BusinessAccount", business.GetProperty("kind").GetString());
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.GetAsync("/api/kycreview/queue")).StatusCode
        );

        db.Add(new UserRole(staff, collector.Id));
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/kyc/me")).StatusCode);
    }

    [PostgresFact]
    public async Task Switching_to_collector_does_not_expose_a_business_draft_through_an_old_token()
    {
        using var client = database.Client(null);
        const string email = "changed@example.test";
        var registration = await Register(client, "BusinessAccount", email, "9800000005");
        var userId = (await registration.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data")
            .GetProperty("userId")
            .GetGuid();
        await SignIn(client, email);
        var saved = await client.PostAsJsonAsync(
            "/api/kyc/drafts",
            new { business = new { name = "Original owner" } }
        );
        var caseId = (await saved.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data")
            .GetProperty("caseId")
            .GetGuid();
        var uri = $"/api/kyc/cases/{caseId}";
        var upload = await ApprovalDatabase.UploadDocument(
            client,
            uri + "/documents",
            KycDocumentType.PanCertificate
        );
        upload.EnsureSuccessStatusCode();
        var document = (await upload.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("data")
            .GetProperty("document")
            .GetProperty("documentId")
            .GetGuid();
        var link = $"/api/kyc/documents/{document}";
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(link)).StatusCode);

        using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var collector = await db.Roles.SingleAsync(r => r.NameEn == "Collector");
        db.Remove(await db.Set<UserRole>().SingleAsync(r => r.UserId == userId));
        var assignment = new UserRole(userId, collector.Id);
        db.Add(assignment);
        await db.SaveChangesAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/kyc/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(link)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.DeleteAsync(uri + "/documents/" + document)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PostAsync(uri + "/submit", null)).StatusCode
        );

        db.Remove(assignment);
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/kyc/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(link)).StatusCode);
    }

    [PostgresFact]
    public async Task Competing_signups_report_the_taken_email_or_contact_to_the_losing_request()
    {
        using var client = database.Client(null);
        foreach (var field in new[] { "Email", "Contact" })
        {
            var email = $"race-{field}@example.test";
            var contact = field == "Email" ? "9800000008" : "9800000009";
            var responses = await Task.WhenAll(
                Register(client, "BusinessAccount", email, contact),
                Register(
                    client,
                    "Collector",
                    field == "Email" ? email.ToUpperInvariant() : "other@example.test",
                    field == "Contact" ? contact : "9800000010"
                )
            );
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
            var rejected = Assert.Single(responses, r => r.StatusCode != HttpStatusCode.OK);
            Assert.True((await ValidationErrors(rejected)).TryGetProperty(field, out _));
        }
    }

    [PostgresFact]
    public async Task Registration_checks_legacy_email_case_and_contact_padding()
    {
        using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(new User("Anil", "अनिल", " 9800000011 ", "Anil@Example.Test", "unused"));
        await db.SaveChangesAsync();

        using var client = database.Client(null);
        var response = await Register(client, "BusinessAccount", "anil@example.test", "9800000011");
        var errors = await ValidationErrors(response);
        Assert.True(errors.TryGetProperty("Email", out _));
        Assert.True(errors.TryGetProperty("Contact", out _));
    }

    [PostgresFact]
    public async Task Reassignment_cannot_adopt_a_legacy_personal_draft_after_business_discard()
    {
        var userId = await database.NewOwner("Wholesaler");
        using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // Discard used to leave a personal application without its original business or case.
        db.Add(new PersonalKycApplication(userId, "Previous application"));
        await db.SaveChangesAsync();
        var account = await db.Roles.SingleAsync(r => r.NameEn == "BusinessAccount");
        db.Remove(await db.Set<UserRole>().SingleAsync(r => r.UserId == userId));
        db.Add(new UserRole(userId, account.Id));
        await db.SaveChangesAsync();

        using var client = database.Client(userId);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/kyc/me")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await client.PostAsJsonAsync("/api/kyc/drafts", new { })).StatusCode
        );
        var upload = await ApprovalDatabase.UploadDocument(
            client,
            "/api/kyc/drafts/documents",
            KycDocumentType.CitizenshipFront
        );
        Assert.Equal(HttpStatusCode.Forbidden, upload.StatusCode);
    }

    [PostgresFact]
    public async Task A_former_owner_must_register_fresh_without_reusing_a_login_or_draft()
    {
        using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var role = new Role("Retailer", "खुद्रा विक्रेता");
        var former = new User(
            "Maya",
            "माया",
            "9800000006",
            "former@example.test",
            BCrypt.Net.BCrypt.HashPassword(database.TestPassword, 4)
        );
        former.AssignRole(role);
        var personal = new PersonalKycApplication(former.Id, "Maya");
        var draft = new KycCase(personal.Id);
        draft.Attach(new BusinessKycApplication(BusinessKind.Retail));
        db.AddRange(role, former, personal, draft);
        await db.SaveChangesAsync();
        // Reapply reference data as the EF update command would on an existing database.
        if (db.Database.GetMigrations().Any())
            db.Database.Migrate();
        else
            db.Database.EnsureCreated();

        using var legacy = database.Client(null);
        await SignIn(legacy, former.Email);
        Assert.Equal(HttpStatusCode.Forbidden, (await legacy.GetAsync("/api/kyc/me")).StatusCode);
        using var fresh = database.Client(null);
        const string email = "fresh@example.test";
        const string contact = "9800000007";
        var duplicateEmail = await Register(
            fresh,
            "BusinessAccount",
            former.Email.ToUpperInvariant(),
            contact
        );
        var emailErrors = await ValidationErrors(duplicateEmail);
        Assert.Equal(
            "यो इमेल पहिले नै दर्ता भइसकेको छ।",
            emailErrors.GetProperty("Email")[0].GetString()
        );
        var duplicateContact = await Register(fresh, "BusinessAccount", email, former.Contact);
        var details = await ValidationErrors(duplicateContact);
        Assert.Equal(
            "यो सम्पर्क नम्बर पहिले नै दर्ता भइसकेको छ।",
            details.GetProperty("Contact")[0].GetString()
        );

        (await Register(fresh, "BusinessAccount", email, contact)).EnsureSuccessStatusCode();
        await SignIn(fresh, email);
        Assert.Equal(HttpStatusCode.NotFound, (await fresh.GetAsync("/api/kyc/me")).StatusCode);
        var update = await fresh.PatchAsJsonAsync(
            $"/api/kyc/cases/{draft.Id}/draft",
            new { legalName = "Reused" }
        );
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
    }
}
