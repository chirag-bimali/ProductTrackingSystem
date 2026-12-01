using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using static PTS.API.Tests.Kyc.KycApiFixture;
using static PTS.API.Tests.Kyc.RetailKycRequests;

namespace PTS.API.Tests.Kyc;

public sealed class PersonalKycReviewTests : IAsyncLifetime
{
    private const string ReviewQueue = "/api/kyc/review/submissions";
    private readonly KycApiFixture _api = new();

    public Task InitializeAsync() => _api.InitializeAsync();

    public Task DisposeAsync() => _api.DisposeAsync();

    [Fact]
    public async Task Review_queue_pages_only_submissions_routed_to_the_reviewers_municipality()
    {
        using var applicant = _api.CreateClient();
        using var otherApplicant = _api.CreateClient();
        using var reviewer = _api.CreateClient();
        using var otherReviewer = _api.CreateClient();
        await _api.RegisterAndLoginAsync(applicant, 21);
        await _api.RegisterAndLoginAsync(otherApplicant, 22);
        var (firstWard, secondWard) = await GetWardsAsync(applicant);
        await _api.CreateLocalAdminAndLoginAsync(reviewer, 21, firstWard.MunicipalityId);
        await _api.CreateLocalAdminAndLoginAsync(otherReviewer, 22, secondWard.MunicipalityId);

        var first = await FileSubmissionAsync(applicant, secondWard, firstWard);
        var second = await FileSubmissionAsync(applicant, secondWard, firstWard);
        var elsewhere = await FileSubmissionAsync(otherApplicant, firstWard, secondWard);

        using var forbidden = await applicant.GetAsync(ReviewQueue);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var firstPage = await GetDataAsync(reviewer, $"{ReviewQueue}?pageSize=1");
        var secondPage = await GetDataAsync(reviewer, $"{ReviewQueue}?pageNumber=2&pageSize=1");
        Assert.Equal(2, firstPage.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, firstPage.GetProperty("totalPages").GetInt32());
        var firstItem = Assert.Single(firstPage.GetProperty("items").EnumerateArray());
        var secondItem = Assert.Single(secondPage.GetProperty("items").EnumerateArray());
        Assert.Equal(Reference(second), Reference(firstItem));
        Assert.Equal(Reference(first), Reference(secondItem));
        Assert.Equal("Pending", firstItem.GetProperty("personalKycStatus").GetString());
        Assert.Equal("Pending", firstItem.GetProperty("businessKycStatus").GetString());

        var otherQueue = await GetDataAsync(otherReviewer, ReviewQueue);
        Assert.Equal(1, otherQueue.GetProperty("totalCount").GetInt32());
        var otherItem = Assert.Single(otherQueue.GetProperty("items").EnumerateArray());
        Assert.Equal(Reference(elsewhere), Reference(otherItem));
    }

