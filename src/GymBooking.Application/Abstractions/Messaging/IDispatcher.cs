using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>
/// Диспетчер: одна точка входу для ViewModel. Він знаходить у контейнері обробник
/// за типом повідомлення разом з усіма декораторами. Типи вказуються явно,
/// бо так диспетчер обходиться без рефлексії і сумісний з trimming у MAUI (лекція 7).
/// </summary>
public interface IDispatcher
{
    Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand;

    Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult>;

    Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult>;
}
