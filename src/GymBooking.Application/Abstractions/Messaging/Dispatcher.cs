using GymBooking.Domain.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>
/// Реалізація диспетчера на контейнері залежностей. Уся «магія» MediatR зводиться
/// до одного виклику GetRequiredService: контейнер уже знає, який обробник
/// і які декоратори зареєстровано для кожного типу повідомлення.
/// </summary>
public sealed class Dispatcher(IServiceProvider services) : IDispatcher
{
    public Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand =>
        services.GetRequiredService<ICommandHandler<TCommand>>().HandleAsync(command, cancellationToken);

    public Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult> =>
        services.GetRequiredService<ICommandHandler<TCommand, TResult>>().HandleAsync(command, cancellationToken);

    public Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult> =>
        services.GetRequiredService<IQueryHandler<TQuery, TResult>>().HandleAsync(query, cancellationToken);
}
