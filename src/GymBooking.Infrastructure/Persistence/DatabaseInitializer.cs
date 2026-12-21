using GymBooking.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GymBooking.Infrastructure.Persistence;

/// <summary>
/// Підготовка бази під час запуску застосунку: застосувати міграції, яких ще немає у файлі
/// на пристрої, і дозавантажити події з outbox. На першому запуску файл створюється з нуля,
/// після оновлення застосунку отримує лише нові міграції (лекція 5, розділ 2.6; лекція 7).
/// </summary>
public sealed class DatabaseInitializer
{
    private readonly GymBookingDbContext _db;
    private readonly OutboxProcessor _outbox;
    private readonly ILogger<DatabaseInitializer> _logger;

    internal DatabaseInitializer(GymBookingDbContext db, OutboxProcessor outbox, ILogger<DatabaseInitializer> logger)
    {
        _db = db;
        _outbox = outbox;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var pending = (await _db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count > 0)
        {
            _logger.ApplyingMigrations(pending.Count, pending[^1]);
            await _db.Database.MigrateAsync(cancellationToken);
        }

        var delivered = await _outbox.ProcessPendingAsync(cancellationToken);
        if (delivered > 0)
        {
            _logger.OutboxRedelivered(delivered);
        }
    }
}
