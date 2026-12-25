using GymBooking.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GymBooking.Infrastructure.Persistence;

/// <summary>
/// Підготовка бази під час запуску застосунку: застосувати міграції, яких ще немає у файлі
/// на пристрої, і дозавантажити події з outbox. На першому запуску файл створюється з нуля,
/// після оновлення застосунку отримує лише нові міграції і дозаповнення даних (лекція 2, розділ 2.14;
/// лекція 7, розділ 7.13).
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

        // Версія 1.1 додала колонки SearchKey і SortKey. Міграція створює їх порожніми, бо SQL у SQLite
        // не вміє перевести кирилицю в нижній регістр і не знає української абетки. Тож значення для клієнтів, які вже були
        // в базі, обчислює C#. Крок ідемпотентний: після першого запуску порожніх ключів немає.
        var stale = await _db.Members
            .Where(m => EF.Property<string>(m, MemberSearchKey.PropertyName) == string.Empty)
            .ToListAsync(cancellationToken);
        if (stale.Count > 0)
        {
            foreach (var member in stale)
            {
                // Позначаємо клієнта зміненим; самі ключі обчислить GymBookingDbContext перед збереженням.
                _db.Entry(member).State = EntityState.Modified;
            }

            await _db.SaveChangesAsync(cancellationToken);
            _logger.SearchKeysFilled(stale.Count);
        }

        var delivered = await _outbox.ProcessPendingAsync(cancellationToken);
        if (delivered > 0)
        {
            _logger.OutboxRedelivered(delivered);
        }
    }
}
