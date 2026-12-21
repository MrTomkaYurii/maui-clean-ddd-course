using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Common;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Persistence.Queries;

/// <summary>
/// Обробник запиту розкладу на рівні 1 CQRS (лекція 4, таблиця 4.5): один SQL-запит з JOIN,
/// лічильниками COUNT замість списків і без трекера змін. Агрегати не завантажуються взагалі.
/// Контракт (запит, DTO, поведінка) той самий, що й у <see cref="GetScheduleHandler"/>,
/// і це перевіряють спільні контрактні тести (лекція 5, розділ 2.5).
/// </summary>
internal sealed class EfGetScheduleHandler(GymBookingDbContext db, TimeProvider time)
    : IQueryHandler<GetSchedule, IReadOnlyList<SessionSummaryDto>>
{
    public async Task<Result<IReadOnlyList<SessionSummaryDto>>> HandleAsync(
        GetSchedule query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var from = time.StartOfDay(query.From);
        var to = time.StartOfDay(query.To.AddDays(1));
        var now = time.GetUtcNow();

        var sessions = db.ClassSessions
            .AsNoTracking()
            .Where(s => s.Slot.Start >= from && s.Slot.Start < to);

        // Та сама специфікація, що й в обробнику в пам'яті: тут її дерево стає умовою WHERE.
        if (query.OnlyOpenForBooking)
        {
            sessions = sessions.Where(new SessionOpenForBooking(now).ToExpression());
        }

        var rows = await (
                from s in sessions
                join t in db.Trainers on s.TrainerId equals t.Id
                join h in db.Halls on s.HallId equals h.Id
                orderby s.Slot.Start
                select new
                {
                    s.Id,
                    s.Title,
                    TrainerName = t.Name,
                    HallName = h.Name,
                    s.Slot,
                    s.Capacity,

                    // Повторює правило Booking.OccupiesPlace: обчислювану властивість C# EF Core
                    // не перекладе. Розбіжність правил ловить контрактний тест.
                    Occupied = s.Bookings.Count(b =>
                        b.Status == BookingStatus.Active
                        || b.Status == BookingStatus.Attended
                        || b.Status == BookingStatus.NoShow),
                    Waitlisted = s.Waitlist.Count,
                    s.IsCancelled,
                })
            .ToListAsync(cancellationToken);

        IReadOnlyList<SessionSummaryDto> result = rows
            .Select(r => new SessionSummaryDto(
                r.Id.Value,
                r.Title.Value,
                r.TrainerName.Value,
                r.HallName.Value,
                r.Slot.Start,
                r.Slot.End,
                r.Capacity.Value,
                r.Occupied,
                r.Waitlisted,
                ClassSession.PhaseOf(r.IsCancelled, r.Slot, now).ToStatus()))
            .ToList();
        return Result.Success(result);
    }
}
