using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Abstractions.Messaging;

/// <summary>
/// Диспетчер: одна точка входу для ViewModel. Екран знає повідомлення і тип відповіді,
/// а обробник знаходить MediatR, провівши повідомлення крізь поведінки конвеєра (лекція 3, розділ 3.15).
/// Самої бібліотеки за цим інтерфейсом не видно.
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
