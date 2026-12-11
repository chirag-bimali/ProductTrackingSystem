using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Users.Commands.CreateLocalAdmin;

[RequirePermission(Permissions.LocalAdmin.Create)]
public record CreateLocalAdminCommand(
    string FirstName,
    string LastName,
    string Contact,
    string Email,
    string Password,
    int MunicipalityId
) : ICommand<Guid>;
