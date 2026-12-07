using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Queries.GetMyKyc;

public sealed class GetMyKycQueryHandler(IAuthenticatedCurrentUser currentUser, IKycDraftRepository repository)
    : IQueryHandler<GetMyKycQuery, MyKycDraft>
{
    public async Task<Result<MyKycDraft>> Handle(GetMyKycQuery query, CancellationToken ct)
    {
        if (CollectorAccess.Check(currentUser) is { } error)
            return error;

        var draft = await repository.GetCollectorDraftAsync(currentUser.Id, ct);
        if (draft is null)
            return Error.NotFound("kyc.case_not_found", "The KYC case was not found.");

        return draft;
    }
}
