using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Security;
using PTS.Application.Authorization;

namespace PTS.Application.Abstractions.Behaviours.Common;

internal sealed class RequestAuthentication<TRequest, TResponse>(IAuthenticatedCurrentUser authenticatedCurrentUser)
    where TRequest : IRequest<TResponse>
{
    private static readonly bool RequiresNoAuthentication = typeof(TRequest).IsDefined(
        typeof(PublicAccessAttribute),
        inherit: false
    );

    public bool IsAuthenticated() => RequiresNoAuthentication || authenticatedCurrentUser.HasCompleteIdentity;
}
