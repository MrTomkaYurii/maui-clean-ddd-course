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

    public IReadOnlyCollection<Guid> ConsumedBookings => _consumedBookings;

    /// <summary>
    /// Оформити абонемент. Правило BR-10 «абонементи клієнта не перетинаються» охоплює
    /// кілька агрегатів, тому його перевіряє сценарій перед викликом.
    /// </summary>
    public static Membership Purchase(MemberId memberId, MembershipPlan plan, DateOnly startDate)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var validity = DateRange.StartingOn(startDate, plan.DurationDays);
        var membership = new Membership(MembershipId.New(), memberId, plan, validity);
        membership.Raise(new MembershipPurchased(
            membership.Id, memberId, plan.Name, plan.Visits, validity.Start, validity.End));
        return membership;
    }

    public bool IsValidOn(DateOnly date) => !IsExpired && Validity.Contains(date);

    public bool IsFrozenOn(DateOnly date) => FreezePeriod?.Contains(date) == true;

    /// <summary>Відповідь на питання Розкладу: чи можна відвідати заняття в цю дату (BR-07).</summary>
    public bool CanAttendOn(DateOnly date) => IsValidOn(date) && !IsFrozenOn(date) && !IsExhausted;

    /// <summary>
    /// Списати візит за запис (P2). Ідемпотентний: повторний виклик з тим самим записом
    /// повертає false і нічого не змінює (I3, BR-08).
    /// </summary>
    public bool ConsumeVisit(Guid bookingReference, DateOnly visitDate)
    {
        if (_consumedBookings.Contains(bookingReference))
        {
            return false;
        }

        if (!IsValidOn(visitDate))
        {
            throw new DomainException($"Абонемент не чинний на {visitDate:dd.MM.yyyy}.", "BR-07");
        }

        if (IsFrozenOn(visitDate))
        {
            throw new DomainException($"Абонемент заморожено на {visitDate:dd.MM.yyyy}.", "BR-07");
        }

        if (IsExhausted)
        {
            throw new DomainException("Візити за абонементом вичерпано.", "I2");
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
    public void Freeze(DateRange period, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(period);

        if (FreezePeriod is not null)
        {
            throw new DomainException("Абонемент можна заморозити лише один раз за строк дії.", "BR-09");
        }

        if (period.Days > MaxFreezeDays)
        {
            throw new DomainException($"Заморозка триває не довше {MaxFreezeDays} днів.", "BR-09");
        }

        if (IsExpired || today > Validity.End)
        {
            throw new DomainException("Прострочений абонемент заморозити не можна.", "BR-09");
        }

        if (IsExhausted)
        {
            throw new DomainException("Вичерпаний абонемент заморозити не можна.", "BR-09");
        }

        if (period.Start < today || !Validity.Contains(period.Start))
        {
            throw new DomainException(
                "Заморозка має починатися не раніше сьогодні і в межах строку дії абонемента.", "BR-09");
        }

        FreezePeriod = period;
        Validity = Validity.ExtendBy(period.Days);
        Raise(new MembershipFrozen(Id, MemberId, period.Start, period.End, Validity.End));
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
