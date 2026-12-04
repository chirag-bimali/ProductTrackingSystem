using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;
using Xunit;

namespace PTS.Application.Tests;

internal static class TestData
{
    internal static RetailKycFields Fields(
        string birth = "2057-01-01",
        string issue = "2081-01-01"
    ) =>
        new(
            Guid.NewGuid(),
            null,
            "Test Applicant",
            "परीक्षण आवेदक",
            birth,
            "00-001/A",
            1,
            issue,
            1,
            "Test Retail Shop",
            "परीक्षण पसल",
            1,
            "000-reg/001",
            "000-501020"
        );

    internal static async Task<List<ValidatedKycUpload>> ValidFilesAsync(
        IReadOnlyList<KycUpload> uploads
    )
    {
        var result = await RetailKycEvidenceValidation.ValidateAsync(
            uploads,
            CancellationToken.None
        );
        Assert.True(result.TryGetValue(out var files, out var error), error?.Description);
        return files!;
    }

    internal static IReadOnlyList<string> AssertValidationField(Error? error, string field)
    {
        Assert.NotNull(error);
        Assert.Equal("Validation.Failed", error!.Code);

        var messages =
            error
                .Details?.Where(pair =>
                    string.Equals(pair.Key, field, StringComparison.OrdinalIgnoreCase)
                )
                .SelectMany(pair => pair.Value)
                .ToList()
            ?? [];

        Assert.True(
            messages.Count > 0,
            $"Expected details key '{field}'. Found: {string.Join(", ", error.Details?.Keys ?? [])}"
        );
        return messages;
    }
}
