using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;
using Xunit;

namespace PTS.Application.Tests;

public sealed class KycEvidenceFormatTests
{
    [Fact]
    public void Detects_jpeg_by_extension_and_signature()
    {
        Assert.Same(
            KycEvidenceFormat.Jpeg,
            KycEvidenceFormat.Detect("front.JPG", [0xff, 0xd8, 0xff])
        );
        Assert.Same(
            KycEvidenceFormat.Jpeg,
            KycEvidenceFormat.Detect("front.jpeg", [0xff, 0xd8, 0xff, 0xe0])
        );
    }

    [Fact]
    public void Detects_png_by_extension_and_signature()
    {
        Assert.Same(
            KycEvidenceFormat.Png,
            KycEvidenceFormat.Detect(
                "portrait.png",
                [137, 80, 78, 71, 13, 10, 26, 10]
            )
        );
    }

    [Fact]
    public void Detects_pdf_by_extension_and_signature()
    {
        Assert.Same(
            KycEvidenceFormat.Pdf,
            KycEvidenceFormat.Detect("document.pdf", "%PDF-"u8)
        );
    }

    [Fact]
    public void Rejects_mismatched_extension_and_signature()
    {
        Assert.Null(KycEvidenceFormat.Detect("front.jpg", [0xff, 0xd8, 0x00]));
        Assert.Null(KycEvidenceFormat.Detect("document.pdf", [0x25, 0x50, 0x44, 0x46]));
        Assert.Null(KycEvidenceFormat.Detect("document.txt", "%PDF-"u8));
    }

    [Fact]
    public void Rejects_unknown_or_incomplete_headers()
    {
        Assert.Null(KycEvidenceFormat.Detect("document", "%PDF-"u8));
        Assert.Null(KycEvidenceFormat.Detect("document.pdf", []));
    }
}
