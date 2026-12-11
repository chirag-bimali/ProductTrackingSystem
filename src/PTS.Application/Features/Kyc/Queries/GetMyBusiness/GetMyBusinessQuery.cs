using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;
using PTS.Application.Authorization.Policies.Kyc;

namespace PTS.Application.Features.Kyc.Queries.GetMyBusiness;

// Operations on the initial business use the same approval policy.
[RequirePermission(Permissions.Kyc.Operate)]
[RequirePolicy(KycPolicyNames.BusinessAccess)]
public sealed record GetMyBusinessQuery : IQuery<ActiveBusiness>;
