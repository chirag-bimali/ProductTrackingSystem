using System.Net;
using System.Text.Json;
using Xunit;
using static PTS.API.Tests.Kyc.KycApiFixture;

namespace PTS.API.Tests.Kyc;

public sealed class RetailKycTests(KycApiFixture api) : IClassFixture<KycApiFixture>
{
    private const string Submissions = "/api/kyc/submissions";

    [Fact]
    public async Task Applicant_can_submit_Retail_and_personal_KYC_and_retrieve_both_pending_statuses()
    {
        using var client = api.CreateClient();
        await api.RegisterAndLoginAsync(client, 1);
        var (personalWard, businessWard) = await GetWardsAsync(client);

        var fields = ValidFields(personalWard, businessWard);
        using var form = CreateForm(fields, ValidEvidence());
        using var response = await client.PostAsync(Submissions, form);
        var filing = await ReadDataAsync(response, HttpStatusCode.Created);
        var reference = filing.GetProperty("submissionReference").GetGuid();
        Assert.NotEqual(Guid.Empty, reference);
        Assert.NotEqual(Guid.Empty, filing.GetProperty("businessProfileId").GetGuid());
        Assert.Equal(
            businessWard.MunicipalityId,
            filing.GetProperty("reviewMunicipalityId").GetInt32()
        );

        var personal = filing.GetProperty("personalKyc");
        var business = filing.GetProperty("businessKyc");
        Assert.NotEqual(Guid.Empty, personal.GetProperty("applicationId").GetGuid());
        Assert.NotEqual(Guid.Empty, business.GetProperty("applicationId").GetGuid());
        Assert.NotEqual(
            personal.GetProperty("applicationId").GetGuid(),
            business.GetProperty("applicationId").GetGuid()
        );
        Assert.Equal("Pending", personal.GetProperty("status").GetString());
        Assert.Equal("Pending", business.GetProperty("status").GetString());
        Assert.True(business.GetProperty("waitingForPersonalKycApproval").GetBoolean());
        Assert.Equal("2057-01-01", personal.GetProperty("birthDateBs").GetString());
        Assert.Equal("2000-04-13", personal.GetProperty("birthDateAd").GetString());
        Assert.Equal("2081-01-01", personal.GetProperty("citizenshipIssueDateBs").GetString());
        Assert.Equal("2024-04-13", personal.GetProperty("citizenshipIssueDateAd").GetString());
        AssertWard(personalWard, personal.GetProperty("address"));
        AssertWard(businessWard, business.GetProperty("primaryLocation"));

        var citizenship = Assert.Single(
            personal.GetProperty("documents").EnumerateArray(),
            document => document.GetProperty("category").GetString() == "Citizenship"
        );
        var pages = citizenship.GetProperty("pages").EnumerateArray().ToArray();
        Assert.Equal(
            new[] { "Back", "Page", "Front" },
            pages.Select(page => page.GetProperty("label").GetString())
        );
        Assert.Equal(
            new[] { 1, 2, 3 },
            pages.Select(page => page.GetProperty("pageNumber").GetInt32())
        );

        Assert.Equal(
            $"{Submissions}/{reference}",
            response.Headers.Location?.OriginalString,
            ignoreCase: true
        );
        using var get = await client.GetAsync(response.Headers.Location);
        var receipt = await ReadDataAsync(get, HttpStatusCode.OK);
        Assert.True(JsonElement.DeepEquals(filing, receipt));
    }

