using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;

namespace PTS.Application.Tests;

internal static class TestUploads
{
    internal static KycUpload Upload(string field, string fileName, byte[] bytes) =>
        new(field, fileName, bytes.Length, () => new MemoryStream(bytes, writable: false));

    internal static List<KycUpload> ValidEvidence() =>
        [
            Upload("citizenshipBack", "back.JPG", [0xff, 0xd8, 0xff, 0xd9]),
            Upload("citizenshipPage", "addition.pdf", "%PDF-1.4\n%%EOF"u8.ToArray()),
            Upload("citizenshipFront", "front.jpeg", [0xff, 0xd8, 0xff, 0xe0]),
            Upload("portrait", "portrait.png", [137, 80, 78, 71, 13, 10, 26, 10, 1]),
            Upload("shopRegistration", "shop.pdf", "%PDF-1.4\nshop\n%%EOF"u8.ToArray()),
            Upload("panVat", "tax.pdf", "%PDF-1.4\ntax\n%%EOF"u8.ToArray()),
        ];
}
