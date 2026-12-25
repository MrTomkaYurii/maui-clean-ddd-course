using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;

namespace GymBooking.Responsive;

/// <summary>
/// Обгортка над ISender: операція йде у фоновий потік, відповідь повертається на екран.
/// ViewModels про неї не знають: вони й далі просять ISender.
/// </summary>
public sealed class BackgroundSender(ISender inner) : ISender
{
    public Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand =>
        Task.Run(() => inner.SendAsync(command, cancellationToken), cancellationToken);

    public Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult> =>
        Task.Run(() => inner.SendAsync<TCommand, TResult>(command, cancellationToken), cancellationToken);

    public Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult> =>
        Task.Run(() => inner.QueryAsync<TQuery, TResult>(query, cancellationToken), cancellationToken);
}
