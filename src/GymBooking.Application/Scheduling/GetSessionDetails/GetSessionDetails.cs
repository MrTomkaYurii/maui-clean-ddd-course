using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.Ports;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.GetSessionDetails;

/// <summary>Деталі заняття: записи і лист очікування з іменами клієнтів.</summary>
public sealed record GetSessionDetails(Guid SessionId) : IQuery<SessionDetailsDto>;

/// <summary>
/// Стан запису для екрана. Як і SessionStatus, це власний тип шару застосунку: якби DTO
/// віддавав BookingStatus.ToString(), екран залежав би від імен членів доменного перерахування.
/// </summary>
public enum AttendeeStatus
{
    Booked,
    Cancelled,
    CancelledLate,
    CancelledByStudio,
    Attended,
    NoShow,
}

public sealed record AttendeeDto(Guid MemberId, string MemberName, AttendeeStatus Status);

public sealed record WaitlistItemDto(int Position, Guid MemberId, string MemberName);

/// <param name="CancellationWouldBeLate">
/// Скасування запису зараз буде пізнім (BR-04): екран попереджає «Буде списано візит» (UC-04, 3а).
/// </param>
public sealed record SessionDetailsDto(
    SessionSummaryDto Summary,
    string? CancellationReason,
    bool CancellationWouldBeLate,
    IReadOnlyList<AttendeeDto> Bookings,
    IReadOnlyList<WaitlistItemDto> Waitlist);

public sealed class GetSessionDetailsValidator : IValidator<GetSessionDetails>
{
    public IEnumerable<Error> Validate(GetSessionDetails request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.SessionId, "заняття");
    }
}

/// <summary>
/// Запит складає відповідь із двох контекстів: заняття з Розкладу, імена клієнтів з Абонементів.
/// Імена Розклад отримує через власний порт IMemberDirectory, а не з репозиторію клієнтів:
/// архітектурний тест ContextIsolationTests забороняє Розкладу знати модель Абонементів.
/// </summary>
public sealed class GetSessionDetailsHandler(
    IClassSessionRepository sessions,
    ITrainerRepository trainers,
    IHallRepository halls,
    IMemberDirectory memberDirectory,
    TimeProvider time) : IQueryHandler<GetSessionDetails, SessionDetailsDto>
{
    public async Task<Result<SessionDetailsDto>> HandleAsync(
        GetSessionDetails query, CancellationToken cancellationToken = default)
    {
        var session = await sessions.GetByIdAsync(new ClassSessionId(query.SessionId), cancellationToken);
        if (session is null)
        {
            return ApplicationErrors.SessionNotFound;
        }

        var trainer = await trainers.GetByIdAsync(session.TrainerId, cancellationToken);
        var hall = await halls.GetByIdAsync(session.HallId, cancellationToken);
        var memberIds = session.Bookings.Select(b => b.MemberId)
            .Concat(session.Waitlist.Select(w => w.MemberId))
            .Distinct()
            .ToList();
        var names = await memberDirectory.GetNamesAsync(memberIds, cancellationToken);

        var now = time.GetUtcNow();
        var summary = session.ToSummary(
            trainer is null ? new Dictionary<TrainerId, string>() : new() { [trainer.Id] = trainer.Name.Value },
            hall is null ? new Dictionary<HallId, string>() : new() { [hall.Id] = hall.Name.Value },
            now);

        var bookings = session.Bookings
            .OrderBy(b => b.BookedAt)
            .Select(b => new AttendeeDto(b.MemberId.Value, NameOf(b.MemberId), b.Status.ToAttendeeStatus()))
            .ToList();
        var waitlist = session.Waitlist
            .Select((w, i) => new WaitlistItemDto(i + 1, w.MemberId.Value, NameOf(w.MemberId)))
            .ToList();

        return new SessionDetailsDto(
            summary, session.CancellationReason, session.IsLateCancellationAt(now), bookings, waitlist);

        string NameOf(MemberId id) => names.GetValueOrDefault(id, "?");
    }
}

public static class BookingStatusMapping
{
    public static AttendeeStatus ToAttendeeStatus(this BookingStatus status) => status switch
    {
        BookingStatus.Active => AttendeeStatus.Booked,
        BookingStatus.Cancelled => AttendeeStatus.Cancelled,
        BookingStatus.CancelledLate => AttendeeStatus.CancelledLate,
        BookingStatus.CancelledBySession => AttendeeStatus.CancelledByStudio,
        BookingStatus.Attended => AttendeeStatus.Attended,
        BookingStatus.NoShow => AttendeeStatus.NoShow,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Невідомий стан запису."),
    };
}
