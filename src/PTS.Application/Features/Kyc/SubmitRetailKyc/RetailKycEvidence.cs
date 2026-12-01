using System.Security.Cryptography;
using PTS.Application.Common.Response;
using PTS.Domain.Entities.Kyc;
using static PTS.Application.Features.Kyc.SubmitRetailKyc.RetailKycValidation;

namespace PTS.Application.Features.Kyc.SubmitRetailKyc;

internal sealed record ValidatedKycUpload(
    KycUpload Upload,
    KycDocumentCategory Category,
    KycPageLabel Label,
    string ContentType,
    string Sha256
);

internal static class RetailKycEvidence
{
    private static readonly Dictionary<
        string,
        (KycDocumentCategory Category, KycPageLabel Label)
    > EvidenceFields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["citizenshipFront"] = (KycDocumentCategory.Citizenship, KycPageLabel.Front),
        ["citizenshipBack"] = (KycDocumentCategory.Citizenship, KycPageLabel.Back),
        ["citizenshipPage"] = (KycDocumentCategory.Citizenship, KycPageLabel.Page),
        ["portrait"] = (KycDocumentCategory.Portrait, KycPageLabel.Portrait),
        ["shopRegistration"] = (KycDocumentCategory.ShopRegistration, KycPageLabel.Page),
        ["panVat"] = (KycDocumentCategory.PanVat, KycPageLabel.Page),
    };

    public static async Task<Result<List<ValidatedKycUpload>>> ValidateAsync(
        IReadOnlyList<KycUpload> uploads,
        CancellationToken ct
    )
    {
        var result = new List<ValidatedKycUpload>(uploads.Count);
        long totalBytes = 0;
        var signature = new byte[8];
        foreach (var upload in uploads)
        {
            if (!EvidenceFields.TryGetValue(upload.FieldName, out var evidence))
                return Invalid("evidence", "An unrecognized evidence field was supplied.");
            if (upload.Length <= 0 || upload.Length > RetailKycUploadLimits.MaximumFileBytes)
                return Invalid(
                    upload.FieldName,
                    "The file must be non-empty and no larger than 5 MiB."
                );
            totalBytes += upload.Length;
            if (totalBytes > RetailKycUploadLimits.MaximumTotalFileBytes)
                return Invalid("evidence", "The combined evidence files cannot exceed 25 MiB.");

            await using var stream = upload.OpenReadStream();
            var headerBytes = await stream.ReadAtLeastAsync(signature, signature.Length, false, ct);
            var contentType = DetectContentType(upload.FileName, signature.AsSpan(0, headerBytes));
            if (
                contentType is null
                || (
                    evidence.Category == KycDocumentCategory.Portrait
                    && contentType == "application/pdf"
                )
            )
            {
                var formats =
                    evidence.Category == KycDocumentCategory.Portrait
                        ? "JPEG or PNG"
                        : "JPEG, PNG, or PDF";
                return Invalid(
                    upload.FieldName,
                    $"The file extension and content must match an allowed format ({formats})."
                );
            }

            stream.Position = 0;
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct));
            result.Add(new(upload, evidence.Category, evidence.Label, contentType, hash));
        }

        foreach (var (field, (category, label)) in EvidenceFields)
        {
            if (category == KycDocumentCategory.Citizenship && label == KycPageLabel.Page)
                continue;

            var count = result.Count(file => file.Category == category && file.Label == label);
            if (count == 0)
                return Invalid(field, "This evidence is required.");
            if (label != KycPageLabel.Page && count > 1)
                return Invalid(field, "Only one file is allowed for this evidence field.");
        }

        var front = result.Single(file => file.Label == KycPageLabel.Front);
        var back = result.Single(file => file.Label == KycPageLabel.Back);
        if (front.Sha256 == back.Sha256)
            return Invalid("citizenshipBack", "Citizenship front and back must be distinct files.");

        return result;
    }

    private static string? DetectContentType(string filename, ReadOnlySpan<byte> header) =>
        Path.GetExtension(filename).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" when header.StartsWith<byte>([0xff, 0xd8, 0xff]) => "image/jpeg",
            ".png" when header.StartsWith<byte>([137, 80, 78, 71, 13, 10, 26, 10]) => "image/png",
            ".pdf" when header.StartsWith("%PDF-"u8) => "application/pdf",
            _ => null,
        };
}
