using PTS.Application.Abstractions.Security;

namespace PTS.Application.Common.Security;

internal sealed class AuthenticatedCurrentUser : IAuthenticatedCurrentUser
{
    private sealed record Identity(Guid Id, string Email);

    private readonly ICurrentUser currentUser;
    private readonly Identity? identity;

    public AuthenticatedCurrentUser(ICurrentUser currentUser)
    {
        this.currentUser = currentUser;
        var email = currentUser.Email;
        if (
            currentUser.IsAuthenticated
            && currentUser.Id is Guid id
            && !string.IsNullOrWhiteSpace(email)
        )
            identity = new Identity(id, email);
    }

    public bool HasCompleteIdentity => identity is not null;

    private Identity RequiredIdentity =>
        identity
        ?? throw new InvalidOperationException(
            "This request requires an authenticated user ID and email."
        );

    public Guid Id => RequiredIdentity.Id;
    public string Email => RequiredIdentity.Email;
    public IReadOnlyCollection<string> Roles => currentUser.Roles;

    public bool IsInRole(string role) => currentUser.IsInRole(role);
}
