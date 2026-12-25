namespace GymBooking.Client;

/// <summary>
/// Відповіді сервера, для яких немає готового DTO в Application. Клієнт має власні копії:
/// він залежить від вигляду JSON, а не від класів сервера.
/// </summary>
internal sealed record CreatedId(Guid Id);

internal enum BookingStatus
{
    Booked,
    Waitlisted,
}

internal sealed record BookingAnswer(BookingStatus Status, int? Position);

/// <summary>Токен разом із тим, що потрібно екранові: хто увійшов і доки це діє.</summary>
public sealed record AccessToken(
    string Token, DateTimeOffset ExpiresAt, string DisplayName, string Role);

/// <summary>Тіло помилки за RFC 9457; <c>code</c> додає наш сервер.</summary>
internal sealed record Problem(string? Title, string? Detail, string? Code);
