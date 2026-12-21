using GymBooking.Application.Abstractions.Persistence;

namespace GymBooking.Workshop.Step47_Events;

/// <summary>НЕ РОБІТЬ ТАК. Спершу сповіщає слухачів, а вже потім зберігає.</summary>
public sealed class HastyUnitOfWork(
    TinyPublisher publisher, Func<IReadOnlyCollection<IDomainEvent>> takeEvents, Func<Task> save) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await publisher.PublishAsync(takeEvents());
        await save();
    }
}
