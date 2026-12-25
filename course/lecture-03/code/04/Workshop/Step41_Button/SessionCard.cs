namespace GymBooking.Workshop.Step41_Button;

/// <summary>Та сама картка після виділення сценарію: лише запитати й показати.</summary>
public sealed class SessionCard(BookSessionHandler bookSession)
{
    public string Message { get; private set; } = "";

    public void Book(Guid sessionId, Guid memberId)
    {
        var result = bookSession.Handle(sessionId, memberId);
        Message = result.IsFailure ? result.Error.Message : Describe(result.Value);
    }

    private static string Describe(BookingOutcome outcome) => outcome switch
    {
        BookingOutcome.Waitlisted w => $"Черга, місце {w.Position}.",
        _ => "Записано.",
    };
}
