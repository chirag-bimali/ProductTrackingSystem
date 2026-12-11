using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.GetMyBusiness;

public sealed class GetMyBusinessHandler(
    IAuthenticatedCurrentUser actor,
    IApprovedBusinessReader businesses
) : IQueryHandler<GetMyBusinessQuery, ActiveBusiness>
{
    public async Task<Result<ActiveBusiness>> Handle(
        GetMyBusinessQuery request,
        CancellationToken ct
    )
    {
        var business = await businesses.FindAsync(actor.Id, ct);
        if (business == null)
            return Error.Forbidden("kyc.not_approved", "Both sections must be approved.");
        return business;
    }
}
