using GymBooking.Domain.Scheduling.Events;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Заняття — корінь основного агрегата контексту Розклад.
/// Межа агрегата обрана так, щоб інваріанти I1–I6 перевірялися в одній транзакції:
/// записи і лист очікування належать заняттю, а тренер, зал і клієнт — лише за ідентифікатором.
/// </summary>
public sealed class ClassSession : AggregateRoot<ClassSessionId>
{
    /// <summary>Скасування пізніше за цей проміжок до початку вважається пізнім (BR-04).</summary>
    public static readonly TimeSpan LateCancellationWindow = TimeSpan.FromHours(2);

    /// <summary>Скільки після завершення ще можна відмітити відвідування (I5, BR-12).</summary>
    public static readonly TimeSpan MarkingWindow = TimeSpan.FromHours(24);

    private readonly List<Booking> _bookings = [];
    private readonly List<WaitlistEntry> _waitlist = [];

    private ClassSession(
        ClassSessionId id, SessionTitle title, TrainerId trainerId, HallId hallId, TimeSlot slot, Capacity capacity)
        : base(id)
    {
        Title = title;
        TrainerId = trainerId;
        HallId = hallId;
        Slot = slot;
        Capacity = capacity;
    }

    public SessionTitle Title { get; private set; }

    public TrainerId TrainerId { get; private set; }

    public HallId HallId { get; private set; }

    public TimeSlot Slot { get; private set; }

    public Capacity Capacity { get; private set; }

    public bool IsCancelled { get; private set; }

    public string? CancellationReason { get; private set; }

    /// <summary>Усі записи, включно із закритими: історія потрібна для відмітки й звітів.</summary>
    public IReadOnlyList<Booking> Bookings => _bookings.AsReadOnly();

    /// <summary>Лист очікування в порядку черги: перший елемент переводять першим.</summary>
    public IReadOnlyList<WaitlistEntry> Waitlist => _waitlist.AsReadOnly();

    public DateOnly Date => Slot.Date;

    public int OccupiedPlaces => _bookings.Count(b => b.OccupiesPlace);

    public int FreePlaces => Capacity.Value - OccupiedPlaces;

    /// <summary>
    /// Фабричний метод «Запланувати заняття». Приймає тренера і зал як аргументи, щоб перевірити
    /// умови, які залежать від їхнього стану (тренер активний, BR-14), але зберігає лише ідентифікатори.
    /// Накладки за часом (BR-06) перевіряє доменний сервіс <see cref="ScheduleConflictChecker"/>.
    /// </summary>
    public static ClassSession Schedule(
        SessionTitle title, Trainer trainer, Hall hall, TimeSlot slot, Capacity capacity, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(trainer);
        ArgumentNullException.ThrowIfNull(hall);
        ArgumentNullException.ThrowIfNull(slot);
        ArgumentNullException.ThrowIfNull(capacity);

        if (!trainer.IsActive)
        {
            throw new DomainException($"Тренер {trainer.Name} неактивний, йому не можна призначати заняття.");
        }

        if (capacity.Exceeds(hall.MaxCapacity))
        {
            throw new DomainException(
                $"Місткість заняття {capacity} більша за місткість залу «{hall.Name}» ({hall.MaxCapacity}).", "BR-14");
        }

        if (slot.Start <= now)
        {
            throw new DomainException("Заняття можна запланувати лише на майбутній час.");
        }

        var session = new ClassSession(ClassSessionId.New(), title, trainer.Id, hall.Id, slot, capacity);
        session.Raise(new SessionScheduled(
            session.Id, trainer.Id, hall.Id, slot.Start, slot.Duration, capacity.Value));
        return session;
    }

    /// <summary>Фаза заняття на момент <paramref name="now"/>.</summary>
    public SessionPhase PhaseAt(DateTimeOffset now) =>
        IsCancelled ? SessionPhase.Cancelled
        : now < Slot.Start ? SessionPhase.Scheduled
        : now < Slot.End ? SessionPhase.InProgress
        : SessionPhase.Completed;

