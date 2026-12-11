using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Security;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Authentication.Commands.Login;

[PublicAccess]
public record LoginCommand(string? Email, string? Contact, string Password)
    : ICommand<GeneratedToken>;
