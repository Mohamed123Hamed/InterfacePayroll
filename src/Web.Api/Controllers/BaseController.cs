using Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Web.Api.Controllers;

[ApiController]
public abstract class BaseController(IServiceProvider serviceProvider) : ControllerBase
{
    protected ICommandHandler<TCommand> GetCommandHandler<TCommand>()
        where TCommand : ICommand =>
        serviceProvider.GetRequiredService<ICommandHandler<TCommand>>();

    protected ICommandHandler<TCommand, TResponse> GetCommandHandler<TCommand, TResponse>()
        where TCommand : ICommand<TResponse> =>
        serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>();

    protected IQueryHandler<TQuery, TResponse> GetQueryHandler<TQuery, TResponse>()
        where TQuery : IQuery<TResponse> =>
        serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
}
