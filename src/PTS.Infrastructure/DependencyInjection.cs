using System.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PTS.Application.Abstractions.FileStorage;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Abstractions.Security;
using PTS.Infrastructure.FileStorage;
using PTS.Infrastructure.Persistence;
using PTS.Infrastructure.Persistence.Repositories;
using PTS.Infrastructure.Persistence.Seedings;
using PTS.Infrastructure.Security;
using SE.Application.Abstractions.Security;

namespace PTS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddSeeders();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserRoleRepository, UserRoleRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<ILocationRepository, LocationRepository>();
        services.AddScoped<ILocalAdminRepository, LocalAdminRepository>();
        services.AddScoped<IUnitCategoryRepository, UnitCategoryRepository>();
        services.AddScoped<IUnitRepository, UnitRepository>();
        services.AddScoped<IMaterialCategoryRepository, MaterialCategoryRepository>();
        services.AddScoped<IMaterialRepository, MaterialRepository>();
        services.AddScoped<IKycSubmissionRepository, KycSubmissionRepository>();

        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPermissionService, PermissionService>();

        // services.AddScoped<DbSeeder>();

        services.AddScoped<IProductRepository, ProductRepository>();

        return services;
    }

    public static IServiceCollection AddKycStorage(this IServiceCollection services, string? rootPath, string contentRootPath, string? webRootPath)
    {
        return services.AddSingleton<IKycFileStorage>(provider => new LocalKycFileStorage(
            rootPath, contentRootPath, webRootPath, provider.GetRequiredService<ILogger<LocalKycFileStorage>>()));
    }
}
