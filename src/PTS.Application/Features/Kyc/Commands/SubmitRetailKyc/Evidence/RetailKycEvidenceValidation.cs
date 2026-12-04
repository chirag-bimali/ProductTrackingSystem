using System.Security.Cryptography;
using PTS.Application.Common.Response;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;

internal static class RetailKycEvidenceValidation
{
    public static async Task<Result<List<ValidatedKycUpload>>> ValidateAsync(
        IReadOnlyList<KycUpload> uploads,
        CancellationToken ct
    )
    {
        var budget = new KycEvidenceBudget();
        var files = new List<ValidatedKycUpload>(uploads.Count);

        foreach (var upload in uploads)
        {
            if (!KycEvidenceCatalog.TryFind(upload.FieldName, out var field))
                return RetailKycErrors.Invalid(
                    RetailKycFieldNames.Evidence,
                    Messages.UnrecognizedField
                );

            if (budget.Charge(upload) is { } sizeError)
                return sizeError;

            if (!(await InspectAsync(upload, field, ct)).TryGetValue(out var file, out var error))
                return error;

            files.Add(file);
        }

        if (ValidateCoverage(files) is { } coverageError)
            return coverageError;

        if (InvalidCitizenshipSides(files) is { } sidesError)
            return sidesError;

        return files;
    }

    private static async Task<Result<ValidatedKycUpload>> InspectAsync(
        KycUpload upload,
        KycEvidenceField field,
        CancellationToken ct
    )
    {
        await using var stream = upload.OpenReadStream();
        var signature = new byte[KycEvidenceFormat.SignatureLength];
        var headerBytes = await stream.ReadAtLeastAsync(signature, signature.Length, false, ct);
        var format = KycEvidenceFormat.Detect(
            upload.FileName,
            signature.AsSpan(0, headerBytes)
        );

        if (format is null || !field.Accepts(format))
            return RetailKycErrors.Invalid(
                upload.FieldName,
                $"The file extension and content must match an allowed format ({field.AllowedFormats})."
            );

        stream.Position = 0;
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, ct));
        return new ValidatedKycUpload(upload, field.Category, field.Label, format, hash);
    }

    private static Error? ValidateCoverage(IReadOnlyList<ValidatedKycUpload> files)
    {
        foreach (var field in KycEvidenceCatalog.All)
        {
            var count = files.Count(field.Matches);
            if (field.IsRequired && count == 0)
                return RetailKycErrors.Invalid(field.FieldName, Messages.Required);
            if (!field.AllowsMultiple && count > 1)
                return RetailKycErrors.Invalid(field.FieldName, Messages.OnlyOne);
        }

        return null;
    }

    private static Error? InvalidCitizenshipSides(IReadOnlyList<ValidatedKycUpload> files)
    {
        var front = files.FirstOrDefault(file => file.Category == KycDocumentCategory.Citizenship && file.Label == KycPageLabel.Front);
        var back = files.FirstOrDefault(file => file.Category == KycDocumentCategory.Citizenship && file.Label == KycPageLabel.Back);

        return front is not null && back is not null && front.Sha256 == back.Sha256
            ? RetailKycErrors.Invalid(
                KycEvidenceCatalog.CitizenshipBack.FieldName,
                Messages.DistinctSides
            )
            : null;
    }

    private static class Messages
    {
        public const string UnrecognizedField =
            "An unrecognized evidence field was supplied.";
        public const string Required = "This evidence is required.";
        public const string OnlyOne = "Only one file is allowed for this evidence field.";
        public const string DistinctSides =
            "Citizenship front and back must be distinct files.";
    }
}
