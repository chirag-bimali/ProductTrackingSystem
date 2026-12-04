using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Filing;
using PTS.Domain.Entities.Kyc;
using Xunit;

namespace PTS.Application.Tests;

public sealed class DocumentsTests
{
    [Fact]
    public async Task Citizenship_pages_keep_upload_order()
    {
        var files = await TestData.ValidFilesAsync(TestUploads.ValidEvidence());
        var documents = new RetailKycDocuments(files);

        var citizenship = documents.Create(KycDocumentCategory.Citizenship, "00-001/A");

        Assert.Equal("00-001/A", citizenship.Number);
        Assert.Equal(
            new[] { KycPageLabel.Back, KycPageLabel.Page, KycPageLabel.Front },
            citizenship.Pages.Select(page => page.Label)
        );
        Assert.Equal(new[] { 1, 2, 3 }, citizenship.Pages.Select(page => page.PageNumber));
        Assert.Equal("application/pdf", citizenship.Pages[1].ContentType);
        Assert.Equal(3, documents.Staged.Count);
        Assert.All(
            citizenship.Pages,
            page =>
                Assert.Contains(
                    documents.Staged,
                    write => write.StorageKey == page.StorageKey
                )
        );
    }

    [Fact]
    public async Task Each_document_stages_only_its_own_pages()
    {
        var files = await TestData.ValidFilesAsync(TestUploads.ValidEvidence());
        var documents = new RetailKycDocuments(files);

        var portrait = documents.Create(KycDocumentCategory.Portrait);

        Assert.Single(portrait.Pages);
        Assert.Equal(KycPageLabel.Portrait, portrait.Pages[0].Label);
        Assert.Equal("image/png", portrait.Pages[0].ContentType);
        Assert.Single(documents.Staged);

        var shop = documents.Create(
            KycDocumentCategory.ShopRegistration,
            "000-reg/001"
        );

        Assert.Equal("000-reg/001", shop.Number);
        Assert.Single(shop.Pages);
        Assert.Equal(2, documents.Staged.Count);
    }
}
