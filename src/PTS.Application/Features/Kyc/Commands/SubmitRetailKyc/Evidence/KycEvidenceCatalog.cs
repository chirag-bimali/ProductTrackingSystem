using System.Diagnostics.CodeAnalysis;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;

internal static class KycEvidenceCatalog
{
    public static readonly KycEvidenceField CitizenshipFront = new(
        "citizenshipFront",
        KycDocumentCategory.Citizenship,
        KycPageLabel.Front,
        IsRequired: true,
        AllowsMultiple: false
    );

    public static readonly KycEvidenceField CitizenshipBack = new(
        "citizenshipBack",
        KycDocumentCategory.Citizenship,
        KycPageLabel.Back,
        IsRequired: true,
        AllowsMultiple: false
    );

    public static readonly KycEvidenceField CitizenshipPage = new(
        "citizenshipPage",
        KycDocumentCategory.Citizenship,
        KycPageLabel.Page,
        IsRequired: false,
        AllowsMultiple: true
    );

    public static readonly KycEvidenceField Portrait = new(
        "portrait",
        KycDocumentCategory.Portrait,
        KycPageLabel.Portrait,
        IsRequired: true,
        AllowsMultiple: false
    );

    public static readonly KycEvidenceField ShopRegistration = new(
        "shopRegistration",
        KycDocumentCategory.ShopRegistration,
        KycPageLabel.Page,
        IsRequired: true,
        AllowsMultiple: true
    );

    public static readonly KycEvidenceField PanVat = new(
        "panVat",
        KycDocumentCategory.PanVat,
        KycPageLabel.Page,
        IsRequired: true,
        AllowsMultiple: true
    );

    public static readonly IReadOnlyList<KycEvidenceField> All =
    [
        CitizenshipFront,
        CitizenshipBack,
        CitizenshipPage,
        Portrait,
        ShopRegistration,
        PanVat,
    ];

    private static readonly Dictionary<string, KycEvidenceField> ByFieldName = All.ToDictionary(
        field => field.FieldName,
        StringComparer.OrdinalIgnoreCase
    );

    public static bool TryFind(string fieldName, [NotNullWhen(true)] out KycEvidenceField? field) =>
        ByFieldName.TryGetValue(fieldName, out field);
}
