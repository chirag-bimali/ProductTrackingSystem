using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PTS.Domain.Entities;
using PTS.Domain.Entities.Identities;
using PTS.Domain.Entities.Kyc;
using PTS.Infrastructure.Persistence;
using Xunit;

namespace PTS.API.Tests;

public sealed class OnboardingIntegrityTests(ApprovalDatabase database)
    : IClassFixture<ApprovalDatabase>
{
    private sealed record Case(Guid User, Guid Id, Guid Personal, Guid Business);

    private async Task<Case> CreateReadyDraft(string citizenship)
    {
        var owner = await database.NewOwner("Farmer");
        using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var p = new PersonalKycApplication(
            owner,
            "Maya",
            new DateOnly(1990, 1, 1),
            citizenship,
            1,
            1
        );
        var b = new BusinessKycApplication(BusinessKind.Farm);
        b.Edit("Practice farm", 1, 1, null, null, null, "Ginger");
        var c = new KycCase(p.Id);
        c.Attach(b);
        db.AddRange(p, c);
        foreach (
            var slot in new[]
            {
                KycDocumentType.CitizenshipFront,
                KycDocumentType.CitizenshipBack,
                KycDocumentType.PersonalPhoto,
                KycDocumentType.LandOwnership,
            }
        )
            db.Add(
                new KycDocument(
                    p.Id,
                    slot,
                    "test/" + slot,
                    slot > KycDocumentType.PersonalPhoto ? b.Id : null
                )
            );
        await db.SaveChangesAsync();
        return new Case(owner, c.Id, p.Id, b.Id);
    }

    private static async Task<JsonElement> Data(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return JsonDocument
            .Parse(await response.Content.ReadAsStringAsync())
            .RootElement.GetProperty("data")
            .Clone();
    }

    private static async Task<uint> Version(HttpClient reviewer, Case c) =>
        (await Data(await reviewer.GetAsync($"/api/kycreview/applicants/{c.User}")))
            .GetProperty("version")
            .GetUInt32();

    private static async Task<HttpStatusCode> Decide(
        HttpClient reviewer,
        Case c,
        bool business,
        bool approve,
        uint expectedVersion
    ) =>
        (
            await reviewer.PostAsJsonAsync(
                $"/api/kycreview/{(business ? "business" : "personal")}/{(business ? c.Business : c.Personal)}/{(approve ? "approve" : "reject")}",
                new { expectedVersion, reason = "Correct evidence" }
            )
        ).StatusCode;

    [PostgresFact]
    public async Task Queue_sorts_by_current_section_ready_time_and_removes_settled_cases()
    {
        var older = await CreateReadyDraft(Guid.NewGuid().ToString());
        var newer = await CreateReadyDraft(Guid.NewGuid().ToString());
        using var first = database.Client(older.User);
        using var second = database.Client(newer.User);
        using var admin = database.Client(database.Reviewer);
        (
            await first.PostAsync($"/api/kyc/cases/{older.Id}/submit", null)
        ).EnsureSuccessStatusCode();
        (
            await second.PostAsync($"/api/kyc/cases/{newer.Id}/submit", null)
        ).EnsureSuccessStatusCode();
        async Task<Guid[]> Order()
        {
            var queue = await Data(await admin.GetAsync("/api/kycreview/queue"));
            return queue
                .EnumerateArray()
                .Select(row => row.GetProperty("userId").GetGuid())
                .Where(id => id == older.User || id == newer.User)
                .ToArray();
        }
        Assert.Equal(new[] { older.User, newer.User }, await Order());
        var oldVersion = await Version(admin, older);
        Assert.Equal(HttpStatusCode.NoContent, await Decide(admin, older, false, true, oldVersion));
        Assert.Equal(new[] { newer.User, older.User }, await Order());
        Assert.Equal(HttpStatusCode.Conflict, await Decide(admin, older, true, true, oldVersion));
        Assert.Equal(
            HttpStatusCode.NoContent,
            await Decide(admin, older, true, true, await Version(admin, older))
        );
        Assert.Equal(new[] { newer.User }, await Order());
    }

    [PostgresFact]
    public async Task Invalid_first_upload_creates_no_case_and_removing_one_file_keeps_other_slots()
    {
        using var owner = database.Client(await database.NewOwner("BusinessAccount"));
        using var other = database.Client(await database.NewOwner("BusinessAccount"));
        async Task<HttpResponseMessage> Upload(string path, string slot, byte[] bytes)
        {
            using var body = new MultipartFormDataContent();
            body.Add(new StringContent(slot), "slot");
            body.Add(new ByteArrayContent(bytes), "file", "image.png");
            return await owner.PostAsync(path, body);
        }
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Upload("/api/kyc/drafts/documents", "PersonalPhoto", [0])).StatusCode
        );
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync("/api/kyc/me")).StatusCode);
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2ZkAAAAASUVORK5CYII="
        );
        var front = await Data(await Upload("/api/kyc/drafts/documents", "CitizenshipFront", png));
        var path = "/api/kyc/cases/" + front.GetProperty("caseId").GetGuid() + "/documents";
        var back = await Data(await Upload(path, "CitizenshipBack", png));
        var id = back.GetProperty("document").GetProperty("documentId").GetGuid();
        Assert.False((await other.GetAsync("/api/kyc/documents/" + id)).IsSuccessStatusCode);
        Assert.False((await other.DeleteAsync(path + "/" + id)).IsSuccessStatusCode);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await owner.DeleteAsync(path + "/" + id)).StatusCode
        );
        var retained = (await Data(await owner.GetAsync("/api/kyc/me"))).GetProperty("documents");
        Assert.Equal(
            "CitizenshipFront",
            Assert.Single(retained.EnumerateArray()).GetProperty("slot").GetString()
        );
    }

    [PostgresFact]
    public async Task Role_upgrade_and_direct_onboarding_access_respect_release_scope()
    {
        using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var seeder = new PTS.Infrastructure.Persistence.Seedings.Seeders.RoleSeeder(db);
        var assignmentsBefore = await db.Set<PTS.Domain.Entities.Identities.UserRole>()
            .CountAsync();
        await seeder.SeedAsync();
        await seeder.SeedAsync();
        foreach (var name in new[] { "Farmer", "BusinessAccount", "FactoryAdmin", "Collector" })
            Assert.Equal(1, await db.Roles.CountAsync(r => r.NameEn == name));
        Assert.Equal(
            assignmentsBefore,
            await db.Set<PTS.Domain.Entities.Identities.UserRole>().CountAsync()
        );
        foreach (var role in new[] { "FactoryAdmin", "Wholesaler", "Retailer", "Customer" })
        {
            using var client = database.Client(await database.NewOwner(role));
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await client.GetAsync("/api/kyc/me")).StatusCode
            );
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await client.GetAsync("/api/kyc/business")).StatusCode
            );
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await client.PostAsJsonAsync("/api/kyc/drafts", new { })).StatusCode
            );
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await client.PostAsync($"/api/kyc/cases/{Guid.NewGuid()}/submit", null)).StatusCode
            );
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await client.GetAsync("/api/kycreview/queue")).StatusCode
            );
        }
        using var reviewer = database.Client(database.Reviewer);
        Assert.Equal(HttpStatusCode.Forbidden, (await reviewer.GetAsync("/api/kyc/me")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await reviewer.PostAsJsonAsync("/api/kyc/drafts", new { })).StatusCode
        );
    }

    [PostgresFact]
    public async Task An_applicant_with_a_local_admin_assignment_cannot_review_or_read_review_files()
    {
        var c = await CreateReadyDraft(Guid.NewGuid().ToString());
        using var owner = database.Client(c.User);
        var uri = $"/api/kyc/cases/{c.Id}";
        var file = await Data(
            await ApprovalDatabase.UploadDocument(
                owner,
                uri + "/documents",
                KycDocumentType.CitizenshipFront
            )
        );
        var document = file.GetProperty("document").GetProperty("documentId").GetGuid();
        var link = $"/api/kyc/documents/{document}";
        (await owner.PostAsync(uri + "/submit", null)).EnsureSuccessStatusCode();

        var reviewerId = await database.NewOwner("LocalAdmin");
        using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(new LocalAdmin { UserId = reviewerId, MunicipalityId = 1 });
        await db.SaveChangesAsync();
        using var reviewer = database.Client(reviewerId);
        var version = await Version(reviewer, c);
        Assert.Equal(HttpStatusCode.OK, (await reviewer.GetAsync(link)).StatusCode);

        var collector = await db.Roles.SingleAsync(r => r.NameEn == "Collector");
        db.Add(new UserRole(reviewerId, collector.Id));
        await db.SaveChangesAsync();

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await reviewer.GetAsync("/api/kycreview/queue")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await reviewer.GetAsync($"/api/kycreview/applicants/{c.User}")).StatusCode
        );
        Assert.Equal(HttpStatusCode.Forbidden, await Decide(reviewer, c, false, true, version));
        Assert.Equal(HttpStatusCode.NotFound, (await reviewer.GetAsync(link)).StatusCode);
    }

    [PostgresFact]
    public async Task Concurrent_first_saves_and_discard_preserve_one_personal_draft()
    {
        using var owner = database.Client(await database.NewOwner("BusinessAccount"));
        Task<HttpResponseMessage> Save() =>
            owner.PostAsJsonAsync(
                "/api/kyc/drafts",
                new { legalName = "Original", business = new { name = "First shop" } }
            );
        var replies = await Task.WhenAll(Save(), Save());
        var saved = await Data(replies[0]);
        var repeated = await Data(replies[1]);
        Assert.Equal(
            saved.GetProperty("caseId").GetGuid(),
            repeated.GetProperty("caseId").GetGuid()
        );
        var uri = "/api/kyc/cases/" + saved.GetProperty("caseId").GetGuid();
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await owner.DeleteAsync(uri + "/draft")).StatusCode
        );
        var kept = await Data(await owner.GetAsync("/api/kyc/me"));
        Assert.Equal("Original", kept.GetProperty("legalName").GetString());
        Assert.Equal(JsonValueKind.Null, kept.GetProperty("business").ValueKind);
        var recreated = await Data(await Save());
        Assert.Equal(
            saved.GetProperty("personalKycApplicationId").GetGuid(),
            recreated.GetProperty("personalKycApplicationId").GetGuid()
        );
        Assert.NotEqual(
            saved.GetProperty("businessKycApplicationId").GetGuid(),
            recreated.GetProperty("businessKycApplicationId").GetGuid()
        );
    }

    [PostgresFact]
    public async Task Concurrent_submissions_reserve_one_number_and_recheck_after_rejection()
    {
        var number = Guid.NewGuid().ToString();
        var cases = new[] { await CreateReadyDraft(number), await CreateReadyDraft(number) };
        using var first = database.Client(cases[0].User);
        using var second = database.Client(cases[1].User);
        using var admin = database.Client(database.Reviewer);
        var clients = new[] { first, second };
        Task<HttpResponseMessage> Submit(int i) =>
            clients[i].PostAsync($"/api/kyc/cases/{cases[i].Id}/submit", null);
        var replies = await Task.WhenAll(Submit(0), Submit(1));
        var winner = Array.FindIndex(replies, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.InRange(winner, 0, 1);
        Assert.Equal(HttpStatusCode.Conflict, replies[1 - winner].StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Submit(winner)).StatusCode);
        Assert.Equal(
            HttpStatusCode.NoContent,
            await Decide(admin, cases[winner], false, false, await Version(admin, cases[winner]))
        );
        Assert.Equal(HttpStatusCode.NoContent, (await Submit(1 - winner)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Submit(winner)).StatusCode);
    }

    [PostgresFact]
    public async Task Transferred_personal_rejection_and_business_approval_cannot_both_win()
    {
        var c = await CreateReadyDraft(Guid.NewGuid().ToString());
        using var owner = database.Client(c.User);
        using var a = database.Client(database.Reviewer);
        using var b = database.Client(database.OtherMunicipality);
        var uri = $"/api/kyc/cases/{c.Id}";
        (await owner.PostAsync(uri + "/submit", null)).EnsureSuccessStatusCode();
        Assert.Equal(
            HttpStatusCode.NoContent,
            await Decide(a, c, false, true, await Version(a, c))
        );
        Assert.Equal(
            HttpStatusCode.NoContent,
            await Decide(a, c, true, false, await Version(a, c))
        );
        (
            await owner.PatchAsJsonAsync(
                uri + "/draft",
                new { business = new { municipalityId = 2, wardId = 2 } }
            )
        ).EnsureSuccessStatusCode();
        (await owner.PostAsync(uri + "/submit", null)).EnsureSuccessStatusCode();
        var version = await Version(b, c);
        var blank = await b.PostAsJsonAsync(
            $"/api/kycreview/personal/{c.Personal}/reject",
            new { expectedVersion = version, reason = " " }
        );
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        var decisions = await Task.WhenAll(
            Decide(b, c, false, false, version),
            Decide(b, c, true, true, version)
        );
        Assert.Contains(HttpStatusCode.NoContent, decisions);
        Assert.Contains(HttpStatusCode.Conflict, decisions);
        using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(
            3,
            await db.KycReviewHistory.CountAsync(h => h.PersonalKycApplicationId == c.Personal)
        );
        Assert.Equal(
            decisions[1] == HttpStatusCode.NoContent,
            await db.ApprovedBusinesses.AnyAsync(x => x.ApplicationId == c.Business)
        );
    }

    [PostgresFact]
    public async Task Retrying_a_legacy_factory_review_does_not_grant_business_account_access()
    {
        using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // This case was submitted before Factory Admin stopped being an owner sign-up.
        var user = await database.NewOwner("FactoryAdmin");
        var personal = new PersonalKycApplication(user);
        var business = new BusinessKycApplication(BusinessKind.Factory);
        business.Edit("Maya", 1, 1, null, user.ToString(), "REG", "Manufacturing");
        var legacy = new KycCase(personal.Id);
        legacy.Attach(business);
        var now = DateTime.UtcNow;
        personal.SubmitForReview(now);
        business.Submit(now, false, false);
        legacy.RouteForReview(1, now);
        var c = new Case(user, legacy.Id, personal.Id, business.Id);
        var location = new Location(1, 1);
        var factory = new Factory(
            "Maya",
            "माया",
            c.User.ToString(),
            DateTime.UtcNow,
            "maya@example.test",
            "9800000000",
            location.Id,
            c.User
        );
        db.AddRange(personal, legacy, location, factory);
        await db.SaveChangesAsync();
        using var owner = database.Client(c.User);
        using var admin = database.Client(database.Reviewer);
        Assert.Equal(
            HttpStatusCode.NoContent,
            await Decide(admin, c, false, true, await Version(admin, c))
        );
        var version = await Version(admin, c);
        // This fixture owns a disposable database used only by this test class.
        await db.Database.ExecuteSqlRawAsync(
            """ALTER TABLE "ApprovedBusinesses" ADD CONSTRAINT fail_test_insert CHECK (false) NOT VALID"""
        );
        try
        {
            Assert.Equal(
                HttpStatusCode.InternalServerError,
                await Decide(admin, c, true, true, version)
            );
            Assert.False(await db.ApprovedBusinesses.AnyAsync(x => x.ApplicationId == c.Business));
            Assert.Equal(
                1,
                await db.KycReviewHistory.CountAsync(h => h.PersonalKycApplicationId == c.Personal)
            );
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync(
                """ALTER TABLE "ApprovedBusinesses" DROP CONSTRAINT fail_test_insert"""
            );
        }
        Assert.Equal(HttpStatusCode.NoContent, await Decide(admin, c, true, true, version));
        Assert.Equal(HttpStatusCode.Conflict, await Decide(admin, c, true, true, version));
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await owner.GetAsync("/api/kyc/business")).StatusCode
        );
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/kyc/me")).StatusCode);
        Assert.Equal(
            factory.Id,
            (await db.ApprovedBusinesses.SingleAsync(b => b.OwnerId == user)).FactoryId
        );

        // A later assignment must not turn a past factory approval into a Business Account result.
        var account = await db.Roles.SingleAsync(r => r.NameEn == "BusinessAccount");
        db.Add(new UserRole(user, account.Id));
        await db.SaveChangesAsync();
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await owner.GetAsync("/api/kyc/business")).StatusCode
        );
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync("/api/kyc/me")).StatusCode);
    }
}
