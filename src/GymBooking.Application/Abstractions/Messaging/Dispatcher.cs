using GymBooking.Domain.SharedKernel;
using MediatR;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>
/// Двері застосунку поверх MediatR. Бібліотека знаходить обробник за типом повідомлення
/// і проводить повідомлення крізь конвеєр поведінок (журнал, валідація). Решта рішення
/// бачить лише IDispatcher, тож заміна бібліотеки змінить один цей клас.
/// </summary>
public sealed class Dispatcher(ISender mediator) : IDispatcher
{
    public Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand => mediator.Send(command, cancellationToken);

    public Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult> => mediator.Send(command, cancellationToken);

    public Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult> => mediator.Send(query, cancellationToken);
}