    /// <summary>
    /// Записати клієнта. Якщо є місце — запис (I1), якщо ні — лист очікування.
    /// Право на відвідування (BR-07) перевіряє сценарій через шар захисту до виклику цього методу.
    /// </summary>
    public BookingOutcome Book(MemberId memberId, DateTimeOffset now)
    {
        EnsureOpenBeforeStart(now, "Записатися можна лише на заплановане заняття до його початку.", "BR-03");

        if (FindActiveBooking(memberId) is not null || FindWaitlistEntry(memberId) is not null)
        {
            throw new DomainException(
                "Клієнт уже записаний на це заняття або стоїть у листі очікування.", "BR-02");
        }

        if (FreePlaces > 0)
        {
            var booking = Booking.Create(memberId, now);
            _bookings.Add(booking);
            Raise(new MemberBooked(Id, booking.Id, memberId, Slot.Start, now));
            return new BookingOutcome.Booked(booking.Id);
        }

        _waitlist.Add(WaitlistEntry.Create(memberId, now));
        Raise(new MemberWaitlisted(Id, memberId, _waitlist.Count, now));
        return new BookingOutcome.Waitlisted(_waitlist.Count);
    }

    /// <summary>
    /// Скасувати запис клієнта. Пізнє скасування (BR-04) фіксується окремою подією,
    /// бо на неї реагують Абонементи. Звільнене місце одразу отримує перший у листі очікування (I4).
    /// </summary>
    public void CancelBooking(MemberId memberId, DateTimeOffset now)
    {
        EnsureOpenBeforeStart(now, "Скасувати запис можна лише до початку заняття.", "BR-04");

        var booking = FindActiveBooking(memberId)
            ?? throw new DomainException("Клієнт не має активного запису на це заняття.");

        var isLate = Slot.Start - now < LateCancellationWindow;
        booking.Cancel(isLate, now);

        Raise(isLate
            ? new LateCancellationRecorded(Id, booking.Id, memberId, Date, now)
            : new BookingCancelled(Id, booking.Id, memberId, now));

        PromoteFromWaitlist(now);
    }

    /// <summary>Вийти з листа очікування. Подія не потрібна: на це ніхто не реагує.</summary>
    public void LeaveWaitlist(MemberId memberId)
    {
        var entry = FindWaitlistEntry(memberId)
            ?? throw new DomainException("Клієнта немає в листі очікування цього заняття.");
        _waitlist.Remove(entry);
    }

    /// <summary>Відмітити, що записаний клієнт прийшов (I5, BR-12).</summary>
    public void MarkAttendance(MemberId memberId, DateTimeOffset now)
    {
        EnsureWithinMarkingWindow(now, from: Slot.Start);

        var booking = FindActiveBooking(memberId)
            ?? throw new DomainException("Відмітити відвідування можна лише для клієнта з активним записом.");

        booking.MarkAttended(now);
        Raise(new AttendanceMarked(Id, booking.Id, memberId, Date, now));
    }

    /// <summary>Зафіксувати неявку вручну: після завершення заняття, у межах вікна відмітки.</summary>
    public void MarkNoShow(MemberId memberId, DateTimeOffset now)
    {
        EnsureWithinMarkingWindow(now, from: Slot.End);

        var booking = FindActiveBooking(memberId)
            ?? throw new DomainException("Зафіксувати неявку можна лише для клієнта з активним записом.");

        booking.MarkNoShow(now);
        Raise(new NoShowRecorded(Id, booking.Id, memberId, Date, now));
    }

    /// <summary>
    /// Політика P8: коли вікно відмітки минуло, усі невідмічені записи стають неявками.
    /// Команду подає не людина, а час (фонова перевірка, лекція 6).
    /// </summary>
    /// <returns>Кількість зафіксованих неявок.</returns>
    public int RecordNoShowsAfterMarkingWindow(DateTimeOffset now)
    {
        if (IsCancelled || now < Slot.End + MarkingWindow)
        {
            return 0;
        }

        var unmarked = _bookings.Where(b => b.IsActive).ToList();
        foreach (var booking in unmarked)
        {
            booking.MarkNoShow(now);
            Raise(new NoShowRecorded(Id, booking.Id, booking.MemberId, Date, now));
        }

        return unmarked.Count;
    }

    /// <summary>Скасувати заняття студією (BR-11): усі записи скасовуються без списання візитів.</summary>
    public void Cancel(string reason, DateTimeOffset now)
    {
        EnsureOpenBeforeStart(now, "Скасувати можна лише заплановане заняття до його початку.", "BR-11");

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("Вкажіть причину скасування заняття.", "BR-11");
        }

