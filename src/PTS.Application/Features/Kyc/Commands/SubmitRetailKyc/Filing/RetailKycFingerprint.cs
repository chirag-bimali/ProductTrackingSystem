using System.Security.Cryptography;
using System.Text.Json;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Filing;

internal sealed record RetailKycFingerprintPayload(
    RetailKycFields Fields,
    IReadOnlyList<RetailKycFingerprintEvidence> Evidence
);

internal sealed record RetailKycFingerprintEvidence(
    string Category,
    string Label,
    string ContentType,
    string Sha256
);

internal static class RetailKycFingerprint
{
    public static string Compute(
        RetailKycFields fields,
        IReadOnlyList<ValidatedKycUpload> files
    )
    {
        var payload = new RetailKycFingerprintPayload(
            fields,
            files
                .OrderBy(file => file.Category)
                .Select(file => new RetailKycFingerprintEvidence(
                    file.Category.ToString(),
                    file.Label.ToString(),
                    file.Format.ContentType,
                    file.Sha256
                ))
                .ToList()
        );

        return Convert.ToHexString(
            SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(payload))
        );
    }
}
