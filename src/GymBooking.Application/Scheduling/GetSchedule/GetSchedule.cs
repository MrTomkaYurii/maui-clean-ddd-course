using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Common;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Scheduling.GetSchedule;

/// <summary>
/// Розклад за період включно з обома кінцями. Прапорець <paramref name="OnlyOpenForBooking"/> залишає
/// лише заняття, на які ще можна записатися (специфікація <see cref="SessionOpenForBooking"/>, лекція 2, розділ 2.16).
/// </summary>
public sealed record GetSchedule(DateOnly From, DateOnly To, bool OnlyOpenForBooking = false)
    : IQuery<IReadOnlyList<SessionSummaryDto>>;

/// <summary>Стан заняття для екрана. Власний тип замість доменного SessionPhase: DTO не тягне домен у UI.</summary>
public enum SessionStatus
{
    Scheduled,
    InProgress,
    Completed,
    Cancelled,
}

/// <summary>Рядок розкладу. Лише примітиви і власні типи шару застосунку.</summary>
public sealed record SessionSummaryDto(
    Guid Id,
    string Title,
    string TrainerName,
    string HallName,
    DateTimeOffset Start,
    DateTimeOffset End,
    int Capacity,
    int Occupied,
    int Waitlisted,
    SessionStatus Status);

public sealed class GetScheduleValidator : IValidator<GetSchedule>
{
    public const int MaxDays = 31;

    public IEnumerable<Error> Validate(GetSchedule request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.To < request.From)
        {
            yield return new Error(ValidationErrors.Code, "Кінець періоду раніше за початок.");
        }
        else if (request.To.DayNumber - request.From.DayNumber + 1 > MaxDays)
        {
            yield return new Error(ValidationErrors.Code, $"Розклад можна переглянути щонайбільше за {MaxDays} днів.");
        }
    }
}

/// <summary>
/// Обробник запиту читає агрегати через репозиторії і вручну перетворює їх на DTO.
/// Це найпростіший варіант (CQRS рівня 0). У застосунку його заміняє <c>EfGetScheduleHandler</c>
/// з проєкцією просто в SQL (лекція 2, розділ 2.16); цей обробник лишається еталоном для контрактних тестів.
/// </summary>
public sealed class GetScheduleHandler(
    IClassSessionRepository sessions,
    ITrainerRepository trainers,
    IHallRepository halls,
    TimeProvider time) : IQueryHandler<GetSchedule, IReadOnlyList<SessionSummaryDto>>
{
    public async Task<Result<IReadOnlyList<SessionSummaryDto>>> HandleAsync(
        GetSchedule query, CancellationToken cancellationToken = default)
    {
        var from = time.StartOfDay(query.From);
        var to = time.StartOfDay(query.To.AddDays(1));
        var found = await sessions.ListStartingBetweenAsync(from, to, cancellationToken);

        var trainerNames = (await trainers.ListAsync(cancellationToken)).ToDictionary(t => t.Id, t => t.Name.Value);
        var hallNames = (await halls.ListAsync(cancellationToken)).ToDictionary(h => h.Id, h => h.Name.Value);
        var now = time.GetUtcNow();
        var openForBooking = new SessionOpenForBooking(now);

        IReadOnlyList<SessionSummaryDto> rows = found
            .Where(s => !query.OnlyOpenForBooking || openForBooking.IsSatisfiedBy(s))
            .OrderBy(s => s.Slot.Start)
            .Select(s => s.ToSummary(trainerNames, hallNames, now))
            .ToList();
        return Result.Success(rows);
    }
}

/// <summary>Ручний мапінг агрегата на DTO: явний, перевірюваний компілятором, без бібліотек.</summary>
public static class SessionMapping
{
    public static SessionSummaryDto ToSummary(
        this ClassSession session,
        IReadOnlyDictionary<TrainerId, string> trainerNames,
        IReadOnlyDictionary<HallId, string> hallNames,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(trainerNames);
        ArgumentNullException.ThrowIfNull(hallNames);

        return new SessionSummaryDto(
            session.Id.Value,
            session.Title.Value,
            trainerNames.GetValueOrDefault(session.TrainerId, "?"),
            hallNames.GetValueOrDefault(session.HallId, "?"),
            session.Slot.Start,
            session.Slot.End,
            session.Capacity.Value,
            session.OccupiedPlaces,
            session.Waitlist.Count,
            session.PhaseAt(now).ToStatus());
    }

    public static SessionStatus ToStatus(this SessionPhase phase) => phase switch
    {
        SessionPhase.Scheduled => SessionStatus.Scheduled,
        SessionPhase.InProgress => SessionStatus.InProgress,
        SessionPhase.Completed => SessionStatus.Completed,
        SessionPhase.Cancelled => SessionStatus.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, "Невідома фаза заняття."),
    };
}
