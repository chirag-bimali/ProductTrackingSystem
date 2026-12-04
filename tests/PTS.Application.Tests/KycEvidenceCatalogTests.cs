using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;
using Xunit;

namespace PTS.Application.Tests;

public sealed class KycEvidenceCatalogTests
{
    [Fact]
    public void Lookup_is_case_insensitive()
    {
        Assert.True(KycEvidenceCatalog.TryFind("PORTRAIT", out var field));
        Assert.Same(KycEvidenceCatalog.Portrait, field);
    }

    [Fact]
    public void Unknown_field_is_not_found()
    {
        Assert.False(KycEvidenceCatalog.TryFind("unknown", out _));
    }

    [Fact]
    public void Citizenship_pages_are_optional_and_repeatable()
    {
        Assert.False(KycEvidenceCatalog.CitizenshipPage.IsRequired);
        Assert.True(KycEvidenceCatalog.CitizenshipPage.AllowsMultiple);
    }

    [Fact]
    public void Portrait_accepts_photos_only()
    {
        Assert.True(KycEvidenceCatalog.Portrait.Accepts(KycEvidenceFormat.Jpeg));
        Assert.True(KycEvidenceCatalog.Portrait.Accepts(KycEvidenceFormat.Png));
        Assert.False(KycEvidenceCatalog.Portrait.Accepts(KycEvidenceFormat.Pdf));
        Assert.Equal("JPEG or PNG", KycEvidenceCatalog.Portrait.AllowedFormats);
    }

    [Fact]
    public void Documents_accept_pdf()
    {
        Assert.True(KycEvidenceCatalog.ShopRegistration.Accepts(KycEvidenceFormat.Pdf));
        Assert.Equal(
            "JPEG, PNG, or PDF",
            KycEvidenceCatalog.ShopRegistration.AllowedFormats
        );
    }
}
