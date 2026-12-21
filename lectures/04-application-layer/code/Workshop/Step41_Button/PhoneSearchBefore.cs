namespace GymBooking.Workshop.Step41_Button;

/// <summary>Другий екран: клієнта знайшли за телефоном і записують тут же.</summary>
public sealed class PhoneSearchBefore(Studio studio, TimeProvider time)
{
    public string Message { get; private set; } = "";

    public void Book(Guid sessionId, Guid memberId)
    {
        var session = studio.Sessions.Find(s => s.Id.Value == sessionId);
        if (session is null)
        {
            Message = "Немає такого заняття.";
            return;
        }

        var outcome = session.Book(new MemberId(memberId), time.GetUtcNow());
        Message = outcome.IsFailure ? outcome.Error.Message : "Готово.";
    }
}
