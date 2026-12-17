using Microsoft.Extensions.Localization;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Abstractions.Security;
using PTS.Application.Common.Localization.Roles;
using PTS.Application.Common.Localization.Shared;
using PTS.Application.Common.Localization.Users;
using PTS.Application.Common.Response;
using PTS.Domain.Entities.Identities;

namespace PTS.Application.Features.Authentication.Commands.Register;

public class RegisterCommandHandler(
    IUserRepository users,
    IRoleRepository roles,
    IPasswordHasher hasher,
    IStringLocalizer<RoleResource> roleLocalizer,
    IStringLocalizer<UserResource> userLocalizer,
    IStringLocalizer<SharedResource> sharedLocalizer
) : ICommandHandler<RegisterCommand, RegisterResult>
{
    public async Task<Result<RegisterResult>> Handle(RegisterCommand request, CancellationToken ct)
    {
        var role = await roles.GetByNameAsync(request.Role, ct);
        if (role is null)
            return Error.NotFound("role.not_found", roleLocalizer["RoleNotFound", request.Role]);

        var user = new User(
            nameEn: request.NameEn.Trim(),
            nameNp: request.NameNp.Trim(),
            contact: request.Contact.Trim(),
            email: request.Email.Trim().ToLowerInvariant(),
            passwordHash: hasher.Hash(request.Password)
        );
        user.AssignRole(role);

        if (await users.RegisterAsync(user, ct) is { } conflict)
        {
            var message =
                conflict == RegistrationConflict.Email
                    ? userLocalizer["EmailAlreadyRegistered"]
                    : userLocalizer["ContactAlreadyRegistered"];
            return Error.Validation(
                "Validation.Failed",
                sharedLocalizer["ValidationErrors"],
                new Dictionary<string, string[]> { [conflict.ToString()] = [message] }
            );
        }

        return new RegisterResult(user.Id);
    }
}
