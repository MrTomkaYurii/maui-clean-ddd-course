using GymBooking.Application.Abstractions.Events;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Domain.Scheduling.Events;
using GymBooking.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace StorageLab;

/// <summary>
/// Планшет вимкнувся між фіксацією відмітки і доставкою події. Процес у тесті не вбити,
/// тому видавець переривається винятком скасування: диспетчер не встигає нічого записати в рядок outbox.
/// </summary>
public sealed class PowerCutPublisher(DomainEventPublisher real, PowerSwitch power) : IDomainEventPublisher
{
    public Task<IReadOnlyList<Error>> PublishAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        var events = domainEvents.ToList();
        return power.CutOnAttendance && events.OfType<AttendanceMarked>().Any()
            ? throw new OperationCanceledException("Планшет вимкнувся")
            : real.PublishAsync(events, cancellationToken);
    }
}

public sealed class PowerSwitch
{
    public bool CutOnAttendance { get; set; }
}

public static class Step7
{
    public static async Task RunAsync(TextWriter console)
    {
        console.WriteLine("== Без outbox");
        await PlayAsync(console, withOutbox: false);
        console.WriteLine("\n== З outbox");
        await PlayAsync(console, withOutbox: true);
    }

    /// <returns>Скільки візитів лишилося після перезапуску планшета. Правильна відповідь 9.</returns>
    public static async Task<int> PlayAsync(TextWriter console, bool withOutbox)
    {
        using var file = new TempDatabase();
        var power = new PowerSwitch();
        await using (var app = new LabApp(file, services =>
        {
            services.AddSingleton(power);
            services.AddScoped<DomainEventPublisher>();
            services.AddScoped<IDomainEventPublisher, PowerCutPublisher>();
        }))
        {
            await app.StartAsync();
            var session = await app.SessionAsync(capacity: 10, start: LabApp.Monday8.AddHours(1));
            var olena = await app.MemberAsync("Олена Шевчук", 1);
            await app.BookAsync(session, olena);
            app.Clock.SetTo(LabApp.Monday8.AddHours(1).AddMinutes(10));

            power.CutOnAttendance = true;
            try
            {
                await app.SendAsync(new MarkAttendance(session.Value, olena.Value));
            }
            catch (OperationCanceledException ex)
            {
                console.WriteLine($"{ex.Message} одразу після фіксації відмітки.");
            }

            if (!withOutbox)
            {
                // Наче таблиці подій немає: подія жила лише в пам'яті.
                await app.ReadAsync(db => db.OutboxMessages.ExecuteDeleteAsync());
            }

            await PrintAsync(console, app, "До перезапуску");
        }

        await using var restarted = new LabApp(file);
        restarted.Clock.SetTo(LabApp.Monday8.AddHours(3));
        await restarted.StartAsync();
        return await PrintAsync(console, restarted, "Після перезапуску");
    }

    private static async Task<int> PrintAsync(TextWriter console, LabApp app, string title)
    {
        var status = await app.ReadAsync(db => db.Set<Booking>().Select(b => b.Status).SingleAsync());
        var left = (await app.ReadAsync(db => db.Memberships.SingleAsync())).RemainingVisits ?? 0;
        var rows = await app.ReadAsync(db => db.OutboxMessages
            .Where(m => m.Type == nameof(AttendanceMarked))
            .Select(m => new { m.ProcessedAt, m.Attempts }).ToListAsync());
        var outbox = rows.Count == 0
            ? "рядка події немає"
            : rows[0].ProcessedAt is null ? $"подія чекає, спроб {rows[0].Attempts}" : $"подію доставлено, спроб {rows[0].Attempts}";
        console.WriteLine($"{title}: запис {status}, візитів лишилося {left}, {outbox}");
        return left;
    }
}
