using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Abstractions.Events;

/// <summary>Передає події всім зареєстрованим обробникам.</summary>
public interface IDomainEventPublisher
{
    /// <returns>Помилки обробників. Порожній список означає, що всі обробники відпрацювали успішно.</returns>
    Task<IReadOnlyList<Error>> PublishAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}
