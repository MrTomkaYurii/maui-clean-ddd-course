using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using GymBooking.Domain.Membership.Events;
using GymBooking.Domain.Scheduling.Events;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Infrastructure.Persistence.Outbox;

/// <summary>
/// Серіалізація доменних подій для outbox без рефлексії. Генератор System.Text.Json створює
/// код для кожного типу ще під час компіляції, тож серіалізація переживе trimming у MAUI (лекція 7, розділ 7.8).
/// Ціна — явний перелік подій: нову подію треба додати і сюди, інакше тест
/// <c>Every_domain_event_can_go_through_the_outbox</c> нагадає про це.
/// </summary>
[JsonSerializable(typeof(HallAdded))]
[JsonSerializable(typeof(TrainerAdded))]
[JsonSerializable(typeof(SessionScheduled))]
[JsonSerializable(typeof(SessionRescheduled))]
[JsonSerializable(typeof(SessionCapacityChanged))]
[JsonSerializable(typeof(SessionCancelled))]
[JsonSerializable(typeof(MemberBooked))]
[JsonSerializable(typeof(MemberWaitlisted))]
[JsonSerializable(typeof(BookingCancelled))]
[JsonSerializable(typeof(LateCancellationRecorded))]
[JsonSerializable(typeof(WaitlistPromoted))]
[JsonSerializable(typeof(AttendanceMarked))]
[JsonSerializable(typeof(NoShowRecorded))]
[JsonSerializable(typeof(MemberRegistered))]
[JsonSerializable(typeof(MembershipPurchased))]
[JsonSerializable(typeof(VisitConsumed))]
[JsonSerializable(typeof(VisitsExhausted))]
[JsonSerializable(typeof(MembershipFrozen))]
[JsonSerializable(typeof(MembershipExpired))]
internal sealed partial class OutboxJsonContext : JsonSerializerContext;

/// <summary>Перетворює подію на пару «назва типу + JSON» і назад.</summary>
public static class OutboxSerializer
{
    // Той самий перелік, що й в атрибутах вище: typeof тримає типи від видалення під час trimming.
    private static readonly Type[] EventTypes =
    [
        typeof(HallAdded), typeof(TrainerAdded), typeof(SessionScheduled), typeof(SessionRescheduled),
        typeof(SessionCapacityChanged), typeof(SessionCancelled), typeof(MemberBooked), typeof(MemberWaitlisted),
        typeof(BookingCancelled), typeof(LateCancellationRecorded), typeof(WaitlistPromoted),
        typeof(AttendanceMarked), typeof(NoShowRecorded), typeof(MemberRegistered), typeof(MembershipPurchased),
        typeof(VisitConsumed), typeof(VisitsExhausted), typeof(MembershipFrozen), typeof(MembershipExpired),
    ];

    private static readonly Dictionary<string, JsonTypeInfo> ByName = EventTypes.ToDictionary(
        t => t.Name,
        t => OutboxJsonContext.Default.GetTypeInfo(t)
            ?? throw new InvalidOperationException($"Немає метаданих JSON для {t.Name}."),
        StringComparer.Ordinal);

    /// <summary>Назви всіх подій, які вміє зберігати outbox.</summary>
    public static IReadOnlyCollection<string> KnownTypes => ByName.Keys;

    public static (string Type, string Payload) Serialize(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var name = domainEvent.GetType().Name;
        if (!ByName.TryGetValue(name, out var info))
        {
            throw new InvalidOperationException($"Подію {name} не зареєстровано в OutboxJsonContext.");
        }

        return (name, JsonSerializer.Serialize(domainEvent, info));
    }

    public static IDomainEvent Deserialize(string type, string payload)
    {
        if (!ByName.TryGetValue(type, out var info))
        {
            throw new InvalidOperationException($"Невідомий тип події в outbox: {type}.");
        }

        return (IDomainEvent)(JsonSerializer.Deserialize(payload, info)
            ?? throw new InvalidOperationException($"Порожній вміст події {type}."));
    }
}
