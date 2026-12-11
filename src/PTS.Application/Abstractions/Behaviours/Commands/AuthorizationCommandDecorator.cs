using PTS.Application.Authorization;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Response;

namespace PTS.Application.Abstractions.Behaviours.Commands;

internal sealed class AuthorizationCommandDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    AuthorizationService authorization
) : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public async Task<Result<TResponse>> Handle(TCommand command, CancellationToken ct)
    {
        var error = await authorization.AuthorizeAsync(command, ct);

        if (error is not null)
            return error;

        return await inner.Handle(command, ct);
    }
}
