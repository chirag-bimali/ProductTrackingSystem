using PTS.Application.Abstractions.Persistence;
using PTS.Application.Authorization;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Policies;

// A collector is an eligible applicant with no business section.
public sealed record KycApplicantRequirements(BusinessKind? Kind)
{
    public static async Task<KycApplicantRequirements?> ForUserAsync(
        IUserRoleRepository assignments,
        Guid userId,
        CancellationToken ct
    )
    {
        var roles = await assignments.GetRoleNamesAsync(userId, ct);
        var applicants = roles.Where(r => RoleGrants.Allows(r, Permissions.Kyc.Apply)).Distinct();
        return applicants.ToArray() switch
        {
            ["Farmer"] => new(BusinessKind.Farm),
            ["BusinessAccount"] => new(BusinessKind.BusinessAccount),
            ["Collector"] => new(Kind: null),
            _ => null,
        };
    }
}
