using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace StorageLab;

public static class Step9
{
    public static async Task RunAsync(TextWriter console)
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();
        await FillWeekAsync(app);

        await MeasureAsync(console, app, file, "Запит у циклі", LoopAsync);
        await MeasureAsync(console, app, file, "Агрегати", AggregatesAsync);
        var sql = await MeasureAsync(console, app, file, "Модель читання", ReadModelAsync);
        console.WriteLine("\n" + sql[^1]);

        console.WriteLine("\nОбчислювана властивість у Where:");
        try
        {
            await app.ReadAsync(db => db.ClassSessions.Where(s => s.FreePlaces > 0).ToListAsync());
        }
        catch (InvalidOperationException ex)
        {
            console.WriteLine($"{ex.GetType().Name}: {ex.Message.Split(". Either")[0].ReplaceLineEndings(" ")}");
        }
    }

    /// <summary>Двадцять занять, по чотири на день з понеділка до п'ятниці, на кожне записано 12 клієнтів.</summary>
    public static async Task FillWeekAsync(LabApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var members = new List<MemberId>();
        for (var i = 1; i <= 12; i++)
        {
            members.Add(await app.MemberAsync($"Клієнт {i:D2}", i));
        }

        for (var n = 0; n < 20; n++)
        {
            var start = LabApp.Monday8.AddDays(n / 4).AddHours(1 + 3 * (n % 4));
            var session = await app.SessionAsync(capacity: 12, start);
            foreach (var member in members)
            {
                await app.BookAsync(session, member);
            }
        }
    }

    public static Task<int> LoopAsync(IServiceProvider services) => Db(services, async db =>
    {
        var sessions = await db.ClassSessions.AsNoTracking().OrderBy(s => s.Slot.Start).ToListAsync();
        foreach (var session in sessions)
        {
            _ = await db.Set<Booking>().CountAsync(b =>
                EF.Property<ClassSessionId>(b, "ClassSessionId") == session.Id && b.Status == BookingStatus.Active);
        }

        return sessions.Count;
    });

    public static async Task<int> AggregatesAsync(IServiceProvider services) =>
        (await ActivatorUtilities.CreateInstance<GetScheduleHandler>(services).HandleAsync(Week)).Value.Count;

    public static async Task<int> ReadModelAsync(IServiceProvider services) =>
        (await services.GetRequiredService<IDispatcher>()
            .QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(Week)).Value.Count;

    private static GetSchedule Week => new(new DateOnly(2027, 1, 18), new DateOnly(2027, 1, 24));

    private static Task<int> Db(IServiceProvider services, Func<GymBookingDbContext, Task<int>> read) =>
        read(services.GetRequiredService<GymBookingDbContext>());

    public static async Task<IReadOnlyList<string>> MeasureAsync(
        TextWriter console, LabApp app, TempDatabase file, string title, Func<IServiceProvider, Task<int>> read)
    {
        app.TakeSql();
        int sessions, tracked;
        await using (var scope = app.NewScope())
        {
            sessions = await read(scope.ServiceProvider);
            tracked = scope.ServiceProvider.GetRequiredService<GymBookingDbContext>().ChangeTracker.Entries().Count();
        }

        var sql = app.TakeSql();
        console.WriteLine($"{title,-15} занять {sessions}, команд SQL {sql.Count,2}, об'єктів у трекері {tracked}");
        return sql;
    }
}
