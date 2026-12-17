using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc;

public static class BusinessKycRequirements
{
    public static bool Allows(BusinessKind kind, KycDocumentType slot) =>
        slot switch
        {
            KycDocumentType.CitizenshipFront
            or KycDocumentType.CitizenshipBack
            or KycDocumentType.PersonalPhoto => true,
            KycDocumentType.LandOwnership or KycDocumentType.LandLease => kind == BusinessKind.Farm,
            KycDocumentType.PanCertificate or KycDocumentType.RegistrationCertificate => kind
                != BusinessKind.Farm,
            _ => false,
        };

    public static Dictionary<string, string[]> Missing(
        BusinessKycApplication b,
        IReadOnlyCollection<KycDocumentType> slots,
        bool validAddress
    )
    {
        var errors = new Dictionary<string, string[]>();
        void Require(bool present, string field, string message)
        {
            if (!present)
                errors[field] = [message];
        }
        Require(!string.IsNullOrWhiteSpace(b.Name), "Business.Name", "Enter the business name.");
        Require(
            validAddress,
            "Business.Address",
            "Select the business municipality and a matching ward."
        );
        if (b.Kind is BusinessKind.Factory or BusinessKind.Farm)
            Require(
                !string.IsNullOrWhiteSpace(b.Classification),
                "Business.Classification",
                "Enter the farm or factory type."
            );
        if (b.Kind == BusinessKind.Farm)
            Require(
                slots.Count(s => s is KycDocumentType.LandOwnership or KycDocumentType.LandLease)
                    == 1,
                "ProofOfLandUse",
                "Provide exactly one land ownership document or lease agreement."
            );
        else
        {
            // The legacy certificate-only form cannot establish a Business Account's first unit.
            if (b.Kind == BusinessKind.BusinessAccount)
                errors["Business.Unit"] =
                [
                    "Complete the first Business Unit draft before submitting.",
                ];
            Require(
                !string.IsNullOrWhiteSpace(b.PanNumber),
                "Business.PanNumber",
                "Enter the PAN number."
            );
            Require(
                !string.IsNullOrWhiteSpace(b.RegistrationNumber),
                "Business.RegistrationNumber",
                "Enter the registration number."
            );
            Require(
                slots.Contains(KycDocumentType.PanCertificate),
                "PanCertificate",
                "Upload the PAN certificate."
            );
            Require(
                slots.Contains(KycDocumentType.RegistrationCertificate),
                "RegistrationCertificate",
                "Upload the registration certificate."
            );
        }
        return errors;
    }
}
