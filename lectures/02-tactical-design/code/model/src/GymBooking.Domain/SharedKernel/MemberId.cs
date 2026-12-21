namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Ідентифікатор клієнта — єдиний тип спільного ядра.
/// Його знають і Розклад, і Абонементи; усе інше про клієнта належить кожному контексту окремо.
/// </summary>
public readonly record struct MemberId(Guid Value)
{
    public static MemberId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
