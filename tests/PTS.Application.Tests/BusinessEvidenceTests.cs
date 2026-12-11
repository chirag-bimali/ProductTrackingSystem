using PdfSharp.Pdf;
using PTS.Application.Features.Kyc;
using PTS.Domain.Entities.Kyc;
using Xunit;

namespace PTS.Application.Tests;

public sealed class BusinessEvidenceTests
{
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void Accepts_only_multipage_pdf_for_a_business_slot(int pages, bool allowed)
    {
        using var pdf = new PdfDocument();
        for (var n = 0; n < pages; n++)
            pdf.AddPage();
        using var stream = new MemoryStream();
        pdf.Save(stream);
        var bytes = stream.ToArray();
        Assert.Equal(
            allowed,
            KycDocumentFilePolicy.ValidateFile(KycDocumentType.LandLease, "lease.pdf", bytes)
                == null
        );
        Assert.NotNull(
            KycDocumentFilePolicy.ValidateFile(KycDocumentType.PersonalPhoto, "photo.pdf", bytes)
        );
        Assert.NotNull(
            KycDocumentFilePolicy.ValidateFile(KycDocumentType.LandLease, "lease.png", bytes)
        );
    }

    [Theory]
    [InlineData(15_000_000, true)]
    [InlineData(15_000_001, false)]
    public void Multipage_business_evidence_has_a_per_file_limit(int length, bool allowed)
    {
        Assert.Equal(
            allowed,
            KycDocumentFilePolicy.ValidateFileSize(
                KycDocumentType.RegistrationCertificate,
                "registration.pdf",
                length
            ) == null
        );
    }

    [Fact]
    public void Farm_requires_exactly_one_proof_and_other_businesses_cannot_supply_land_slots()
    {
        var farm = new BusinessKycApplication(BusinessKind.Farm);
        farm.Edit("Farm", 1, 1, null, null, null, "Dairy");
        Assert.Contains("ProofOfLandUse", BusinessKycRequirements.Missing(farm, [], true));
        foreach (var proof in new[] { KycDocumentType.LandLease, KycDocumentType.LandOwnership })
        {
            Assert.Empty(BusinessKycRequirements.Missing(farm, [proof], true));
            Assert.False(BusinessKycRequirements.Allows(BusinessKind.Factory, proof));
        }
        Assert.Contains(
            "ProofOfLandUse",
            BusinessKycRequirements.Missing(
                farm,
                [KycDocumentType.LandLease, KycDocumentType.LandOwnership],
                true
            )
        );
    }
}
