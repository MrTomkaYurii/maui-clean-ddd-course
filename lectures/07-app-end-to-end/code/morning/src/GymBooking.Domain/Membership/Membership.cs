using System.Collections.ObjectModel;
using GymBooking.Domain.Membership.Events;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Membership;

/// <summary>
/// Абонемент клієнта. Рахує залишок візитів, строк дії і заморозку.
/// Стани «заморожено», «вичерпано», «прострочено» здебільшого обчислюються з даних
/// на конкретну дату, а не зберігаються окремим полем.
/// </summary>
/// <remarks>
/// Тип має ту саму назву, що й простір імен контексту. Усередині GymBooking.Domain.Membership
/// це не заважає, але в просторах імен на кшталт GymBooking.Application.Membership.* компілятор
/// знайде спершу простір імен (помилка CS0118). Лекція 3 пояснює причину і два способи обійти її.
/// </remarks>
public sealed class Membership : AggregateRoot<MembershipId>
{
    public const int MaxFreezeDays = 14;

    // I3 (BR-08): записи, за які вже списано візит. Повторна подія нічого не змінює.
    private readonly HashSet<Guid> _consumedBookings = [];

    private Membership(MembershipId id, MemberId memberId, MembershipPlan plan, DateRange validity) : base(id)
    {
        MemberId = memberId;
        Plan = plan;
        Validity = validity;
        RemainingVisits = plan.Visits;
    }

    /// <summary>Конструктор для EF Core: відновлення абонемента з бази, без перевірок (лекція 5, розділ 1.4).</summary>
#pragma warning disable CS8618 // Властивості заповнить EF Core одразу після створення об'єкта.
    private Membership() : base(default)
    {
    }
#pragma warning restore CS8618

    public MemberId MemberId { get; }

    public MembershipPlan Plan { get; }

    /// <summary>Строк дії; заморозка подовжує його (I5).</summary>
    public DateRange Validity { get; private set; }

    /// <summary>Залишок візитів; null для безлімітного абонемента.</summary>
    public int? RemainingVisits { get; private set; }

    /// <summary>Період заморозки, якщо абонемент заморожували (не більше одного разу за строк).</summary>
    public DateRange? FreezePeriod { get; private set; }

    public bool IsExpired { get; private set; }

    public bool IsExhausted => RemainingVisits == 0;

    /// <summary>
    /// Записи, за які списано візит. Обгортка ReadOnlySet не дає привести колекцію назад до HashSet
    /// і змінити її в обхід ConsumeVisit (лекція 3, розділ 2.4).
    /// </summary>
    public IReadOnlySet<Guid> ConsumedBookings => new ReadOnlySet<Guid>(_consumedBookings);

    /// <summary>
    /// Оформити абонемент. Правило BR-10 «абонементи клієнта не перетинаються» охоплює
    /// кілька агрегатів, тому його перевіряє сценарій перед викликом.
    /// </summary>
    public static Membership Purchase(MemberId memberId, MembershipPlan plan, DateOnly startDate)
    {
        ArgumentNullException.ThrowIfNull(plan);

        // План уже перевірив, що тривалість не менша за 1 день, тож період завжди коректний.
        var validity = DateRange.StartingOn(startDate, plan.DurationDays).Value;
        var membership = new Membership(MembershipId.New(), memberId, plan, validity);
        membership.Raise(new MembershipPurchased(
            membership.Id, memberId, plan.Name, plan.Visits, validity.Start, validity.End));
        return membership;
    }

    public bool IsValidOn(DateOnly date) => !IsExpired && Validity.Contains(date);

    public bool IsFrozenOn(DateOnly date) => FreezePeriod?.Contains(date) == true;

    /// <summary>Відповідь на питання Розкладу: чи можна відвідати заняття в цю дату (BR-07).</summary>
    public bool CanAttendOn(DateOnly date) => IsValidOn(date) && !IsFrozenOn(date) && !IsExhausted;

    /// <summary>Те саме питання з годиною початку (BR-07 і BR-15). Година невідома — перевіряємо лише дату.</summary>
    public bool CanAttendAt(DateOnly date, TimeOnly? start) =>
        CanAttendOn(date) && (start is not TimeOnly time || Plan.AllowsStartAt(time));

    /// <summary>
    /// Списати візит за запис (P2). Ідемпотентний: повторний виклик з тим самим записом
    /// успішний, але нічого не змінює і не породжує подій (I3, BR-08).
    /// </summary>
    /// <returns>Успіх зі значенням true, якщо візит списано зараз; false — якщо його списали раніше.</returns>
    public Result<bool> ConsumeVisit(Guid bookingReference, DateOnly visitDate, TimeOnly? startTime = null)
    {
        if (_consumedBookings.Contains(bookingReference))
        {
            return false;
        }

        if (!IsValidOn(visitDate))
        {
            return MembershipErrors.NotValidOnDate;
        }

        if (IsFrozenOn(visitDate))
        {
            return MembershipErrors.FrozenOnDate;
        }

        if (IsExhausted)
        {
            return MembershipErrors.VisitsExhausted;
        }

        if (startTime is TimeOnly time && !Plan.AllowsStartAt(time))
        {
            return MembershipErrors.OutsidePlanHours;
        }

        _consumedBookings.Add(bookingReference);
        if (RemainingVisits is int remaining)
        {
            RemainingVisits = remaining - 1;
        }

        Raise(new VisitConsumed(Id, MemberId, bookingReference, visitDate, RemainingVisits));
        if (IsExhausted)
        {
            Raise(new VisitsExhausted(Id, MemberId));
        }

        return true;
    }

    /// <summary>
    /// Заморозити абонемент (BR-09): раз за строк, на 1–14 днів, не для простроченого
    /// чи вичерпаного; строк дії подовжується на тривалість заморозки (I4, I5).
    /// </summary>
    public Result Freeze(DateRange period, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(period);

        if (FreezePeriod is not null)
        {
            return MembershipErrors.AlreadyFrozen;
        }

        if (period.Days > MaxFreezeDays)
        {
            return MembershipErrors.FreezeTooLong;
        }

        if (IsExpired || today > Validity.End)
        {
            return MembershipErrors.FreezeExpired;
        }

        if (IsExhausted)
        {
            return MembershipErrors.FreezeExhausted;
        }

        if (period.Start < today || !Validity.Contains(period.Start))
        {
            return MembershipErrors.FreezeStartInvalid;
        }

        FreezePeriod = period;
        Validity = Validity.ExtendBy(period.Days);
        Raise(new MembershipFrozen(Id, MemberId, period.Start, period.End, Validity.End));
        return Result.Success();
    }

    /// <summary>Політика P7: позначити абонемент простроченим, коли минув строк дії.</summary>
    /// <returns>true, якщо абонемент щойно став простроченим.</returns>
    public bool Expire(DateOnly today)
    {
        if (IsExpired || today <= Validity.End)
        {
            return false;
        }

        IsExpired = true;
        Raise(new MembershipExpired(Id, MemberId, Validity.End.AddDays(1)));
        return true;
    }
}
