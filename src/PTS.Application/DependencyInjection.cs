using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using PTS.Application.Abstractions.Behaviours;
using PTS.Application.Abstractions.Behaviours.Commands;
using PTS.Application.Abstractions.Behaviours.Common;
using PTS.Application.Abstractions.Behaviours.Queries;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Security;
using PTS.Application.Authorization;
using PTS.Application.Authorization.Policies.Kyc;
using PTS.Application.Common.Messaging;
using PTS.Application.Common.Security;

namespace PTS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.Scan(scan =>
            scan.FromAssemblies(assembly)
                .AddClasses(c =>
                    c.AssignableTo(typeof(ICommandHandler<,>))
                        .Where(t => !t.IsGenericTypeDefinition)
                )
                .AsImplementedInterfaces()
                .WithScopedLifetime()
                .AddClasses(c =>
                    c.AssignableTo(typeof(IQueryHandler<,>)).Where(t => !t.IsGenericTypeDefinition)
                )
                .AsImplementedInterfaces()
                .WithScopedLifetime()
        );

        // services.Scan(scan =>
        //     scan.FromAssemblies(assembly)
        //         .AddClasses(c =>
        //             c.AssignableTo(typeof(IRequestHandler<,>))
        //                 .Where(t => !t.IsGenericTypeDefinition)
        //         )
        //         .AsImplementedInterfaces()
        //         .WithScopedLifetime()
        // );

        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddScoped<IAuthenticatedCurrentUser, AuthenticatedCurrentUser>();

        services.AddScoped(typeof(RequestValidation<,>));
        services.AddScoped<AuthorizationService>();
        services.AddScoped<PolicyProvider>();

        services.AddPolicy(
            KycPolicyNames.BusinessAccess,
            rules =>
                rules
                    .Require<CurrentUserOwnsApprovedBusiness>()
                    .Require<ReviewerAssignedToApplication>()
        );
        services.AddPolicy(
            KycPolicyNames.ApplicationReview,
            rules => rules.Require<ReviewerAssignedToApplication>()
        );

        services.AddScoped(typeof(RequestAuthentication<,>));

        services.Decorate(typeof(ICommandHandler<,>), typeof(ValidationCommandDecorator<,>));
        services.Decorate(typeof(ICommandHandler<,>), typeof(AuthorizationCommandDecorator<,>));
        services.Decorate(typeof(ICommandHandler<,>), typeof(AuthenticationCommandDecorator<,>));

        services.Decorate(typeof(IQueryHandler<,>), typeof(ValidationQueryDecorator<,>));
        services.Decorate(typeof(IQueryHandler<,>), typeof(AuthorizationQueryDecorator<,>));
        services.Decorate(typeof(IQueryHandler<,>), typeof(AuthenticationQueryDecorator<,>));

        return services;
    }
}
