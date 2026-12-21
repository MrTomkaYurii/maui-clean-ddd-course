using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Persistence.Outbox;

/// <summary>
/// Дозавантажує події, які не встигли дійти до обробників: застосунок закрили між фіксацією
/// і доставкою, або обробник кинув виняток. Викликається під час запуску (<see cref="DatabaseInitializer"/>).
/// Обробники мають бути ідемпотентними (як <c>ConsumeVisitPolicy</c>), бо подія може прийти двічі:
/// гарантія outbox — «щонайменше один раз», а не «рівно один раз».
/// </summary>
public sealed class OutboxProcessor
{
    private readonly GymBookingDbContext _db;
    private readonly OutboxDispatcher _dispatcher;

    internal OutboxProcessor(GymBookingDbContext db, OutboxDispatcher dispatcher)
    {
        _db = db;
        _dispatcher = dispatcher;
    }

    /// <returns>Скільки подій передано обробникам.</returns>
    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var pending = await _db.OutboxMessages
            .AsNoTracking()
            .Where(m => m.ProcessedAt == null && m.Attempts < OutboxMessage.MaxAttempts)
            .OrderBy(m => m.OccurredAt)
            .ToListAsync(cancellationToken);

        var batch = pending
            .Select(m => (m.Id, OutboxSerializer.Deserialize(m.Type, m.Payload)))
            .ToList();
        await _dispatcher.DispatchAsync(batch, cancellationToken);
        return batch.Count;
    }
}
