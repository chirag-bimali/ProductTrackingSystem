using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Kyc.Queries.GetMyKyc;

[RequirePermission(Permissions.Kyc.Apply)]
public sealed record GetMyKycQuery : IQuery<MyKycDraft>;