    [Fact]
    public async Task Only_the_owner_can_file_for_an_existing_profile_or_read_its_receipt()
    {
        using var owner = api.CreateClient();
        using var otherApplicant = api.CreateClient();
        using var anonymous = api.CreateClient();
        var ownerId = await api.RegisterAndLoginAsync(owner, 2);
        await api.RegisterAndLoginAsync(otherApplicant, 3);
        var (personalWard, businessWard) = await GetWardsAsync(owner);
        var fields = ValidFields(personalWard, businessWard);
        var profileId = await api.CreateOwnedRetailProfileAsync(
            ownerId,
            fields["businessNameEn"],
            fields["businessNameNp"],
            businessWard.WardId
        );
        fields["businessProfileId"] = profileId.ToString();

        using var unauthorized = await FileAsync(anonymous, fields);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        using var forbidden = await FileAsync(otherApplicant, fields);
        Assert.Equal(HttpStatusCode.NotFound, forbidden.StatusCode);

        using var filed = await FileAsync(owner, fields);
        var first = await ReadDataAsync(filed, HttpStatusCode.Created);
        Assert.Equal(profileId, first.GetProperty("businessProfileId").GetGuid());
        using var forbiddenReceipt = await otherApplicant.GetAsync(filed.Headers.Location);
        Assert.Equal(HttpStatusCode.NotFound, forbiddenReceipt.StatusCode);
        using var anonymousReceipt = await anonymous.GetAsync(filed.Headers.Location);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousReceipt.StatusCode);

        // The same identifier can be used independently by a different Applicant.
        fields.Remove("businessProfileId");
        using var otherFiling = await FileAsync(otherApplicant, fields);
        var other = await ReadDataAsync(otherFiling, HttpStatusCode.Created);
        Assert.NotEqual(
            first.GetProperty("submissionReference").GetGuid(),
            other.GetProperty("submissionReference").GetGuid()
        );

