using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace StorageLab;

public static class Step8
{
    public static async Task RunAsync(TextWriter console)
    {
        console.WriteLine("== Версія лише на рядку заняття (SaveChanges без одиниці роботи)");
        await RaceAsync(console, wholeAggregateVersion: false);
        console.WriteLine("\n== Версія всього агрегата (EfUnitOfWork)");
        await RaceAsync(console, wholeAggregateVersion: true);
    }

    /// <returns>Скільки активних записів лишилося на заняття з одним місцем.</returns>
    public static async Task<int> RaceAsync(TextWriter console, bool wholeAggregateVersion)
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();
        var id = await app.SessionAsync(capacity: 1);
        var olena = await app.MemberAsync("Олена Шевчук", 1);
        var ihor = await app.MemberAsync("Ігор Мельник", 2);

        await using var first = app.NewScope();
        await using var second = app.NewScope();
        var firstCopy = await LoadAsync(first, id);
        var secondCopy = await LoadAsync(second, id);
        console.WriteLine($"перша копія:  {firstCopy.Book(olena, app.Clock.GetUtcNow()).Value.GetType().Name}");
        console.WriteLine($"друга копія:  {secondCopy.Book(ihor, app.Clock.GetUtcNow()).Value.GetType().Name}");

        app.TakeSql();
        await SaveAsync(first, wholeAggregateVersion);
        console.WriteLine("перше збереження: успіх");
        var update = app.TakeSql().FirstOrDefault(s => s.StartsWith("UPDATE \"ClassSessions\"", StringComparison.Ordinal));
        try
        {
            await SaveAsync(second, wholeAggregateVersion);
            console.WriteLine("друге збереження: успіх");
        }
        catch (ConcurrencyConflictException ex)
        {
            console.WriteLine($"друге збереження: {ex.GetType().Name}: {ex.Message}");
        }

        var saved = await app.ReadAsync(db => db.Set<Booking>().CountAsync());
        console.WriteLine($"у базі записів {saved}, місць 1");
        console.WriteLine($"команда на рядок заняття: {update?.ReplaceLineEndings(" ") ?? "не було"}");
        return saved;
    }

    private static async Task<ClassSession> LoadAsync(AsyncServiceScope scope, ClassSessionId id) =>
        (await scope.ServiceProvider.GetRequiredService<IClassSessionRepository>().GetByIdAsync(id))!;

    private static Task SaveAsync(AsyncServiceScope scope, bool wholeAggregateVersion) => wholeAggregateVersion
        ? scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync()
        : scope.ServiceProvider.GetRequiredService<GymBookingDbContext>().SaveChangesAsync();
}