    [Fact]
    public async Task Local_Admin_can_inspect_the_submitted_version_only_in_the_assigned_municipality()
    {
        using var applicant = _api.CreateClient();
        using var reviewer = _api.CreateClient();
        using var otherReviewer = _api.CreateClient();
        await _api.RegisterAndLoginAsync(applicant, 21);
        var (personalWard, businessWard) = await GetWardsAsync(applicant);
        await _api.CreateLocalAdminAndLoginAsync(reviewer, 21, businessWard.MunicipalityId);
        await _api.CreateLocalAdminAndLoginAsync(otherReviewer, 22, personalWard.MunicipalityId);

        var receipt = await FileSubmissionAsync(applicant, personalWard, businessWard);
        var url = $"{ReviewQueue}/{Reference(receipt)}";
        var detail = await GetDataAsync(reviewer, url);
        Assert.Equal(Reference(receipt), Reference(detail));
        Assert.Equal(
            businessWard.MunicipalityId,
            detail.GetProperty("reviewMunicipalityId").GetInt32()
        );
        var personal = detail.GetProperty("personalKyc");
        Assert.Equal(
            receipt.GetProperty("personalKyc").GetProperty("applicationId").GetGuid(),
            personal.GetProperty("applicationId").GetGuid()
        );
        Assert.Equal("Pending", personal.GetProperty("status").GetString());
        Assert.Equal("Test Applicant", personal.GetProperty("legalNameEn").GetString());
        Assert.Equal("परीक्षण आवेदक", personal.GetProperty("legalNameNp").GetString());
        Assert.Equal("2057-01-01", personal.GetProperty("birthDateBs").GetString());
        Assert.Equal("2000-04-13", personal.GetProperty("birthDateAd").GetString());
        Assert.Equal("2081-01-01", personal.GetProperty("citizenshipIssueDateBs").GetString());
        Assert.Equal("2024-04-13", personal.GetProperty("citizenshipIssueDateAd").GetString());
        Assert.Equal(
            personalWard.DistrictId,
            personal.GetProperty("citizenshipIssuingDistrictId").GetInt32()
        );
        Assert.Equal(
            personalWard.WardId,
            personal.GetProperty("address").GetProperty("wardId").GetInt32()
        );

        var citizenship = personal.GetProperty("documents")[0];
        Assert.Equal("Citizenship", citizenship.GetProperty("category").GetString());
        Assert.Equal("00-001/A", citizenship.GetProperty("number").GetString());
        Assert.NotEqual(Guid.Empty, citizenship.GetProperty("documentId").GetGuid());
        Assert.Equal(
            new (int, string?)[] { (1, "Back"), (2, "Page"), (3, "Front") },
            citizenship
                .GetProperty("pages")
                .EnumerateArray()
                .Select(page =>
                    (
                        page.GetProperty("pageNumber").GetInt32(),
                        page.GetProperty("label").GetString()
                    )
                )
        );
        Assert.DoesNotContain(
            "storageKey",
            detail.GetRawText(),
            StringComparison.OrdinalIgnoreCase
        );
        Assert.DoesNotContain("path", detail.GetRawText(), StringComparison.OrdinalIgnoreCase);

        var business = detail.GetProperty("businessKyc");
        Assert.Equal("Pending", business.GetProperty("status").GetString());
        Assert.Equal("Retail", business.GetProperty("businessType").GetString());
        Assert.Equal("Test Retail Shop", business.GetProperty("businessNameEn").GetString());
        Assert.Equal(
            "000-reg/001",
            business.GetProperty("documents")[0].GetProperty("number").GetString()
        );

        using var outOfScope = await otherReviewer.GetAsync(url);
        Assert.Equal(HttpStatusCode.NotFound, outOfScope.StatusCode);
        using var applicantResponse = await applicant.GetAsync(url);
        Assert.Equal(HttpStatusCode.Forbidden, applicantResponse.StatusCode);
    }

