using System.Security.Cryptography;
using System.Text.Json;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Filing;
using PTS.Domain.Entities.Kyc;
using Xunit;

namespace PTS.Application.Tests;

public sealed class FingerprintTests
{
    [Fact]
    public async Task Fingerprint_is_deterministic()
    {
        var files = await ValidFilesAsync(TestUploads.ValidEvidence());
        var fields = TestData.Fields();

        var first = RetailKycFingerprint.Compute(fields, files);
        var second = RetailKycFingerprint.Compute(fields, files);

        Assert.Equal(first, second);
        Assert.Equal(64, first.Length);
    }

    [Fact]
    public async Task Page_order_within_a_category_changes_the_fingerprint()
    {
        var uploads = TestUploads.ValidEvidence();
        uploads.Add(
            TestUploads.Upload(
                "citizenshipPage",
                "addition-2.pdf",
                "%PDF-1.4\nsecond\n%%EOF"u8.ToArray()
            )
        );
        var files = await ValidFilesAsync(uploads);
        var fields = TestData.Fields();

        var pages = files
            .Where(file =>
                file.Category == KycDocumentCategory.Citizenship
                && file.Label == KycPageLabel.Page
            )
            .ToList();
        var swapped = files.ToList();
        var firstIndex = swapped.IndexOf(pages[0]);
        var secondIndex = swapped.IndexOf(pages[1]);
        (swapped[firstIndex], swapped[secondIndex]) = (swapped[secondIndex], swapped[firstIndex]);

        Assert.NotEqual(
            RetailKycFingerprint.Compute(fields, files),
            RetailKycFingerprint.Compute(fields, swapped)
        );
    }

    [Fact]
    public async Task Fingerprint_matches_the_legacy_serialized_shape()
    {
        var files = await ValidFilesAsync(TestUploads.ValidEvidence());
        var fields = TestData.Fields();
        var legacyPayload = new
        {
            Fields = fields,
            Evidence = files
                .OrderBy(file => file.Category)
                .Select(file => new
                {
                    Category = file.Category.ToString(),
                    Label = file.Label.ToString(),
                    ContentType = file.Format.ContentType,
                    file.Sha256,
                }),
        };
        var legacy = Convert.ToHexString(
            SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(legacyPayload))
        );

        Assert.Equal(legacy, RetailKycFingerprint.Compute(fields, files));
    }

    [Fact]
    public async Task Field_or_evidence_changes_alter_the_fingerprint()
    {
        var files = await ValidFilesAsync(TestUploads.ValidEvidence());
        var fields = TestData.Fields();

        var changedFields = fields with { LegalNameEn = "Other Applicant" };
        var changedUploads = TestUploads
            .ValidEvidence()
            .Select(file =>
                file.FieldName == "panVat"
                    ? TestUploads.Upload(
                        "panVat",
                        "tax.pdf",
                        "%PDF-1.4\nchanged\n%%EOF"u8.ToArray()
                    )
                    : file
            )
            .ToList();
        var changedFiles = await ValidFilesAsync(changedUploads);

        var original = RetailKycFingerprint.Compute(fields, files);
        Assert.NotEqual(original, RetailKycFingerprint.Compute(changedFields, files));
        Assert.NotEqual(original, RetailKycFingerprint.Compute(fields, changedFiles));
    }

    private static Task<List<ValidatedKycUpload>> ValidFilesAsync(
        IReadOnlyList<KycUpload> uploads
    ) => TestData.ValidFilesAsync(uploads);
}
