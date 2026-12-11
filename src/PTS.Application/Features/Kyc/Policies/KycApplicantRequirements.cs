using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Policies;

public static class KycApplicantRequirements
{
    public static BusinessKind? ForOwner(IEnumerable<string> roles)
    {
        var kinds = roles.Select(BusinessFor).Where(kind => kind.HasValue).Distinct().ToArray();
        return kinds.Length == 1 ? kinds[0] : null;
    }

    private static BusinessKind? BusinessFor(string role) =>
        role switch
        {
            "Farmer" => BusinessKind.Farm,
            "Retailer" => BusinessKind.Retail,
            "Wholesaler" => BusinessKind.Wholesale,
            "FactoryAdmin" => BusinessKind.Factory,
            _ => null,
        };
}
