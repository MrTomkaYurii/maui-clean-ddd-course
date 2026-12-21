using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.SharedKernel;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Presentation.Services;

/// <summary>
/// Одна операція — одна область: диспетчер, обробник, репозиторії, одиниця роботи і DbContext
/// створюються для повідомлення і звільняються одразу після нього. Тому дві операції ніколи
/// не ділять трекер змін, і друга бачить у базі все, що зберегла перша.
/// </summary>
public sealed class ScopedSender(IServiceScopeFactory scopes) : ISender
{
    public async Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>().SendAsync(command, cancellationToken);
    }

    public async Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
        where TCommand : ICommand<TResult>
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>()
            .SendAsync<TCommand, TResult>(command, cancellationToken);
    }

    public async Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : IQuery<TResult>
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IDispatcher>()
            .QueryAsync<TQuery, TResult>(query, cancellationToken);
    }
}
