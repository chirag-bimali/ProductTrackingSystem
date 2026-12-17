using PTS.Application.Abstractions.Persistence;
using PTS.Application.Authorization;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Policies;

// A collector is an eligible applicant with no business section.
public sealed record KycApplicantRequirements(KycApplicantPath Path, BusinessKind? Kind)
{
    // Only the Farmer path continues across the change in owner registrations.
    public bool AcceptsLegacy => Path == KycApplicantPath.Farmer;

    public bool CanResume(PersonalKycApplication personal) =>
        personal.ApplicantPath == Path || personal.ApplicantPath is null && AcceptsLegacy;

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
            ["Farmer"] => new(KycApplicantPath.Farmer, BusinessKind.Farm),
            ["BusinessAccount"] => new(
                KycApplicantPath.BusinessAccount,
                BusinessKind.BusinessAccount
            ),
            ["Collector"] => new(KycApplicantPath.Collector, Kind: null),
            _ => null,
        };
    }
}
