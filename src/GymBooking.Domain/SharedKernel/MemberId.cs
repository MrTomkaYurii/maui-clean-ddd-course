namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Ідентифікатор клієнта — єдиний тип спільного ядра (ADR-0005; docs/design/04-context-map.md, зв'язок 5).
/// Його знають і Розклад, і Абонементи; усе інше про клієнта належить кожному контексту окремо.
/// </summary>
public readonly record struct MemberId(Guid Value)
{
    public static MemberId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
