using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using PTS.Domain.Entities.Kyc;
using Xunit;
using static PTS.API.Tests.ApprovalDatabase;

namespace PTS.API.Tests;

public sealed class OwnerOnboardingTests(ApprovalDatabase database)
    : IClassFixture<ApprovalDatabase>
{
    private static async Task<JsonElement> Read(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode} {body}");
        return JsonDocument.Parse(body).RootElement.GetProperty("data").Clone();
    }

    private static async Task<Guid> Upload(HttpClient client, string url, KycDocumentType slot) =>
        (await Read(await UploadDocument(client, url, slot)))
            .GetProperty("document")
            .GetProperty("documentId")
            .GetGuid();

    [PostgresFact]
    public async Task Collectors_can_submit_personal_evidence_only()
    {
        using var collector = database.Client(await database.NewOwner("Collector"));
        var draft = await Read(
            await collector.PostAsJsonAsync(
                "/api/kyc/drafts",
                new
                {
                    legalName = "Sita",
                    dateOfBirth = "1991-08-10",
                    citizenshipNumber = "001-234",
                    residentialMunicipalityId = 2,
                    residentialWardId = 2,
                }
            )
        );
        var uri = "/api/kyc/cases/" + draft.GetProperty("caseId").GetGuid();
        var documents = uri + "/documents";
        foreach (var slot in new[] { KycDocumentType.PanCertificate, KycDocumentType.LandLease })
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await UploadDocument(collector, documents, slot)).StatusCode
            );

        var front = await Upload(collector, documents, KycDocumentType.CitizenshipFront);
        Assert.Equal(
            HttpStatusCode.OK,
            (await collector.GetAsync($"/api/kyc/documents/{front}")).StatusCode
        );
        await Upload(collector, documents, KycDocumentType.CitizenshipBack);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await collector.PostAsync(uri + "/submit", null)).StatusCode
        );
        await Upload(collector, documents, KycDocumentType.PersonalPhoto);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await collector.PostAsync(uri + "/submit", null)).StatusCode
        );
        var current = await Read(await collector.GetAsync("/api/kyc/me"));
        Assert.Equal("PendingReview", current.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, current.GetProperty("business").ValueKind);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await collector.GetAsync("/api/kyc/business")).StatusCode
        );
    }

    [PostgresFact]
    public async Task Owners_can_draft_but_only_a_farm_is_complete_without_a_business_unit()
    {
        foreach (var role in new[] { "Farmer", "BusinessAccount" })
        {
            var userId = await database.NewOwner(role);
            using var owner = database.Client(userId);
            using var first = database.Client(database.Reviewer);
            using var next = database.Client(database.OtherMunicipality);
            var front = await Upload(
                owner,
                "/api/kyc/drafts/documents",
                KycDocumentType.CitizenshipFront
            );
            var draft = await Read(await owner.GetAsync("/api/kyc/me"));
            var uri = "/api/kyc/cases/" + draft.GetProperty("caseId").GetGuid();
            var personal = draft.GetProperty("personalKycApplicationId").GetGuid();
            var business = draft.GetProperty("business").GetProperty("id").GetGuid();
            async Task<JsonElement> Review(HttpClient admin) =>
                await Read(await admin.GetAsync($"/api/kycreview/applicants/{userId}"));
            async Task Decide(HttpClient admin, string section, string action, uint version)
            {
                var id = section == "personal" ? personal : business;
                var response = await admin.PostAsJsonAsync(
                    $"/api/kycreview/{section}/{id}/{action}",
                    new { expectedVersion = version, reason = "Evidence needs correction" }
                );
                Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            }
            var save = await owner.PatchAsJsonAsync(
                uri + "/draft",
                new
                {
                    legalName = "माया",
                    dateOfBirth = "1990-03-02",
                    citizenshipNumber = userId.ToString(),
                    residentialMunicipalityId = 2,
                    residentialWardId = 2,
                    business = new
                    {
                        name = "Maya",
                        municipalityId = 1,
                        wardId = 1,
                        panNumber = role == "Farmer" ? null : "PAN" + userId,
                        registrationNumber = role == "Farmer" ? null : "REG",
                        classification = role == "Farmer" ? "Food" : null,
                    },
                }
            );
            await Read(save);
            Assert.Equal(
                HttpStatusCode.BadRequest,
                (await owner.PostAsync(uri + "/submit", null)).StatusCode
            );
            foreach (
                var slot in new[] { KycDocumentType.CitizenshipBack, KycDocumentType.PersonalPhoto }
            )
                await Upload(owner, uri + "/documents", slot);
            if (role == "Farmer")
            {
                Assert.Equal(
                    HttpStatusCode.BadRequest,
                    (await owner.PostAsync(uri + "/submit", null)).StatusCode
                );
                var prior = await Upload(owner, uri + "/documents", KycDocumentType.LandOwnership);
                using var bad = new MultipartFormDataContent();
                bad.Add(new StringContent("LandLease"), "slot");
                bad.Add(new ByteArrayContent([1, 2, 3]), "file", "broken.png");
                Assert.Equal(
                    HttpStatusCode.BadRequest,
                    (await owner.PostAsync(uri + "/documents", bad)).StatusCode
                );
                var afterFailure = await Read(await owner.GetAsync("/api/kyc/me"));
                Assert.Contains(
                    afterFailure.GetProperty("documents").EnumerateArray(),
                    d =>
                        d.GetProperty("documentId").GetGuid() == prior
                        && d.GetProperty("slot").GetString() == "LandOwnership"
                );
                Assert.True(
                    (await owner.GetAsync($"/api/kyc/documents/{prior}")).IsSuccessStatusCode
                );
                Assert.Equal(
                    prior,
                    await Upload(owner, uri + "/documents", KycDocumentType.LandLease)
                );
            }
            else
            {
                await Upload(owner, uri + "/documents", KycDocumentType.PanCertificate);
                await Upload(owner, uri + "/documents", KycDocumentType.RegistrationCertificate);
                var incomplete = await owner.PostAsync(uri + "/submit", null);
                Assert.Equal(HttpStatusCode.BadRequest, incomplete.StatusCode);
                Assert.Contains("Business.Unit", await incomplete.Content.ReadAsStringAsync());
                continue;
            }
            Assert.Equal(
                HttpStatusCode.NoContent,
                (await owner.PostAsync(uri + "/submit", null)).StatusCode
            );
            var queue = await Read(await first.GetAsync("/api/kycreview/queue"));
            Assert.Contains(
                queue.EnumerateArray(),
                row =>
                    row.GetProperty("userId").GetGuid() == userId
                    && row.GetProperty("applicationKind").GetString() == "Personal"
            );
            var version = (await Review(first)).GetProperty("version").GetUInt32();
            await Decide(first, "personal", "reject", version);
            Assert.Equal(
                HttpStatusCode.Conflict,
                (
                    await owner.PatchAsJsonAsync(
                        uri + "/draft",
                        new { business = new { name = "Locked" } }
                    )
                ).StatusCode
            );
            await Read(await owner.PatchAsJsonAsync(uri + "/draft", new { legalName = "Revised" }));
            Assert.Equal(
                HttpStatusCode.NoContent,
                (await owner.PostAsync(uri + "/submit", null)).StatusCode
            );
            await Decide(
                first,
                "personal",
                "approve",
                (await Review(first)).GetProperty("version").GetUInt32()
            );
            Assert.Equal(
                HttpStatusCode.Forbidden,
                (await owner.GetAsync("/api/kyc/business")).StatusCode
            );
            await Decide(
                first,
                "business",
                "reject",
                (await Review(first)).GetProperty("version").GetUInt32()
            );
            await Read(
                await owner.PatchAsJsonAsync(
                    uri + "/draft",
                    new { business = new { municipalityId = 2, wardId = 2 } }
                )
            );
            Assert.Equal(
                HttpStatusCode.NoContent,
                (await owner.PostAsync(uri + "/submit", null)).StatusCode
            );
            Assert.False((await first.GetAsync($"/api/kyc/documents/{front}")).IsSuccessStatusCode);
            Assert.True((await next.GetAsync($"/api/kyc/documents/{front}")).IsSuccessStatusCode);
            var transferred = await Review(next);
            Assert.Equal(3, transferred.GetProperty("history").GetArrayLength());
            await Decide(
                next,
                "personal",
                "reject",
                transferred.GetProperty("version").GetUInt32()
            );
            var locked = await Read(await owner.GetAsync("/api/kyc/me"));
            Assert.Equal(
                "WaitingForPersonalApproval",
                locked.GetProperty("business").GetProperty("status").GetString()
            );
            Assert.Equal(
                HttpStatusCode.NoContent,
                (await owner.PostAsync(uri + "/submit", null)).StatusCode
            );
            await Decide(
                next,
                "personal",
                "approve",
                (await Review(next)).GetProperty("version").GetUInt32()
            );
            await Decide(
                next,
                "business",
                "approve",
                (await Review(next)).GetProperty("version").GetUInt32()
            );
            Assert.Equal(
                "Maya",
                (await Read(await owner.GetAsync("/api/kyc/business")))
                    .GetProperty("name")
                    .GetString()
            );
            Assert.Equal(
                HttpStatusCode.Conflict,
                (await owner.PostAsJsonAsync("/api/kyc/drafts", new { })).StatusCode
            );
        }
    }
}
