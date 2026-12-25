namespace GymBooking.Workshop.Step47_Events;

/// <summary>Слухачі події в найпростішому вигляді: список дій і цикл.</summary>
public sealed class TinyPublisher
{
    private readonly List<Func<IDomainEvent, Task>> _listeners = [];

    public void Subscribe<TEvent>(Func<TEvent, Task> listener)
        where TEvent : IDomainEvent =>
        _listeners.Add(e => e is TEvent mine ? listener(mine) : Task.CompletedTask);

    public async Task PublishAsync(IEnumerable<IDomainEvent> events)
    {
        foreach (var domainEvent in events)
        {
            foreach (var listener in _listeners)
            {
                await listener(domainEvent);
            }
        }
    }
}
