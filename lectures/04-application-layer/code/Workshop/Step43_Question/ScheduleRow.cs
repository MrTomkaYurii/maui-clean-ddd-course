namespace GymBooking.Workshop.Step43_Question;

/// <summary>Питання: що сьогодні в розкладі?</summary>
public sealed record GetDay(DateOnly Day);

/// <summary>Відповідь: рівно те, що показує рядок списку.</summary>
public sealed record ScheduleRow(Guid Id, string Title, DateTimeOffset Start, int Free, int Waiting);

public sealed class GetDayHandler(IClassSessionRepository sessions, TimeProvider time)
{
    public async Task<IReadOnlyList<ScheduleRow>> HandleAsync(GetDay query, CancellationToken cancellationToken = default)
    {
        var from = new DateTimeOffset(query.Day.ToDateTime(TimeOnly.MinValue), time.GetLocalNow().Offset);
        var found = await sessions.ListStartingBetweenAsync(from, from.AddDays(1), cancellationToken);
        return found
            .OrderBy(s => s.Slot.Start)
            .Select(s => new ScheduleRow(s.Id.Value, s.Title.Value, s.Slot.Start, s.FreePlaces, s.Waitlist.Count))
            .ToList();
    }
}
