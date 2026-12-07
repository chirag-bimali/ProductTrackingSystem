using PTS.Application.Common.Files;
using PTS.Application.Common.Response;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc;

public static class KycDocumentFilePolicy
{
    public const int MaxImageBytes = 5_000_000;

    public static Error? ValidateFile(
        KycDocumentType slot,
        string fileName,
        ReadOnlySpan<byte> content
    ) => ValidateFileSize(slot, content) ?? ValidateFileType(slot, fileName, content);

    public static Error? ValidateFileSize(KycDocumentType slot, ReadOnlySpan<byte> content)
    {
        if (content.Length > MaxImageBytes)
            return Error.Validation(
                "kyc.file_too_large",
                $"{slot} exceeds the 5 MB per-image limit."
            );

        return null;
    }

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
        if (!AllowedPersonalDocumentSlots.Contains(slot))
            return Error.Validation("kyc.unknown_slot", "Unknown personal document slot.");

        var matches = Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => FileHeaders.HasJpegHeader(content),
            ".png" => FileHeaders.HasPngHeader(content),
            _ => false,
        };

        return matches
            ? null
            : Error.Validation(
                "kyc.invalid_file_type",
                $"{slot} requires a JPEG (.jpg or .jpeg) or PNG (.png) file with a matching extension."
            );
    }
}
