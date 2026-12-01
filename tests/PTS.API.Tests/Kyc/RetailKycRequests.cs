using System.Net;
using System.Text.Json;
using Xunit;
using static PTS.API.Tests.Kyc.KycApiFixture;

namespace PTS.API.Tests.Kyc;

internal static class RetailKycRequests
{
    internal const string Submissions = "/api/kyc/submissions";

    internal static async Task<HttpResponseMessage> FileAsync(
        HttpClient client,
        Dictionary<string, string> fields,
        IEnumerable<Evidence>? files = null
    )
    {
        using var form = CreateForm(fields, files ?? ValidEvidence());
        return await client.PostAsync(Submissions, form);
    }

    internal static async Task<JsonElement> AssertErrorAsync(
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

    internal static MultipartFormDataContent CreateForm(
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

    internal static Dictionary<string, string> ValidFields(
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

    internal static List<Evidence> ValidEvidence() =>
        [
            new("citizenshipBack", "back.JPG", [0xff, 0xd8, 0xff, 0xd9]),
            new("citizenshipPage", "addition.pdf", "%PDF-1.4\n%%EOF"u8.ToArray()),
            new("citizenshipFront", "front.jpeg", [0xff, 0xd8, 0xff, 0xe0]),
            new("portrait", "portrait.png", [137, 80, 78, 71, 13, 10, 26, 10, 1]),
            new("shopRegistration", "shop.pdf", "%PDF-1.4\nshop\n%%EOF"u8.ToArray()),
            new("panVat", "tax.pdf", "%PDF-1.4\ntax\n%%EOF"u8.ToArray()),
        ];

    internal static async Task<(WardSelection Personal, WardSelection Business)> GetWardsAsync(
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

    internal static async Task<JsonElement> GetDataAsync(HttpClient client, string location)
    {
        using var response = await client.GetAsync(location);
        return await ReadDataAsync(response, HttpStatusCode.OK);
    }

    internal sealed record Evidence(string Field, string Filename, byte[] Bytes);

    internal sealed record WardSelection(
        int WardId,
        int MunicipalityId,
        int DistrictId,
        int ProvinceId
    );
}
