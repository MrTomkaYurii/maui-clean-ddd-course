using GymBooking.Domain.Scheduling.Events;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Заняття — корінь основного агрегата контексту Розклад.
/// Межа агрегата обрана так, щоб інваріанти I1–I6 перевірялися в одній транзакції:
/// записи і лист очікування належать заняттю, а тренер, зал і клієнт — лише за ідентифікатором.
/// Кожна команда або змінює стан і породжує подію, або повертає помилку і нічого не змінює.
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

    /// <summary>
    /// Конструктор для EF Core. Він лише відновлює (reconstitution) заняття, яке колись створила фабрика
    /// <see cref="Schedule"/>, тому інваріанти тут не перевіряються (лекція 1, розділ 1.19; лекція 2, розділ 2.12).
    /// Закритий модифікатор не дає викликати його ні з якого іншого коду.
    /// </summary>
#pragma warning disable CS8618 // Властивості заповнить EF Core одразу після створення об'єкта.
    private ClassSession() : base(default)
    {
    }
#pragma warning restore CS8618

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
    public static Result<ClassSession> Schedule(
        SessionTitle title, Trainer trainer, Hall hall, TimeSlot slot, Capacity capacity, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(trainer);
        ArgumentNullException.ThrowIfNull(hall);
        ArgumentNullException.ThrowIfNull(slot);
        ArgumentNullException.ThrowIfNull(capacity);

        if (!trainer.IsActive)
        {
            return SchedulingErrors.TrainerInactive;
        }

        if (capacity.Exceeds(hall.MaxCapacity))
        {
            return SchedulingErrors.CapacityExceedsHall;
        }

        if (slot.Start <= now)
        {
            return SchedulingErrors.StartInPast;
        }

        var session = new ClassSession(ClassSessionId.New(), title, trainer.Id, hall.Id, slot, capacity);
        session.Raise(new SessionScheduled(
            session.Id, trainer.Id, hall.Id, slot.Start, slot.Duration, capacity.Value));
        return session;
    }

    /// <summary>Фаза заняття на момент <paramref name="now"/>.</summary>
    public SessionPhase PhaseAt(DateTimeOffset now) => PhaseOf(IsCancelled, Slot, now);

    /// <summary>
    /// Те саме правило без екземпляра агрегата. Ним користуються моделі читання, які отримують
    /// з бази лише кілька колонок заняття (лекція 2, розділ 2.16): правило лишається в домені в одному місці.
    /// </summary>
    public static SessionPhase PhaseOf(bool isCancelled, TimeSlot slot, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(slot);
        return isCancelled ? SessionPhase.Cancelled
            : now < slot.Start ? SessionPhase.Scheduled
            : now < slot.End ? SessionPhase.InProgress
            : SessionPhase.Completed;
    }

    /// <summary>
    /// Записати клієнта. Якщо є місце — запис (I1), якщо ні — лист очікування.
    /// Право на відвідування (BR-07) перевіряє сценарій через шар захисту до виклику цього методу.
    /// </summary>
    public Result<BookingOutcome> Book(MemberId memberId, DateTimeOffset now)
    {
        if (!IsOpenBeforeStart(now))
        {
            return SchedulingErrors.BookingClosed;                 // I3, BR-03
        }

        if (FindActiveBooking(memberId) is not null || FindWaitlistEntry(memberId) is not null)
        {
            return SchedulingErrors.AlreadyBooked;                 // I2, BR-02
        }

        if (FreePlaces > 0)                                        // I1, BR-01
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
    public Result CancelBooking(MemberId memberId, DateTimeOffset now)
    {
        if (!IsOpenBeforeStart(now))
        {
            return SchedulingErrors.CancellationClosed;
        }

        var booking = FindActiveBooking(memberId);
        if (booking is null)
        {
            return SchedulingErrors.NoActiveBooking;
        }

        var isLate = IsLateCancellationAt(now);
        booking.Cancel(isLate, now);

        Raise(isLate
            ? new LateCancellationRecorded(Id, booking.Id, memberId, Date, now, Slot.StartTime)
            : new BookingCancelled(Id, booking.Id, memberId, now));

        PromoteFromWaitlist(now);
        return Result.Success();
    }

    /// <summary>
    /// Чи буде скасування в момент <paramref name="now"/> пізнім (BR-04). Правило живе тут,
    /// а екран лише показує попередження за результатом запиту, не рахуючи години сам.
    /// </summary>
    public bool IsLateCancellationAt(DateTimeOffset now) => Slot.Start - now < LateCancellationWindow;

    /// <summary>Вийти з листа очікування. Подія не потрібна: на це ніхто не реагує.</summary>
    public Result LeaveWaitlist(MemberId memberId)
    {
        var entry = FindWaitlistEntry(memberId);
        if (entry is null)
        {
            return SchedulingErrors.NotOnWaitlist;
        }

        _waitlist.Remove(entry);
        return Result.Success();
    }

    /// <summary>Відмітити, що записаний клієнт прийшов (I5, BR-12).</summary>
    public Result MarkAttendance(MemberId memberId, DateTimeOffset now)
    {
        if (!IsWithinMarkingWindow(now, from: Slot.Start))
        {
            return SchedulingErrors.OutsideMarkingWindow;
        }

        var booking = FindActiveBooking(memberId);
        if (booking is null)
        {
            return SchedulingErrors.NoActiveBooking;
        }

        booking.MarkAttended(now);
        Raise(new AttendanceMarked(Id, booking.Id, memberId, Date, now, Slot.StartTime));
        return Result.Success();
    }

    /// <summary>Зафіксувати неявку вручну: після завершення заняття, у межах вікна відмітки.</summary>
    public Result MarkNoShow(MemberId memberId, DateTimeOffset now)
    {
        if (!IsWithinMarkingWindow(now, from: Slot.End))
        {
            return SchedulingErrors.OutsideMarkingWindow;
        }

        var booking = FindActiveBooking(memberId);
        if (booking is null)
        {
            return SchedulingErrors.NoActiveBooking;
        }

        booking.MarkNoShow(now);
        Raise(new NoShowRecorded(Id, booking.Id, memberId, Date, now, Slot.StartTime));
        return Result.Success();
    }

    /// <summary>
    /// Політика P8: коли вікно відмітки минуло, усі невідмічені записи стають неявками.
    /// Команду подає не людина, а час (фонова перевірка, лекція 3, розділ 3.14).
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
            Raise(new NoShowRecorded(Id, booking.Id, booking.MemberId, Date, now, Slot.StartTime));
        }

        return unmarked.Count;
    }

    /// <summary>Скасувати заняття студією (BR-11): усі записи скасовуються без списання візитів.</summary>
    public Result Cancel(string? reason, DateTimeOffset now)
    {
        if (!IsOpenBeforeStart(now))
        {
            return SchedulingErrors.SessionNotChangeable;
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return SchedulingErrors.ReasonRequired;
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
        return Result.Success();
    }

    /// <summary>
    /// Перенести заняття на інший час. Накладки з іншими заняттями (BR-06) перевіряє
    /// <see cref="ScheduleConflictChecker"/> у сценарії до виклику цього методу.
    /// </summary>
    public Result Reschedule(TimeSlot newSlot, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(newSlot);

        if (!IsOpenBeforeStart(now))
        {
            return SchedulingErrors.SessionNotChangeable;
        }

        if (newSlot.Start <= now)
        {
            return SchedulingErrors.StartInPast;
        }

        var previousStart = Slot.Start;
        Slot = newSlot;
        var affected = _bookings.Where(b => b.IsActive).Select(b => b.MemberId).ToList();
        Raise(new SessionRescheduled(Id, previousStart, newSlot.Start, affected));
        return Result.Success();
    }

    /// <summary>
    /// Змінити місткість. Не нижче кількості записаних (I6) і не більше місткості залу (BR-14).
    /// Якщо місткість зросла, нові місця одразу отримують ті, хто чекає (I4).
    /// </summary>
    public Result ChangeCapacity(Capacity newCapacity, Hall hall, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(newCapacity);
        ArgumentNullException.ThrowIfNull(hall);

        if (!IsOpenBeforeStart(now))
        {
            return SchedulingErrors.SessionNotChangeable;
        }

        if (hall.Id != HallId)
        {
            return SchedulingErrors.WrongHall;
        }

        if (newCapacity.Exceeds(hall.MaxCapacity))
        {
            return SchedulingErrors.CapacityExceedsHall;
        }

        if (newCapacity.Value < OccupiedPlaces)
        {
            return SchedulingErrors.CapacityBelowBooked;
        }

        var previous = Capacity;
        Capacity = newCapacity;
        Raise(new SessionCapacityChanged(Id, previous.Value, newCapacity.Value));
        PromoteFromWaitlist(now);
        return Result.Success();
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

    private bool IsOpenBeforeStart(DateTimeOffset now) => !IsCancelled && now < Slot.Start;

    private bool IsWithinMarkingWindow(DateTimeOffset now, DateTimeOffset from) =>
        !IsCancelled && now >= from && now <= Slot.End + MarkingWindow;

    private Booking? FindActiveBooking(MemberId memberId) =>
        _bookings.FirstOrDefault(b => b.IsActive && b.MemberId == memberId);

    private WaitlistEntry? FindWaitlistEntry(MemberId memberId) =>
        _waitlist.FirstOrDefault(w => w.MemberId == memberId);
}
