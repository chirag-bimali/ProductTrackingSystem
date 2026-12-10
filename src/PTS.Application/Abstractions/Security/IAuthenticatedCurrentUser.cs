namespace PTS.Application.Abstractions.Security;

public interface IAuthenticatedCurrentUser
{
    bool HasCompleteIdentity { get; }
    Guid Id { get; }
    string Email { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsInRole(string role);
}
