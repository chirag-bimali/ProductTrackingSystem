using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Authentication.Commands.Register;

[PublicAccess]
public record RegisterCommand(
    string NameEn,
    string NameNp,
    string Contact,
    string Email,
    string Password,
    string Role
) : ICommand<RegisterResult>;

public record RegisterResult(Guid UserId);
