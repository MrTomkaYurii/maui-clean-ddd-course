namespace GymBooking.Application.Abstractions.Persistence;

/// <summary>
/// Одиниця роботи (Unit of Work): фіксує всі зміни сценарію однією транзакцією.
/// Після успішної фіксації реалізація забирає доменні події зі змінених агрегатів
/// і передає їх <see cref="Events.IDomainEventPublisher"/>. Реалізація на EF Core — <c>EfUnitOfWork</c> (лекція 2, розділ 2.15).
/// </summary>
public interface IUnitOfWork
{
    /// <exception cref="ConcurrencyConflictException">Агрегат змінили паралельно після завантаження.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
