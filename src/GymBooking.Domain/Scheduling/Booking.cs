using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// Запис клієнта на заняття — дочірня сутність агрегата <see cref="ClassSession"/>.
/// Конструктор і методи зміни стану мають модифікатор internal: змінити запис можна лише
/// через корінь агрегата, який перевіряє інваріанти всього заняття.
/// </summary>
public sealed class Booking : Entity<BookingId>
{
    private Booking(BookingId id, MemberId memberId, DateTimeOffset bookedAt) : base(id)
    {
        MemberId = memberId;
        BookedAt = bookedAt;
        Status = BookingStatus.Active;
    }

    public MemberId MemberId { get; }

    public DateTimeOffset BookedAt { get; }

    public BookingStatus Status { get; private set; }

    /// <summary>Коли запис перестав бути активним (скасовано, відмічено, неявка).</summary>
    public DateTimeOffset? ClosedAt { get; private set; }

    public bool IsActive => Status == BookingStatus.Active;

    /// <summary>Чи займає запис місце на занятті (для інваріантів I1 і I6).</summary>
    public bool OccupiesPlace => Status is BookingStatus.Active or BookingStatus.Attended or BookingStatus.NoShow;

    internal static Booking Create(MemberId memberId, DateTimeOffset bookedAt) =>
        new(BookingId.New(), memberId, bookedAt);

    internal void Cancel(bool isLate, DateTimeOffset now) =>
        Close(isLate ? BookingStatus.CancelledLate : BookingStatus.Cancelled, now);

    internal void CancelBySession(DateTimeOffset now) => Close(BookingStatus.CancelledBySession, now);

    internal void MarkAttended(DateTimeOffset now) => Close(BookingStatus.Attended, now);

    internal void MarkNoShow(DateTimeOffset now) => Close(BookingStatus.NoShow, now);

    private void Close(BookingStatus status, DateTimeOffset now)
    {
        // Корінь агрегата викликає цей метод лише для активних записів, тому інше —
        // помилка програміста, а не бізнес-правило: тут доречний виняток, а не Result.
        if (!IsActive)
        {
            throw new InvalidOperationException($"Запис {Id} уже закрито зі станом {Status}.");
        }

        Status = status;
        ClosedAt = now;
    }
}
