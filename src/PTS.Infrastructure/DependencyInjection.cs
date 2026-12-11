using System.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Abstractions.Security;
using PTS.Infrastructure.Persistence;
using PTS.Infrastructure.Persistence.Repositories;
using PTS.Infrastructure.Persistence.Seedings;
using PTS.Infrastructure.Security;
using PTS.Infrastructure.Storage;
using PTS.Application.Abstractions.Storage;

namespace PTS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString)
            .ReplaceService<Microsoft.EntityFrameworkCore.Migrations.IMigrationsSqlGenerator,
                KycHistoryMigrationsSqlGenerator>());
        services.AddSeeders();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<PTS.Application.Features.Kyc.Queries.GetMyBusiness.IApprovedBusinessReader, ApprovedBusinessReader>();
        services.AddScoped<PTS.Application.Features.Kyc.Queries.GetKycLocations.IKycLocationReader, KycLocationReader>();
        services.AddScoped<IKycDraftRepository, KycDraftRepository>();
        services.AddScoped<IKycSubmissionRepository, KycSubmissionRepository>();
        services.AddScoped<IKycReviewReader, KycReviewReader>();
        services.AddScoped<IKycReviewWriter, KycReviewWriter>();
        services.AddSingleton<IPrivateFileStore, LocalPrivateFileStore>();
        services.AddScoped<IKycDocumentWriter, KycDocumentWriter>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserRoleRepository, UserRoleRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<ILocationRepository, LocationRepository>();
        services.AddScoped<ILocalAdminRepository, LocalAdminRepository>();
        services.AddScoped<IUnitCategoryRepository, UnitCategoryRepository>();
        services.AddScoped<IUnitRepository, UnitRepository>();
        services.AddScoped<IMaterialCategoryRepository, MaterialCategoryRepository>();
        services.AddScoped<IMaterialRepository, MaterialRepository>();

        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();

        // services.AddScoped<DbSeeder>();

        // services.AddScoped<IProductRepository, ProductRepository>();

        return services;
    }
}
