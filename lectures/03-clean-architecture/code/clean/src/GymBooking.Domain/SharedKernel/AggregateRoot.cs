namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Корінь агрегата: єдина точка входу до агрегата і межа його узгодженості.
/// Корінь накопичує доменні події; хто їх забирає і передає далі, вирішує код поза моделлю.
/// </summary>
public abstract class AggregateRoot<TId> : Entity<TId>
    where TId : struct, IEquatable<TId>
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AggregateRoot(TId id) : base(id)
    {
    }

    /// <summary>Події, що виникли від створення або останнього очищення.</summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>Викликають після того, як події передано далі.</summary>
    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void Raise(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
}
