using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc;

internal static class CollectorAccess
{
    public static Error? Check(IAuthenticatedCurrentUser user) =>
        user.IsInRole("Collector") && !user.Roles.Any(role =>
            role is "Farmer" or "FactoryAdmin" or "Retailer" or "Wholesaler")
            ? null
            : Error.Forbidden("kyc.collector_required", "This draft is for Collectors only.");
}