        // Filing for another Business Profile always starts a separate Personal KYC Application.
        fields["requestId"] = Guid.NewGuid().ToString();
        fields["businessNameEn"] = "Second Test Shop";
        using var secondFiling = await FileAsync(owner, fields);
        var second = await ReadDataAsync(secondFiling, HttpStatusCode.Created);
        Assert.NotEqual(profileId, second.GetProperty("businessProfileId").GetGuid());
        Assert.NotEqual(
            first.GetProperty("personalKyc").GetProperty("applicationId").GetGuid(),
            second.GetProperty("personalKyc").GetProperty("applicationId").GetGuid()
        );
    }

    [Fact]
    public async Task Concurrent_identical_requests_and_later_retries_get_the_same_receipt()
    {
        using var client = api.CreateClient();
        await api.RegisterAndLoginAsync(client, 4);
        var (personalWard, businessWard) = await GetWardsAsync(client);
        var fields = ValidFields(personalWard, businessWard);

        var responses = await Task.WhenAll(FileAsync(client, fields), FileAsync(client, fields));
        using var firstResponse = responses[0];
        using var concurrentResponse = responses[1];
        var first = await ReadDataAsync(firstResponse, HttpStatusCode.Created);
        var concurrent = await ReadDataAsync(concurrentResponse, HttpStatusCode.Created);
        Assert.Equal(firstResponse.Headers.Location, concurrentResponse.Headers.Location);
        Assert.True(JsonElement.DeepEquals(first, concurrent));

        using var retry = await FileAsync(client, fields);
        Assert.True(
            JsonElement.DeepEquals(first, await ReadDataAsync(retry, HttpStatusCode.Created))
        );

        var changedEvidence = ValidEvidence();
        changedEvidence[^1] = changedEvidence[^1] with
        {
            Bytes = "%PDF-1.4\nnew tax page\n%%EOF"u8.ToArray(),
        };
        using var changed = await FileAsync(client, fields, changedEvidence);
        await AssertErrorAsync(changed, HttpStatusCode.Conflict, "kyc.request_id_conflict");
    }

    [Fact]
    public async Task Different_requests_for_one_existing_profile_cannot_both_file()
    {
        using var client = api.CreateClient();
        var applicantId = await api.RegisterAndLoginAsync(client, 5);
        var (personalWard, businessWard) = await GetWardsAsync(client);
        var fields = ValidFields(personalWard, businessWard);
        var profileId = await api.CreateOwnedRetailProfileAsync(
            applicantId,
            fields["businessNameEn"],
            fields["businessNameNp"],
            businessWard.WardId
        );
        fields["businessProfileId"] = profileId.ToString();
        var anotherRequest = new Dictionary<string, string>(fields)
        {
            ["requestId"] = Guid.NewGuid().ToString(),
        };

        var responses = await Task.WhenAll(
            FileAsync(client, fields),
            FileAsync(client, anotherRequest)
        );
        using var first = responses[0];
        using var second = responses[1];
        var accepted = Assert.Single(
            responses,
            response => response.StatusCode == HttpStatusCode.Created
        );
        var rejected = Assert.Single(
            responses,
            response => response.StatusCode == HttpStatusCode.Conflict
        );
        await AssertErrorAsync(
            rejected,
            HttpStatusCode.Conflict,
            "kyc.business_profile_already_filed"
        );
        using var get = await client.GetAsync(accepted.Headers.Location);
        var receipt = await ReadDataAsync(get, HttpStatusCode.OK);
        Assert.Equal(profileId, receipt.GetProperty("businessProfileId").GetGuid());
    }

    [Fact]
    public async Task Incomplete_filing_identifies_the_required_fields_and_evidence()
    {
        using var client = api.CreateClient();
        await api.RegisterAndLoginAsync(client, 6);
        var (personalWard, businessWard) = await GetWardsAsync(client);
        var valid = ValidFields(personalWard, businessWard);
        foreach (var requiredField in valid.Keys)
        {
            var incomplete = new Dictionary<string, string>(valid);
            incomplete.Remove(requiredField);
            using var response = await FileAsync(client, incomplete);
            await AssertValidationFieldAsync(response, requiredField);
        }

        var evidence = ValidEvidence();
        foreach (var requiredFile in evidence.Where(file => file.Field != "citizenshipPage"))
        {
            using var response = await FileAsync(
                client,
                valid,
                evidence.Where(file => file != requiredFile)
            );
            await AssertValidationFieldAsync(response, requiredFile.Field);
        }

        using var corrected = await FileAsync(client, valid, evidence);
        var receipt = await ReadDataAsync(corrected, HttpStatusCode.Created);
        Assert.NotEqual(Guid.Empty, receipt.GetProperty("submissionReference").GetGuid());
    }

    [Fact]
    public async Task Invalid_Bikram_Sambat_dates_and_nonexistent_locations_are_rejected()
    {
        using var client = api.CreateClient();
        await api.RegisterAndLoginAsync(client, 7);
        var (personalWard, businessWard) = await GetWardsAsync(client);
        var failures = new (string Field, string Value)[]
        {
            ("birthDateBs", "2081-13-01"),
            ("birthDateBs", "2081-01-32"),
            ("birthDateBs", "1900-12-01"),
            ("birthDateBs", "2100-01-01"),
            ("citizenshipIssueDateBs", "2100-01-01"),
            ("citizenshipIssueDateBs", "2056-12-01"),
            ("citizenshipIssueDateBs", "2081-01-00"),
            ("citizenshipIssuingDistrictId", "2147483647"),
            ("personalAddressWardId", "2147483647"),
            ("businessPrimaryWardId", "2147483647"),
        };

        foreach (var (field, value) in failures)
        {
            var fields = ValidFields(personalWard, businessWard);
            fields[field] = value;
            using var response = await FileAsync(client, fields);
            await AssertValidationFieldAsync(response, field);
        }
    }

    [Fact]
    public async Task Evidence_requires_matching_file_bytes_and_extensions_and_distinct_citizenship_sides()
    {
        using var client = api.CreateClient();
        await api.RegisterAndLoginAsync(client, 8);
        var (personalWard, businessWard) = await GetWardsAsync(client);
        var fields = ValidFields(personalWard, businessWard);
        var invalidFiles = new Evidence[]
        {
            new("portrait", "portrait.pdf", "%PDF-1.4\n%%EOF"u8.ToArray()),
            new("portrait", "portrait.png", [137, 80, 78, 71]),
            new("shopRegistration", "shop.pdf", [0xff, 0xd8, 0xff, 0xd9]),
            new("panVat", "tax.txt", "%PDF-1.4\n%%EOF"u8.ToArray()),
            new("panVat", "tax.pdf", []),
            ValidEvidence().Single(file => file.Field == "citizenshipFront") with
            {
                Field = "citizenshipBack",
                Filename = "copy.jpg",
            },
        };

        foreach (var invalid in invalidFiles)
        {
            var files = ValidEvidence()
                .Select(file => file.Field == invalid.Field ? invalid : file);
            using var response = await FileAsync(client, fields, files);
            await AssertValidationFieldAsync(response, invalid.Field);
        }

        var evidence = ValidEvidence();
        evidence.Add(evidence.Single(file => file.Field == "portrait"));
        using var duplicatePortrait = await FileAsync(client, fields, evidence);
        await AssertValidationFieldAsync(duplicatePortrait, "portrait");
    }

    [Fact]
    public async Task Five_MiB_per_file_and_25_MiB_total_are_allowed_with_a_separate_full_request_limit()
    {
        const int fiveMiB = 5 * 1024 * 1024;
        using var client = api.CreateClient();
        await api.RegisterAndLoginAsync(client, 9);
        var (personalWard, businessWard) = await GetWardsAsync(client);
        var fields = ValidFields(personalWard, businessWard);
        var files = ValidEvidence();
        var shop = files.Single(file => file.Field == "shopRegistration");
        var oversizedFile = files.Select(file => file == shop ? PadFile(file, fiveMiB + 1) : file);
        using var perFile = await FileAsync(client, fields, oversizedFile);
        await AssertValidationFieldAsync(perFile, "shopRegistration");

        var maximumFiles = files
            .Where(file => file.Field != "citizenshipPage")
            .Select(file => PadFile(file, fiveMiB))
            .ToList();
        var extraPage = files.Single(file => file.Field == "citizenshipPage");
        using var tooMuchEvidence = await FileAsync(client, fields, maximumFiles.Append(extraPage));
        await AssertValidationFieldAsync(tooMuchEvidence, "evidence");

        var excessiveMetadata = new Dictionary<string, string>(fields)
        {
            ["clientMetadata"] = new string('x', 1024 * 1024),
        };
        using var oversizedRequest = new HttpRequestMessage(HttpMethod.Post, Submissions)
        {
            Content = CreateForm(excessiveMetadata, maximumFiles),
            Headers = { ExpectContinue = true },
        };
        using var rejectedRequest = await client.SendAsync(oversizedRequest);
        var requestError = await AssertErrorAsync(
            rejectedRequest,
            HttpStatusCode.BadRequest,
            "Validation.Failed"
        );
        Assert.Contains(
            requestError.GetProperty("details").GetProperty("").EnumerateArray(),
            message =>
                message
                    .GetString()!
                    .Contains("Request body too large", StringComparison.OrdinalIgnoreCase)
        );

        using var maximum = await FileAsync(client, fields, maximumFiles);
        var receipt = await ReadDataAsync(maximum, HttpStatusCode.Created);
        Assert.NotEqual(Guid.Empty, receipt.GetProperty("submissionReference").GetGuid());
    }

    [Fact]
    public async Task A_failed_file_write_or_database_write_can_be_retried_for_the_same_profile()
    {
        var blockedStorage = api.StorageRoot + "-blocked";
        await File.WriteAllTextAsync(blockedStorage, "test fixture blocks this directory");
        await using var host = api.CreateHost(blockedStorage);
        using var client = host.CreateClient();
        var applicantId = await api.RegisterAndLoginAsync(client, 10);
        var (personalWard, businessWard) = await GetWardsAsync(client);
        var fields = ValidFields(personalWard, businessWard);
        var profileId = await api.CreateOwnedRetailProfileAsync(
            applicantId,
            fields["businessNameEn"],
            fields["businessNameNp"],
            businessWard.WardId
        );
        fields["businessProfileId"] = profileId.ToString();
        var files = ValidEvidence()
            .Select(file => file.Field == "panVat" ? PadFile(file, 91) : file)
            .ToList();

        using var storageFailure = await FileAsync(client, fields, files);
        await AssertErrorAsync(storageFailure, HttpStatusCode.InternalServerError, "Server.Error");
        Assert.Null(storageFailure.Headers.Location);
        File.Delete(blockedStorage);

        await api.SetDatabaseWriteFailureAsync(true);
        try
        {
            using var databaseFailure = await FileAsync(client, fields, files);
            await AssertErrorAsync(
                databaseFailure,
                HttpStatusCode.InternalServerError,
                "Server.Error"
            );
            Assert.Null(databaseFailure.Headers.Location);
        }
        finally
        {
            await api.SetDatabaseWriteFailureAsync(false);
        }

        using var recovered = await FileAsync(client, fields, files);
        var receipt = await ReadDataAsync(recovered, HttpStatusCode.Created);
        Assert.Equal(profileId, receipt.GetProperty("businessProfileId").GetGuid());
        using var get = await client.GetAsync(recovered.Headers.Location);
        Assert.True(JsonElement.DeepEquals(receipt, await ReadDataAsync(get, HttpStatusCode.OK)));
    }

    [Fact]
    public async Task An_existing_account_and_locations_still_work_after_the_KYC_schema_upgrade()
    {
        var legacy = new KycApiFixture();
        try
        {
            await legacy.InitializeLegacyAsync();
            using var before = legacy.CreateClient();
            await legacy.RegisterAndLoginAsync(before, 11);
            var account = await GetDataAsync(before, "/api/user/me");
            var wards = await GetWardsAsync(before);

            await legacy.UpgradeLegacyAsync();

            using var after = legacy.CreateClient();
            await LoginAsync(after, 11);
            Assert.True(JsonElement.DeepEquals(account, await GetDataAsync(after, "/api/user/me")));
            Assert.Equal(wards, await GetWardsAsync(after));
            using var filed = await FileAsync(after, ValidFields(wards.Personal, wards.Business));
            var receipt = await ReadDataAsync(filed, HttpStatusCode.Created);
            Assert.Equal(
                wards.Business.MunicipalityId,
                receipt.GetProperty("reviewMunicipalityId").GetInt32()
            );
        }
        finally
        {
            await legacy.DisposeAsync();
        }
    }

    private static Evidence PadFile(Evidence file, int length)
    {
        var bytes = new byte[length];
        file.Bytes.CopyTo(bytes, 0);
        return file with { Bytes = bytes };
    }

    private static async Task AssertValidationFieldAsync(HttpResponseMessage response, string field)
    {
        var error = await AssertErrorAsync(
            response,
            HttpStatusCode.BadRequest,
            "Validation.Failed"
        );
        Assert.Contains(
            error.GetProperty("details").EnumerateObject(),
            detail => string.Equals(detail.Name, field, StringComparison.OrdinalIgnoreCase)
        );
    }

    private static async Task<HttpResponseMessage> FileAsync(
        HttpClient client,
        Dictionary<string, string> fields,
        IEnumerable<Evidence>? files = null
    )
    {
        using var form = CreateForm(fields, files ?? ValidEvidence());
        return await client.PostAsync(Submissions, form);
    }

    private static async Task<JsonElement> AssertErrorAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        string code
    )
    {
        Assert.Equal(status, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.GetProperty("success").GetBoolean());
        Assert.False(json.RootElement.TryGetProperty("data", out _));
        var error = json.RootElement.GetProperty("error");
        Assert.Equal(code, error.GetProperty("code").GetString());
        return error.Clone();
    }

    private static MultipartFormDataContent CreateForm(
        Dictionary<string, string> fields,
        IEnumerable<Evidence> files
    )
    {
        var form = new MultipartFormDataContent();
        foreach (var (name, value) in fields)
            form.Add(new StringContent(value), name);
        foreach (var file in files)
            form.Add(new ByteArrayContent(file.Bytes), file.Field, file.Filename);
        return form;
    }

    private static Dictionary<string, string> ValidFields(
        WardSelection personalWard,
        WardSelection businessWard
    ) =>
        new()
        {
            ["requestId"] = Guid.NewGuid().ToString(),
            ["legalNameEn"] = "Test Applicant",
            ["legalNameNp"] = "परीक्षण आवेदक",
            ["birthDateBs"] = "2057-01-01",
            ["citizenshipNumber"] = "00-001/A",
            ["citizenshipIssuingDistrictId"] = personalWard.DistrictId.ToString(),
            ["citizenshipIssueDateBs"] = "2081-01-01",
            ["personalAddressWardId"] = personalWard.WardId.ToString(),
            ["businessNameEn"] = "Test Retail Shop",
            ["businessNameNp"] = "परीक्षण पसल",
            ["businessPrimaryWardId"] = businessWard.WardId.ToString(),
            ["shopRegistrationNumber"] = "000-reg/001",
            ["panVatNumber"] = "000-501020",
        };

    private static List<Evidence> ValidEvidence() =>
        [
            new("citizenshipBack", "back.JPG", [0xff, 0xd8, 0xff, 0xd9]),
            new("citizenshipPage", "addition.pdf", "%PDF-1.4\n%%EOF"u8.ToArray()),
            new("citizenshipFront", "front.jpeg", [0xff, 0xd8, 0xff, 0xe0]),
            new("portrait", "portrait.png", [137, 80, 78, 71, 13, 10, 26, 10, 1]),
            new("shopRegistration", "shop.pdf", "%PDF-1.4\nshop\n%%EOF"u8.ToArray()),
            new("panVat", "tax.pdf", "%PDF-1.4\ntax\n%%EOF"u8.ToArray()),
        ];

    private static async Task<(WardSelection Personal, WardSelection Business)> GetWardsAsync(
        HttpClient client
    )
    {
        var provinces = await GetDataAsync(client, "/api/location/provinces");
        var province = provinces[0].GetProperty("id").GetInt32();
        var districts = await GetDataAsync(client, $"/api/location/provinces/{province}/districts");
        var district = districts[0].GetProperty("id").GetInt32();
        var municipalities = await GetDataAsync(
            client,
            $"/api/location/districts/{district}/municipalities"
        );

        async Task<WardSelection> SelectWardAsync(int index)
        {
            var municipality = municipalities[index].GetProperty("id").GetInt32();
            var wards = await GetDataAsync(
                client,
                $"/api/location/municipalities/{municipality}/wards"
            );
            return new WardSelection(
                wards[0].GetProperty("id").GetInt32(),
                municipality,
                district,
                province
            );
        }

        return (await SelectWardAsync(0), await SelectWardAsync(1));
    }

    private static async Task<JsonElement> GetDataAsync(HttpClient client, string location)
    {
        using var response = await client.GetAsync(location);
        return await ReadDataAsync(response, HttpStatusCode.OK);
    }

    private static void AssertWard(WardSelection expected, JsonElement actual)
    {
        Assert.Equal(expected.WardId, actual.GetProperty("wardId").GetInt32());
        Assert.Equal(expected.MunicipalityId, actual.GetProperty("municipalityId").GetInt32());
        Assert.Equal(expected.DistrictId, actual.GetProperty("districtId").GetInt32());
        Assert.Equal(expected.ProvinceId, actual.GetProperty("provinceId").GetInt32());
    }

    private sealed record Evidence(string Field, string Filename, byte[] Bytes);

    private sealed record WardSelection(
        int WardId,
        int MunicipalityId,
        int DistrictId,
        int ProvinceId
    );
}
