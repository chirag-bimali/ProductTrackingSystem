using PTS.Application.Authorization;
using PTS.Application.Features.Kyc.Queries.GetMyBusiness;

namespace PTS.Application.Authorization.Policies.Kyc;

internal sealed class CurrentUserOwnsApprovedBusiness(IApprovedBusinessReader businesses)
    : IAuthorizationRule
{
    public async Task<bool> IsSatisfiedAsync(AuthorizationContext context, CancellationToken ct) =>
        await businesses.FindAsync(context.UserId, ct) != null;
}
