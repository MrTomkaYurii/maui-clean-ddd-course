namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Репозиторій агрегата «Заняття». Інтерфейс належить домену, бо описує колекцію агрегатів
/// мовою домену; реалізацію на EF Core дає шар інфраструктури (лекція 2, розділ 2.15).
/// Репозиторій працює з агрегатом цілком: завантажує корінь разом із записами
/// і листом очікування, а зберігає через одиницю роботи.
/// </summary>
public interface IClassSessionRepository
{
    Task<ClassSession?> GetByIdAsync(ClassSessionId id, CancellationToken cancellationToken = default);

    /// <summary>Заняття, що починаються в напіввідкритому інтервалі [fromInclusive, toExclusive).</summary>
    Task<IReadOnlyList<ClassSession>> ListStartingBetweenAsync(
        DateTimeOffset fromInclusive, DateTimeOffset toExclusive, CancellationToken cancellationToken = default);

    void Add(ClassSession session);
}