        var affected = new List<MemberId>();
        foreach (var booking in _bookings.Where(b => b.IsActive))
        {
            booking.CancelBySession(now);
            affected.Add(booking.MemberId);
        }

        affected.AddRange(_waitlist.Select(w => w.MemberId));
        _waitlist.Clear();

        IsCancelled = true;
        CancellationReason = reason.Trim();
        Raise(new SessionCancelled(Id, Slot.Start, CancellationReason, affected, now));
    }

    /// <summary>
    /// Перенести заняття на інший час. Накладки з іншими заняттями (BR-06) перевіряє
    /// <see cref="ScheduleConflictChecker"/> у сценарії до виклику цього методу.
    /// </summary>
    public void Reschedule(TimeSlot newSlot, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(newSlot);
        EnsureOpenBeforeStart(now, "Перенести можна лише заплановане заняття до його початку.");

        if (newSlot.Start <= now)
        {
            throw new DomainException("Перенести заняття можна лише на майбутній час.");
        }

        var previousStart = Slot.Start;
        Slot = newSlot;
        var affected = _bookings.Where(b => b.IsActive).Select(b => b.MemberId).ToList();
        Raise(new SessionRescheduled(Id, previousStart, newSlot.Start, affected));
    }

    /// <summary>
    /// Змінити місткість. Не нижче кількості записаних (I6) і не більше місткості залу (BR-14).
    /// Якщо місткість зросла, нові місця одразу отримують ті, хто чекає (I4).
    /// </summary>
    public void ChangeCapacity(Capacity newCapacity, Hall hall, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(newCapacity);
        ArgumentNullException.ThrowIfNull(hall);
        EnsureOpenBeforeStart(now, "Змінити місткість можна лише до початку заняття.");

        if (hall.Id != HallId)
        {
            throw new DomainException("Передано не той зал, у якому проходить заняття.");
        }

        if (newCapacity.Exceeds(hall.MaxCapacity))
        {
            throw new DomainException(
                $"Місткість заняття {newCapacity} більша за місткість залу «{hall.Name}» ({hall.MaxCapacity}).", "BR-14");
        }

        if (newCapacity.Value < OccupiedPlaces)
        {
            throw new DomainException(
                $"Не можна зменшити місткість до {newCapacity}: уже записано {OccupiedPlaces}.", "I6");
        }

        var previous = Capacity;
        Capacity = newCapacity;
        Raise(new SessionCapacityChanged(Id, previous.Value, newCapacity.Value));
        PromoteFromWaitlist(now);
    }

    /// <summary>
    /// Інваріант I4 (колись політика P1): кожне вільне місце отримує перший у черзі
    /// в тій самій операції, що його звільнила.
    /// </summary>
    private void PromoteFromWaitlist(DateTimeOffset now)
    {
        while (_waitlist.Count > 0 && FreePlaces > 0)
        {
            var first = _waitlist[0];
            _waitlist.RemoveAt(0);

            var booking = Booking.Create(first.MemberId, now);
            _bookings.Add(booking);
            Raise(new WaitlistPromoted(Id, booking.Id, first.MemberId, Slot.Start, now));
        }
    }

    private void EnsureOpenBeforeStart(DateTimeOffset now, string message, string? rule = null)
    {
        if (IsCancelled || now >= Slot.Start)
        {
            throw new DomainException(message, rule);
        }
    }

    private void EnsureWithinMarkingWindow(DateTimeOffset now, DateTimeOffset from)
    {
        if (IsCancelled)
        {
            throw new DomainException("Заняття скасовано, відмітки неможливі.", "BR-12");
        }

        if (now < from || now > Slot.End + MarkingWindow)
        {
            throw new DomainException(
                "Відмітку можна зробити лише в межах вікна: від початку заняття до 24 годин після завершення.",
                "BR-12");
        }
    }

    private Booking? FindActiveBooking(MemberId memberId) =>
        _bookings.FirstOrDefault(b => b.IsActive && b.MemberId == memberId);

    private WaitlistEntry? FindWaitlistEntry(MemberId memberId) =>
        _waitlist.FirstOrDefault(w => w.MemberId == memberId);
}