    [Fact]
    public async Task Evidence_can_only_be_downloaded_by_the_owner_or_an_authorized_municipal_reviewer()
    {
        using var applicant = _api.CreateClient();
        using var otherApplicant = _api.CreateClient();
        using var reviewer = _api.CreateClient();
        using var otherReviewer = _api.CreateClient();
        using var anonymous = _api.CreateClient();
        await _api.RegisterAndLoginAsync(applicant, 21);
        var otherApplicantId = await _api.RegisterAndLoginAsync(otherApplicant, 22);
        var (personalWard, businessWard) = await GetWardsAsync(applicant);
        var reviewerId = await _api.CreateLocalAdminAndLoginAsync(
            reviewer,
            21,
            businessWard.MunicipalityId
        );
        await _api.CreateLocalAdminAndLoginAsync(otherReviewer, 22, personalWard.MunicipalityId);
        await _api.AssignMunicipalityAsync(otherApplicantId, businessWard.MunicipalityId);

        var receipt = await FileSubmissionAsync(applicant, personalWard, businessWard);
        var otherReceipt = await FileSubmissionAsync(otherApplicant, businessWard, personalWard);
        var reference = Reference(receipt);
        var citizenshipId = CitizenshipDocumentId(receipt);
        var reviewUrl = $"{ReviewQueue}/{reference}";
        var detail = await GetDataAsync(reviewer, reviewUrl);
        Assert.Equal(citizenshipId, CitizenshipDocumentId(detail));
        var downloadUrl = $"{Submissions}/{reference}/documents/{citizenshipId}/pages/2";

        foreach (var authorized in new[] { applicant, reviewer })
        {
            using var download = await authorized.GetAsync(downloadUrl);
            Assert.Equal(HttpStatusCode.OK, download.StatusCode);
            Assert.Equal("application/pdf", download.Content.Headers.ContentType?.MediaType);
            Assert.Equal(
                "attachment",
                download.Content.Headers.ContentDisposition?.DispositionType
            );
            Assert.True(download.Headers.CacheControl?.NoStore);
            Assert.Equal(
                "nosniff",
                Assert.Single(download.Headers.GetValues("X-Content-Type-Options"))
            );
            Assert.Equal(
                "%PDF-1.4\n%%EOF"u8.ToArray(),
                await download.Content.ReadAsByteArrayAsync()
            );
        }

        using var deniedReceipt = await otherApplicant.GetAsync($"{Submissions}/{reference}");
        Assert.Equal(HttpStatusCode.NotFound, deniedReceipt.StatusCode);
        using var deniedReview = await otherApplicant.GetAsync(reviewUrl);
        Assert.Equal(HttpStatusCode.Forbidden, deniedReview.StatusCode);
        using var deniedQueue = await otherApplicant.GetAsync(ReviewQueue);
        Assert.Equal(HttpStatusCode.Forbidden, deniedQueue.StatusCode);

        using var otherApplicantDownload = await otherApplicant.GetAsync(downloadUrl);
        Assert.Equal(HttpStatusCode.NotFound, otherApplicantDownload.StatusCode);
        using var otherReviewerDownload = await otherReviewer.GetAsync(downloadUrl);
        Assert.Equal(HttpStatusCode.NotFound, otherReviewerDownload.StatusCode);
        using var anonymousDownload = await anonymous.GetAsync(downloadUrl);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousDownload.StatusCode);
        using var mismatchedDocument = await applicant.GetAsync(
            $"{Submissions}/{reference}/documents/{CitizenshipDocumentId(otherReceipt)}/pages/2"
        );
        Assert.Equal(HttpStatusCode.NotFound, mismatchedDocument.StatusCode);

