using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;

internal sealed record KycEvidenceField(
    string FieldName,
    KycDocumentCategory Category,
    KycPageLabel Label,
    bool IsRequired,
    bool AllowsMultiple
)
{
    private const string PhotoFormats = "JPEG or PNG";
    private const string DocumentFormats = "JPEG, PNG, or PDF";

    // The portrait is a photograph; every other category may be a scanned PDF.
    public bool Accepts(KycEvidenceFormat format) =>
        Category != KycDocumentCategory.Portrait || format != KycEvidenceFormat.Pdf;

    public string AllowedFormats =>
        Category == KycDocumentCategory.Portrait ? PhotoFormats : DocumentFormats;

    public bool Matches(ValidatedKycUpload file) =>
        file.Category == Category && file.Label == Label;
}
