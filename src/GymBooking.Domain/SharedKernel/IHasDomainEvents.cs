namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Неузагальнений доступ до подій агрегата. Одиниця роботи EF Core бачить у трекері змін
/// записи різних типів (<c>ClassSession</c>, <c>Membership</c>, ...) і не може звернутися до
/// узагальненого <see cref="AggregateRoot{TId}"/> без рефлексії. Цей інтерфейс дає їй один тип
/// для всіх коренів агрегатів (лекція 3, розділ 3.16).
/// </summary>
public interface IHasDomainEvents
{
    IReadOnlyCollection<IDomainEvent> DomainEvents { get; }

    void ClearDomainEvents();
}
