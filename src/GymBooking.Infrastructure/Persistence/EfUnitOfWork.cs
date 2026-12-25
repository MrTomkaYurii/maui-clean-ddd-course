using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;
using GymBooking.Infrastructure.Persistence.Configurations;
using GymBooking.Infrastructure.Persistence.Outbox;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure.Persistence;

/// <summary>
/// Одиниця роботи на EF Core: адаптер порту <see cref="IUnitOfWork"/> (лекція 2, розділ 2.15).
/// Одне збереження робить чотири речі:
/// 1) збирає доменні події з усіх відстежуваних агрегатів і кладе їх у outbox;
/// 2) підвищує версію кожного зміненого агрегата і записує порядок листа очікування;
/// 3) фіксує зміни агрегатів і рядки outbox однією транзакцією SQLite;
/// 4) після фіксації передає події обробникам і позначає рядки outbox обробленими.
/// </summary>
/// <remarks>
/// Диспетчер outbox береться з контейнера ліниво: обробники подій самі залежать від
/// <see cref="IUnitOfWork"/>, і пряма залежність у конструкторі утворила б цикл.
/// Метод повторно входимий: обробник, викликаний на кроці 4, може зберегти власні зміни,
/// і його події пройдуть той самий шлях.
/// </remarks>
internal sealed class EfUnitOfWork(GymBookingDbContext db, TimeProvider time, IServiceProvider services) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        db.ChangeTracker.DetectChanges();

        var roots = db.ChangeTracker.Entries<IHasDomainEvents>()
            .Select(e => e.Entity)
            .Where(r => r.DomainEvents.Count > 0)
            .ToList();
        var events = roots.SelectMany(r => r.DomainEvents).ToList();

        var now = time.GetUtcNow();
        var batch = new List<(Guid MessageId, IDomainEvent Event)>(events.Count);
        foreach (var domainEvent in events)
        {
            var (type, payload) = OutboxSerializer.Serialize(domainEvent);
            var message = OutboxMessage.Create(type, payload, now);
            db.OutboxMessages.Add(message);
            batch.Add((message.Id, domainEvent));
        }

        WriteWaitlistPositions();
        BumpVersionsOfChangedAggregates();

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(ConcurrencyConflictException.DefaultMessage, ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteUniqueViolation })
        {
            // Унікальний індекс (телефон клієнта, назва залу) спрацював, бо хтось інший встиг зберегти
            // ті самі дані між перевіркою в сценарії і цим збереженням.
            throw new ConcurrencyConflictException(
                "Такі самі дані щойно зберіг інший користувач. Оновіть екран і перевірте введене.", ex);
        }

        // Лише після фіксації: події описують факти, що вже сталися (лекція 1, розділ 1.20).
        foreach (var root in roots)
        {
            root.ClearDomainEvents();
        }

        if (batch.Count > 0)
        {
            await services.GetRequiredService<OutboxDispatcher>().DispatchAsync(batch, cancellationToken);
        }
    }

    /// <summary>SQLITE_CONSTRAINT_UNIQUE: розширений код помилки SQLite для порушення унікального індексу.</summary>
    private const int SqliteUniqueViolation = 2067;

    /// <summary>
    /// Записує в тіньову колонку Position індекс кожного елемента в списку очікування.
    /// Порядок у пам'яті — це правило BR-05, і в базі він має зберегтися таким самим.
    /// </summary>
    private void WriteWaitlistPositions()
    {
        foreach (var session in db.ChangeTracker.Entries<ClassSession>())
        {
            var waitlist = session.Entity.Waitlist;
            for (var i = 0; i < waitlist.Count; i++)
            {
                var entry = db.Entry(waitlist[i]).Property<int>(ClassSessionConfiguration.WaitlistPosition);
                if (entry.CurrentValue != i)
                {
                    entry.CurrentValue = i;
                }
            }
        }
    }

    /// <summary>
    /// Версія — властивість агрегата цілком, а не одного рядка. Запис на заняття додає рядок у Bookings
    /// і не змінює жодної колонки ClassSessions, проте конфліктувати має саме заняття: два адміністратори,
    /// що записують на останнє місце, змінюють один агрегат. Тому зміна будь-якого дочірнього рядка
    /// підвищує версію кореня (лекція 2, розділ 2.15).
    /// </summary>
    private void BumpVersionsOfChangedAggregates()
    {
        var changedRoots = new HashSet<EntityEntry>();
        var changedSessionIds = new HashSet<ClassSessionId>();

        foreach (var entry in db.ChangeTracker.Entries().ToList())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            switch (entry.Entity)
            {
                case IHasDomainEvents when entry.State == EntityState.Modified:
                    changedRoots.Add(entry);
                    break;
                case Booking or WaitlistEntry:
                    var foreignKey = entry.Property(ClassSessionConfiguration.SessionForeignKey);
                    var sessionId = entry.State == EntityState.Deleted ? foreignKey.OriginalValue : foreignKey.CurrentValue;
                    if (sessionId is ClassSessionId id)
                    {
                        changedSessionIds.Add(id);
                    }

                    break;
            }
        }

        foreach (var session in db.ChangeTracker.Entries<ClassSession>())
        {
            if (session.State == EntityState.Unchanged && changedSessionIds.Contains(session.Entity.Id))
            {
                changedRoots.Add(session);
            }
        }

        foreach (var root in changedRoots)
        {
            var version = root.Property(GymBookingDbContext.VersionProperty);
            version.CurrentValue = (int)version.OriginalValue! + 1;
        }
    }
}
