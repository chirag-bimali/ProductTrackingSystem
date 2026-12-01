using System.Net;
using System.Net.Http.Json;
using Npgsql;
using Xunit;
using static PTS.API.Tests.Kyc.KycApiFixture;
using static PTS.API.Tests.Kyc.RetailKycRequests;

namespace PTS.API.Tests.Kyc;

public sealed class PersonalKycReviewMigrationTests
{
    [Fact]
    public async Task Upgrading_an_existing_installation_authorizes_its_Local_Admin_in_production()
    {
        const string queue = "/api/kyc/review/submissions";
        var existing = new KycApiFixture();
        try
        {
            await existing.InitializeBeforePersonalReviewAsync();
            using var setup = existing.CreateClient();
            await existing.RegisterAndLoginAsync(setup, 21);
            var (personalWard, businessWard) = await GetWardsAsync(setup);
            using var setupReviewer = existing.CreateClient();
            await existing.CreateLocalAdminAndLoginAsync(
                setupReviewer,
                21,
                businessWard.MunicipalityId
            );

            // The development host used for account setup seeds current permissions, unlike an existing installation.
            await existing.RemoveKycReviewPermissionAsync();
            await using (var before = existing.CreateHost(existing.StorageRoot, "Production"))
            {
                using var reviewer = before.CreateClient();
                await LoginLocalAdminAsync(reviewer, 21);
                using var denied = await reviewer.GetAsync(queue);
                Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
            }

            await existing.MigrateAsync();

            await using var after = existing.CreateHost(existing.StorageRoot, "Production");
            using var applicant = after.CreateClient();
            using var authorizedReviewer = after.CreateClient();
            await LoginAsync(applicant, 21);
            await LoginLocalAdminAsync(authorizedReviewer, 21);
            using var filing = await FileAsync(applicant, ValidFields(personalWard, businessWard));
            var receipt = await ReadDataAsync(filing, HttpStatusCode.Created);
            var visible = await GetDataAsync(authorizedReviewer, queue);
            var item = Assert.Single(visible.GetProperty("items").EnumerateArray());
            var reference = receipt.GetProperty("submissionReference").GetGuid();
            Assert.Equal(reference, item.GetProperty("submissionReference").GetGuid());
            var version = receipt.GetProperty("personalKyc").GetProperty("applicationId").GetGuid();
            using var decision = await authorizedReviewer.PostAsJsonAsync(
                $"{queue}/{reference}/personal/{version}/decision",
                new { decision = "Approved" }
            );
            Assert.Equal(HttpStatusCode.NoContent, decision.StatusCode);

            var downgrade = await Assert.ThrowsAsync<PostgresException>(() =>
                existing.MigrateAsync("AddRetailKyc")
            );
            Assert.Contains("after decisions have been recorded", downgrade.MessageText);
            var detail = await GetDataAsync(authorizedReviewer, $"{queue}/{reference}");
            Assert.Equal(
                "Approved",
                detail.GetProperty("personalKyc").GetProperty("status").GetString()
            );
        }
        finally
        {
            await existing.DisposeAsync();
        }
    }
}
