using GymBooking.Application.Abstractions.Events;
using GymBooking.Application.Abstractions.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Application.Tests.Fakes;

/// <summary>
/// Одиниця роботи в пам'яті. «Фіксація» нічого не пише, але робить те саме, що й справжня
/// після фіксації: забирає події з агрегатів і передає їх публікатору. Публікатор береться
/// з контейнера ліниво, бо обробники подій самі залежать від одиниці роботи.
/// </summary>
public sealed class InMemoryUnitOfWork(InMemoryStore store, IServiceProvider services) : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public List<GymBooking.Domain.SharedKernel.Error> HandlerErrors { get; } = [];

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        var events = store.TakeAllEvents().ToList();
        if (events.Count == 0)
        {
            return;
        }

        var publisher = services.GetRequiredService<IDomainEventPublisher>();
        HandlerErrors.AddRange(await publisher.PublishAsync(events, cancellationToken));
    }
}
