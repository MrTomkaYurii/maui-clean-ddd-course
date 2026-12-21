using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Presentation.Services;

/// <summary>
/// Те саме, що <see cref="IDispatcher"/>, але кожне повідомлення виконується у власній області
/// залежностей, тобто з власним DbContext (лекція 6, розділ про час життя). ViewModel живе стільки,
/// скільки відкритий екран, а контекст бази має жити одну операцію.
/// </summary>
public interface ISender
{
    Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand;

    Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult>;

    Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult>;
}