        await _api.RemoveMunicipalityAssignmentAsync(reviewerId);
        using var unassignedQueue = await reviewer.GetAsync(ReviewQueue);
        Assert.Equal(HttpStatusCode.Forbidden, unassignedQueue.StatusCode);
        using var unassignedDetail = await reviewer.GetAsync(reviewUrl);
        Assert.Equal(HttpStatusCode.NotFound, unassignedDetail.StatusCode);
        using var unassignedDownload = await reviewer.GetAsync(downloadUrl);
        Assert.Equal(HttpStatusCode.NotFound, unassignedDownload.StatusCode);
    }

    [Fact]
    public async Task Approval_of_the_submitted_Personal_KYC_version_is_visible_to_the_applicant()
    {
        using var applicant = _api.CreateClient();
        using var reviewer = _api.CreateClient();
        using var otherReviewer = _api.CreateClient();
        await _api.RegisterAndLoginAsync(applicant, 21);
        var (personalWard, businessWard) = await GetWardsAsync(applicant);
        var reviewerId = await _api.CreateLocalAdminAndLoginAsync(
            reviewer,
            21,
            businessWard.MunicipalityId
        );
        await _api.CreateLocalAdminAndLoginAsync(otherReviewer, 22, personalWard.MunicipalityId);
        var filed = await FileSubmissionAsync(applicant, personalWard, businessWard);
        var decisionUrl = PersonalDecisionUrl(filed);

        using var outOfScope = await DecideAsync(otherReviewer, decisionUrl, "Approved");
        Assert.Equal(HttpStatusCode.NotFound, outOfScope.StatusCode);
        using var lacksPermission = await DecideAsync(applicant, decisionUrl, "Approved");
        Assert.Equal(HttpStatusCode.Forbidden, lacksPermission.StatusCode);

        var startedAt = DateTimeOffset.UtcNow;
        using var decision = await DecideAsync(reviewer, decisionUrl, "Approved");
        Assert.Equal(HttpStatusCode.NoContent, decision.StatusCode);

        var receipt = await GetDataAsync(applicant, $"{Submissions}/{Reference(filed)}");
        Assert.Equal(
            "Approved",
            receipt.GetProperty("personalKyc").GetProperty("status").GetString()
        );
        var business = receipt.GetProperty("businessKyc");
        Assert.Equal("Pending", business.GetProperty("status").GetString());
        Assert.False(business.GetProperty("waitingForPersonalKycApproval").GetBoolean());

        var detail = await GetDataAsync(reviewer, $"{ReviewQueue}/{Reference(filed)}");
        var personal = detail.GetProperty("personalKyc");
        Assert.Equal("Approved", personal.GetProperty("status").GetString());
        Assert.Equal(reviewerId, personal.GetProperty("reviewedById").GetGuid());
        Assert.InRange(
            personal.GetProperty("decidedAt").GetDateTimeOffset(),
            startedAt,
            DateTimeOffset.UtcNow
        );

        var queue = await GetDataAsync(reviewer, ReviewQueue);
        var item = Assert.Single(queue.GetProperty("items").EnumerateArray());
        Assert.Equal("Approved", item.GetProperty("personalKycStatus").GetString());
        Assert.Equal("Pending", item.GetProperty("businessKycStatus").GetString());
    }

    [Fact]
    public async Task Personal_KYC_rejection_requires_a_reason_and_keeps_Business_KYC_waiting()
    {
        using var applicant = _api.CreateClient();
        using var reviewer = _api.CreateClient();
        await _api.RegisterAndLoginAsync(applicant, 21);
        var (personalWard, businessWard) = await GetWardsAsync(applicant);
        await _api.CreateLocalAdminAndLoginAsync(reviewer, 21, businessWard.MunicipalityId);
        var filed = await FileSubmissionAsync(applicant, personalWard, businessWard);
        var decisionUrl = PersonalDecisionUrl(filed);

        foreach (
            var invalidReason in new[] { null, "  \t ", new string('x', 1001), "Invalid\0text" }
        )
        {
            using var invalid = await DecideAsync(reviewer, decisionUrl, "Rejected", invalidReason);
            var error = await AssertErrorAsync(
                invalid,
                HttpStatusCode.BadRequest,
                "Validation.Failed"
            );
            Assert.Contains(
                error.GetProperty("details").EnumerateObject(),
                property =>
                    property.Name.Equals("rejectionReason", StringComparison.OrdinalIgnoreCase)
            );
        }

        const string reason = "The submitted citizenship back page is not legible.";
        using var rejection = await DecideAsync(reviewer, decisionUrl, "Rejected", $"  {reason}  ");
        Assert.Equal(HttpStatusCode.NoContent, rejection.StatusCode);

        var receipt = await GetDataAsync(applicant, $"{Submissions}/{Reference(filed)}");
        var personal = receipt.GetProperty("personalKyc");
        Assert.Equal("Rejected", personal.GetProperty("status").GetString());
        Assert.Equal(reason, personal.GetProperty("rejectionReason").GetString());
        var business = receipt.GetProperty("businessKyc");
        Assert.Equal("Pending", business.GetProperty("status").GetString());
        Assert.True(business.GetProperty("waitingForPersonalKycApproval").GetBoolean());
    }

    [Fact]
    public async Task A_Local_Admin_cannot_decide_their_own_Personal_KYC_version()
    {
        using var applicant = _api.CreateClient();
        using var reviewer = _api.CreateClient();
        await _api.RegisterAndLoginAsync(applicant, 21);
        var (personalWard, businessWard) = await GetWardsAsync(applicant);
        await _api.CreateLocalAdminAndLoginAsync(reviewer, 21, businessWard.MunicipalityId);
        var filed = await FileSubmissionAsync(reviewer, personalWard, businessWard);
        await GetDataAsync(reviewer, $"{ReviewQueue}/{Reference(filed)}");

        using var selfReview = await DecideAsync(reviewer, PersonalDecisionUrl(filed), "Approved");
        await AssertErrorAsync(selfReview, HttpStatusCode.Forbidden, "kyc.self_review");
        var receipt = await GetDataAsync(reviewer, $"{Submissions}/{Reference(filed)}");
        Assert.Equal(
            "Pending",
            receipt.GetProperty("personalKyc").GetProperty("status").GetString()
        );
    }

    [Fact]
    public async Task Only_one_competing_decision_can_commit_for_the_current_Personal_KYC_version()
    {
        using var applicant = _api.CreateClient();
        using var otherApplicant = _api.CreateClient();
        using var approvingReviewer = _api.CreateClient();
        using var rejectingReviewer = _api.CreateClient();
        await _api.RegisterAndLoginAsync(applicant, 21);
        await _api.RegisterAndLoginAsync(otherApplicant, 22);
        var (personalWard, businessWard) = await GetWardsAsync(applicant);
        var approvingId = await _api.CreateLocalAdminAndLoginAsync(
            approvingReviewer,
            21,
            businessWard.MunicipalityId
        );
        var rejectingId = await _api.CreateLocalAdminAndLoginAsync(
            rejectingReviewer,
            22,
            businessWard.MunicipalityId
        );
        var filed = await FileSubmissionAsync(applicant, personalWard, businessWard);
        var otherFiling = await FileSubmissionAsync(otherApplicant, personalWard, businessWard);

        foreach (
            var wrongVersionId in new[]
            {
                ApplicationId(otherFiling, "personalKyc"),
                ApplicationId(filed, "businessKyc"),
            }
        )
        {
            using var stale = await DecideAsync(
                approvingReviewer,
                PersonalDecisionUrl(filed, wrongVersionId),
                "Approved"
            );
            await AssertErrorAsync(
                stale,
                HttpStatusCode.Conflict,
                "kyc.personal_decision_conflict"
            );
        }

        var url = PersonalDecisionUrl(filed);
        const string reason =
            "The citizenship number on the document is different from the filing.";
        var responses = await Task.WhenAll(
            DecideAsync(approvingReviewer, url, "Approved"),
            DecideAsync(rejectingReviewer, url, "Rejected", reason)
        );
        using var approval = responses[0];
        using var rejection = responses[1];
        var winner = Assert.Single(
            responses,
            response => response.StatusCode == HttpStatusCode.NoContent
        );
        var loser = Assert.Single(
            responses,
            response => response.StatusCode == HttpStatusCode.Conflict
        );
        await AssertErrorAsync(loser, HttpStatusCode.Conflict, "kyc.personal_decision_conflict");

        var expectedStatus = winner == approval ? "Approved" : "Rejected";
        var receipt = await GetDataAsync(applicant, $"{Submissions}/{Reference(filed)}");
        var personal = receipt.GetProperty("personalKyc");
        Assert.Equal(expectedStatus, personal.GetProperty("status").GetString());
        Assert.Equal(
            winner == rejection ? reason : null,
            personal.GetProperty("rejectionReason").GetString()
        );

        var detailUrl = $"{ReviewQueue}/{Reference(filed)}";
        var detail = await GetDataAsync(approvingReviewer, detailUrl);
        Assert.Equal(
            winner == approval ? approvingId : rejectingId,
            detail.GetProperty("personalKyc").GetProperty("reviewedById").GetGuid()
        );
        using var repeatedDecision = await DecideAsync(approvingReviewer, url, "Approved");
        await AssertErrorAsync(
            repeatedDecision,
            HttpStatusCode.Conflict,
            "kyc.personal_decision_conflict"
        );
        Assert.True(
            JsonElement.DeepEquals(detail, await GetDataAsync(approvingReviewer, detailUrl))
        );
    }

    private static string PersonalDecisionUrl(JsonElement submission, Guid? applicationId = null) =>
        $"{ReviewQueue}/{Reference(submission)}/personal/{applicationId ?? ApplicationId(submission, "personalKyc")}/decision";

    private static Guid ApplicationId(JsonElement submission, string application) =>
        submission.GetProperty(application).GetProperty("applicationId").GetGuid();

    private static Task<HttpResponseMessage> DecideAsync(
        HttpClient reviewer,
        string url,
        string decision,
        string? rejectionReason = null
    ) => reviewer.PostAsJsonAsync(url, new { decision, rejectionReason });

    private static Guid CitizenshipDocumentId(JsonElement submission) =>
        submission
            .GetProperty("personalKyc")
            .GetProperty("documents")[0]
            .GetProperty("documentId")
            .GetGuid();

    private static Guid Reference(JsonElement submission) =>
        submission.GetProperty("submissionReference").GetGuid();

    private static async Task<JsonElement> FileSubmissionAsync(
        HttpClient client,
        WardSelection personalWard,
        WardSelection businessWard
    )
    {
        using var response = await FileAsync(client, ValidFields(personalWard, businessWard));
        return await ReadDataAsync(response, HttpStatusCode.Created);
    }
}
