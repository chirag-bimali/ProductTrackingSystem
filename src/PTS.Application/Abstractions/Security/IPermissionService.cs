namespace PTS.Application.Abstractions.Security;

public interface IPermissionService
{
    Task<bool> HasPermissionAsync(Guid userId, string permission, CancellationToken ct);
    Task<IReadOnlyCollection<string>> GetPermissionsAsync(Guid userId, CancellationToken ct);
}
