using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;

internal sealed record ValidatedKycUpload(
    KycUpload Upload,
    KycDocumentCategory Category,
    KycPageLabel Label,
    KycEvidenceFormat Format,
    string Sha256
);
