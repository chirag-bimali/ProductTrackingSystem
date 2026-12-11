using PTS.Application.Common.Files;
using PTS.Application.Common.Response;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc;

public static class KycDocumentFilePolicy
{
    public const int MaxImageBytes = 5_000_000;

    public const int MaxPdfBytes = 15_000_000;

    public static int MaxBytes(KycDocumentType slot, string name) =>
        slot > KycDocumentType.PersonalPhoto
        && Path.GetExtension(name).Equals(".pdf", StringComparison.OrdinalIgnoreCase)
            ? MaxPdfBytes
            : MaxImageBytes;

    public static Error? ValidateFile(
        KycDocumentType slot,
        string fileName,
        ReadOnlySpan<byte> content
    ) =>
        ValidateFileSize(slot, fileName, content.Length)
        ?? ValidateFileType(slot, fileName, content);

    public static Error? ValidateFileSize(KycDocumentType slot, string fileName, long length) =>
        length > MaxBytes(slot, fileName)
            ? Error.Validation("kyc.file_too_large", "The file exceeds the limit for its format.")
            : null;

    private static readonly KycDocumentType[] AllowedPersonalDocumentSlots =
    [
        KycDocumentType.CitizenshipFront,
        KycDocumentType.CitizenshipBack,
        KycDocumentType.PersonalPhoto,
    ];

    public static Error? ValidateFileType(
        KycDocumentType slot,
        string fileName,
        ReadOnlySpan<byte> content
    )
    {
        if (!Enum.IsDefined(slot))
            return Error.Validation("kyc.unknown_slot", "Unknown document slot.");

        var matches = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => FileHeaders.HasJpegHeader(content),
            ".pdf" when !AllowedPersonalDocumentSlots.Contains(slot) => IsMultiPagePdf(content),
            ".png" => FileHeaders.HasPngHeader(content),
            _ => false,
        };

        return matches
            ? null
            : Error.Validation(
                "kyc.invalid_file_type",
                $"{slot}: unsupported file content or extension."
            );
    }

    private static bool IsMultiPagePdf(ReadOnlySpan<byte> content)
    {
        if (!content.StartsWith("%PDF-"u8) || content.LastIndexOf("%%EOF"u8) < 0)
            return false;
        try
        {
            using var stream = new MemoryStream(content.ToArray(), writable: false);
            using var pdf = PdfSharp.Pdf.IO.PdfReader.Open(
                stream,
                PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import
            );
            return pdf.PageCount > 1;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Malformed or encrypted evidence cannot be inspected by a reviewer.
            return false;
        }
    }
}
