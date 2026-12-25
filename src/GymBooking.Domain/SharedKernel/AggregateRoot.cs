namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Корінь агрегата: єдина точка входу до агрегата і межа його узгодженості.
/// Корінь накопичує доменні події, а шар Application забирає їх після збереження
/// і передає диспетчеру (лекція 3, розділ 3.16).
/// </summary>
public abstract class AggregateRoot<TId> : Entity<TId>, IHasDomainEvents
    where TId : struct, IEquatable<TId>
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AggregateRoot(TId id) : base(id)
    {
    }

    /// <summary>Події, що виникли з моменту завантаження агрегата.</summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>Викликає одиниця роботи після передачі подій диспетчеру.</summary>
    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
}
