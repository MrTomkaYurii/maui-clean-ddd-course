using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Abstractions.Events;

/// <summary>
/// Неузагальнена обгортка над обробником. Контейнер тримає список таких обгорток,
/// і публікатор просто обходить його: без MakeGenericType і без рефлексії.
/// </summary>
public interface IDomainEventSubscription
{
    bool CanHandle(IDomainEvent domainEvent);

    Task<Result> HandleAsync(IDomainEvent domainEvent, CancellationToken cancellationToken);
}

/// <summary>Підписка конкретного обробника на конкретний тип події.</summary>
public sealed class DomainEventSubscription<TEvent>(IDomainEventHandler<TEvent> handler) : IDomainEventSubscription
    where TEvent : IDomainEvent
{
    public bool CanHandle(IDomainEvent domainEvent) => domainEvent is TEvent;

    public Task<Result> HandleAsync(IDomainEvent domainEvent, CancellationToken cancellationToken) =>
        handler.HandleAsync((TEvent)domainEvent, cancellationToken);
}

/// <summary>
/// Публікатор у межах процесу: послідовно викликає всі підписки на кожну подію.
/// Помилка одного обробника не зупиняє інших: кожна реакція — окрема транзакція.
/// </summary>
public sealed class DomainEventPublisher(IEnumerable<IDomainEventSubscription> subscriptions) : IDomainEventPublisher
{
    public async Task<IReadOnlyList<Error>> PublishAsync(
        IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvents);

        var errors = new List<Error>();
        foreach (var domainEvent in domainEvents)
        {
            foreach (var subscription in subscriptions.Where(s => s.CanHandle(domainEvent)))
            {
                var result = await subscription.HandleAsync(domainEvent, cancellationToken);
                if (result.IsFailure)
                {
                    errors.Add(result.Error);
                }
            }
        }

        return errors;
    }
}
