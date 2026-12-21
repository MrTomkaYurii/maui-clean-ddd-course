using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Diagnostics.GetFailedEvents;
using GymBooking.Domain.SharedKernel;
using GymBooking.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Persistence.Queries;

/// <summary>Читає з outbox рядки з помилкою. Вміст події (Payload) не вибирає: у ньому ідентифікатори людей.</summary>
internal sealed class EfGetFailedEventsHandler(GymBookingDbContext db)
    : IQueryHandler<GetFailedEvents, IReadOnlyList<FailedEventDto>>
{
    public async Task<Result<IReadOnlyList<FailedEventDto>>> HandleAsync(
        GetFailedEvents query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        IReadOnlyList<FailedEventDto> rows = await db.OutboxMessages
            .AsNoTracking()
            .Where(m => m.Error != null)
            .OrderByDescending(m => m.OccurredAt)
            .Take(query.Limit)
            .Select(m => new FailedEventDto(
                m.Id, m.Type, m.OccurredAt, m.Attempts, m.Error!,
                m.ProcessedAt == null && m.Attempts < OutboxMessage.MaxAttempts))
            .ToListAsync(cancellationToken);
        return Result.Success(rows);
    }
}
