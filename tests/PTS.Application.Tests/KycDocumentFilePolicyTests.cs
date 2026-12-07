using PTS.Application.Features.Kyc;
using PTS.Domain.Entities.Kyc;
using Xunit;

namespace PTS.Application.Tests;

public sealed class KycDocumentFilePolicyTests
{
    [Theory]
    [InlineData("sample.jpg", "front.jpg", true)]
    [InlineData("sample.jpg", "portrait.JPEG", true)]
    [InlineData("sample.png", "back.png", true)]
    [InlineData("sample.pdf", "document.pdf", false)]
    [InlineData("sample.pdf", "document.jpg", false)]
    [InlineData("sample.png", "document.jpg", false)]
    [InlineData("sample.jpg", "document.png", false)]
    [InlineData("sample.jpg", "document", false)]
    public void Checks_extension_and_content_for_each_personal_slot(string fixture, string fileName, bool valid)
    {
        var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Kyc", fixture));
        foreach (var slot in new[] { KycDocumentType.CitizenshipFront, KycDocumentType.CitizenshipBack, KycDocumentType.PersonalPhoto })
        {
            var error = KycDocumentFilePolicy.ValidateFileType(slot, fileName, bytes);
            if (valid)
                Assert.Null(error);
            else
                Assert.Equal("kyc.invalid_file_type", error?.Code);
        }
    }
}
