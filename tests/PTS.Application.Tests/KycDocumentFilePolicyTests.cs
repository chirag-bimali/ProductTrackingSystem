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

    [Theory]
    [InlineData(5_000_000, null)]
    [InlineData(5_000_001, "kyc.file_too_large")]
    public void Applies_the_size_limit_to_each_image_independently(int size, string? expectedError)
    {
        var image = CreateJpegOfSize(size);
        foreach (var slot in new[] { KycDocumentType.CitizenshipFront, KycDocumentType.CitizenshipBack, KycDocumentType.PersonalPhoto })
        {
            Assert.Equal(expectedError, KycDocumentFilePolicy.ValidateFileSize(slot, "image.jpg", image.Length)?.Code);
        }
    }

    [Theory]
    [InlineData(5_000_000, "image.jpg", null)]
    [InlineData(5_000_000, "image.png", "kyc.invalid_file_type")]
    [InlineData(5_000_001, "image.jpg", "kyc.file_too_large")]
    [InlineData(5_000_001, "image.png", "kyc.file_too_large")]
    public void ValidateFile_checks_size_before_type(int size, string fileName, string? expectedError)
    {
        var image = CreateJpegOfSize(size);
        var error = KycDocumentFilePolicy.ValidateFile(KycDocumentType.PersonalPhoto, fileName, image);
        Assert.Equal(expectedError, error?.Code);
    }

    private static byte[] CreateJpegOfSize(int size)
    {
        var jpeg = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Kyc", "sample.jpg"));
        var image = new byte[size];
        jpeg.AsSpan(0, 2).CopyTo(image);

        // Insert legal JPEG comment segments after the start marker; preserve the image data.
        var remaining = size - jpeg.Length;
        var offset = 2;
        while (remaining > 0)
        {
            var segmentSize = Math.Min(remaining, 65_535);
            if (remaining > segmentSize && remaining - segmentSize < 4)
                segmentSize -= 4;
            image[offset] = 0xFF;
            image[offset + 1] = 0xFE;
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(
                image.AsSpan(offset + 2), checked((ushort)(segmentSize - 2)));
            offset += segmentSize;
            remaining -= segmentSize;
        }
        jpeg.AsSpan(2).CopyTo(image.AsSpan(offset));
        return image;
    }
}
