using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;
using PTS.Application.Common.Response;
using PTS.Domain.Entities.Kyc;
using Xunit;

namespace PTS.Application.Tests;

public sealed class EvidenceTests
{
    [Fact]
    public async Task Valid_evidence_is_classified_by_field()
    {
        var files = await TestData.ValidFilesAsync(TestUploads.ValidEvidence());

        Assert.Equal(6, files.Count);
        Assert.Equal(
            "image/jpeg",
            files.Single(file => file.Label == KycPageLabel.Front).Format.ContentType
        );
        Assert.Equal(
            "application/pdf",
            files
                .Single(file =>
                    file.Category == KycDocumentCategory.Citizenship
                    && file.Label == KycPageLabel.Page
                )
                .Format.ContentType
        );
    }

    [Fact]
    public async Task Unknown_field_is_reported_as_evidence()
    {
        var uploads = TestUploads.ValidEvidence();
        uploads.Add(TestUploads.Upload("unknown", "file.pdf", "%PDF-"u8.ToArray()));

        await AssertInvalidAsync(uploads, "evidence");
    }

    [Fact]
    public async Task Portrait_cannot_be_pdf()
    {
        var uploads = TestUploads
            .ValidEvidence()
            .Where(file => file.FieldName != "portrait")
            .ToList();
        uploads.Add(
            TestUploads.Upload("portrait", "portrait.pdf", "%PDF-1.4\n%%EOF"u8.ToArray())
        );

        await AssertInvalidAsync(uploads, "portrait");
    }

    [Fact]
    public async Task Missing_required_evidence_is_rejected()
    {
        var uploads = TestUploads
            .ValidEvidence()
            .Where(file => file.FieldName != "citizenshipFront")
            .ToList();

        await AssertInvalidAsync(uploads, "citizenshipFront");
    }

    [Fact]
    public async Task Optional_citizenship_pages_may_be_omitted()
    {
        var uploads = TestUploads
            .ValidEvidence()
            .Where(file => file.FieldName != "citizenshipPage")
            .ToList();

        var files = await TestData.ValidFilesAsync(uploads);

        Assert.Equal(5, files.Count);
    }

    [Fact]
    public async Task Single_upload_fields_reject_duplicates()
    {
        var uploads = TestUploads.ValidEvidence();
        uploads.Add(
            TestUploads.Upload(
                "portrait",
                "portrait2.png",
                [137, 80, 78, 71, 13, 10, 26, 10, 2]
            )
        );

        await AssertInvalidAsync(uploads, "portrait");
    }

    [Fact]
    public async Task Citizenship_sides_must_be_distinct()
    {
        var uploads = TestUploads
            .ValidEvidence()
            .Where(file => file.FieldName != "citizenshipBack")
            .ToList();
        uploads.Add(TestUploads.Upload("citizenshipBack", "back.jpeg", [0xff, 0xd8, 0xff, 0xe0]));

        await AssertInvalidAsync(uploads, "citizenshipBack");
    }

    [Fact]
    public async Task Empty_file_is_rejected()
    {
        var uploads = TestUploads
            .ValidEvidence()
            .Where(file => file.FieldName != "shopRegistration")
            .ToList();
        uploads.Add(TestUploads.Upload("shopRegistration", "shop.pdf", []));

        await AssertInvalidAsync(uploads, "shopRegistration");
    }

    private static async Task AssertInvalidAsync(
        IReadOnlyList<KycUpload> uploads,
        string field
    )
    {
        var result = await RetailKycEvidenceValidation.ValidateAsync(
            uploads,
            CancellationToken.None
        );

        Assert.False(result.TryGetValue(out _, out var error));
        TestData.AssertValidationField(error, field);
    }
}
