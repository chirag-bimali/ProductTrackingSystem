namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;

internal sealed record KycEvidenceFormat(string ContentType)
{
    public static readonly KycEvidenceFormat Jpeg = new("image/jpeg");
    public static readonly KycEvidenceFormat Png = new("image/png");
    public static readonly KycEvidenceFormat Pdf = new("application/pdf");

    public const int SignatureLength = 8;

    private static readonly byte[] JpegSignature = [0xff, 0xd8, 0xff];
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private static readonly byte[] PdfSignature = "%PDF-"u8.ToArray();

    // The extension and the leading bytes must agree; either alone proves nothing.
    public static KycEvidenceFormat? Detect(string fileName, ReadOnlySpan<byte> header) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" when header.StartsWith<byte>(JpegSignature) => Jpeg,
            ".png" when header.StartsWith<byte>(PngSignature) => Png,
            ".pdf" when header.StartsWith<byte>(PdfSignature) => Pdf,
            _ => null,
        };
}
