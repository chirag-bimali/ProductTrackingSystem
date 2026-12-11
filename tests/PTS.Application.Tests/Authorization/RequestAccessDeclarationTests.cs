using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;
using Xunit;

namespace PTS.Application.Tests.Authorization;

public sealed class RequestAccessDeclarationTests
{
    [Fact]
    public void Every_application_request_declares_one_valid_access_level()
    {
        var invalid = typeof(IDispatcher)
            .Assembly.GetTypes()
            .Where(type =>
                type is { IsClass: true, IsAbstract: false }
                && type.GetInterfaces()
                    .Any(contract =>
                        contract.IsGenericType
                        && contract.GetGenericTypeDefinition() == typeof(IRequest<>)
                    )
            )
            .Where(type => !new AccessDeclaration(type).IsValid)
            .Select(type => type.FullName);
        Assert.Empty(invalid);
    }
}
