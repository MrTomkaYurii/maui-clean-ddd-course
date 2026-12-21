namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Сутність: об'єкт, який розрізняють за ідентичністю, а не за значеннями властивостей.
/// Два записи з однаковими полями, але різними ідентифікаторами — різні записи.
/// </summary>
/// <typeparam name="TId">Тип ідентифікатора; у курсі це завжди value object (record struct).</typeparam>
public abstract class Entity<TId> : IEquatable<Entity<TId>>
    where TId : struct, IEquatable<TId>
{
    protected Entity(TId id) => Id = id;

    public TId Id { get; }

    public bool Equals(Entity<TId>? other) =>
        other is not null && other.GetType() == GetType() && other.Id.Equals(Id);

    public override bool Equals(object? obj) => Equals(obj as Entity<TId>);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(Entity<TId>? left, Entity<TId>? right) => Equals(left, right);

    public static bool operator !=(Entity<TId>? left, Entity<TId>? right) => !Equals(left, right);
}
