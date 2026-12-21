namespace GymBooking.Workshop.Step41_Button;

/// <summary>Картка заняття. Кнопка «Записати» робить усе сама.</summary>
public sealed class SessionCardBefore(Studio studio, TimeProvider time)
{
    public string Message { get; private set; } = "";

    public void Book(Guid sessionId, Guid memberId)
    {
        var session = studio.Sessions.Find(s => s.Id.Value == sessionId);
        if (session is null)
        {
            Message = "Заняття не знайдено.";
            return;
        }

        var member = new MemberId(memberId);
        if (!studio.Memberships.Any(m => m.MemberId == member && m.CanAttendOn(session.Date)))
        {
            Message = "У клієнта немає чинного абонемента на дату заняття.";
            return;
        }

        var outcome = session.Book(member, time.GetUtcNow());
        Message = outcome.IsFailure
            ? outcome.Error.Message
            : outcome.Value is BookingOutcome.Waitlisted w ? $"Черга, місце {w.Position}." : "Записано.";
    }
}
