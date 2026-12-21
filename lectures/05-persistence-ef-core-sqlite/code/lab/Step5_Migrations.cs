using GymBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace StorageLab;

/// <summary>Та сама таблиця залів у наступній версії застосунку: з'явилася колонка Floor.</summary>
public sealed class RoomV2
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public int MaxCapacity { get; set; }

    public int Floor { get; set; }
}

public sealed class SecondVersionContext(DbContextOptions<SecondVersionContext> options) : DbContext(options)
{
    public DbSet<RoomV2> Rooms => Set<RoomV2>();
}

public static class Step5
{
    public const string FirstMigration = "20261221165623_InitialCreate";

    public static async Task RunAsync(TextWriter console)
    {
        console.WriteLine("== Нова версія, стара база (EnsureCreated)");
        using (var file = new TempDatabase())
        {
            console.WriteLine(UpgradeWithEnsureCreated(file));
        }

        console.WriteLine("\n== Та сама ситуація з міграціями");
        using (var file = new TempDatabase())
        {
            await using var db = Open(file);
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync(FirstMigration);           // планшет з версією 1.0
            console.WriteLine("версія 1.0: " + string.Join(", ", await db.Database.GetAppliedMigrationsAsync()));
            console.WriteLine("чекають:    " + string.Join(", ", await db.Database.GetPendingMigrationsAsync()));
            await db.Database.MigrateAsync();                      // запуск версії 1.1
            console.WriteLine("версія 1.1: " + string.Join(", ", await db.Database.GetAppliedMigrationsAsync()));
        }

        console.WriteLine("\n== Два запуски застосунку");
        using (var file = new TempDatabase())
        {
            for (var start = 1; start <= 2; start++)
            {
                await using var app = new LabApp(file);
                await app.StartAsync();
                var sql = app.TakeSql();
                console.WriteLine($"запуск {start}: команд {sql.Count}");
                foreach (var group in sql.GroupBy(Kind))
                {
                    console.WriteLine($"  {group.Count(),2} × {group.Key}");
                }
            }

            console.WriteLine("\n== Чи працює індекс");
            await using var db = Open(file);
            foreach (var column in new[] { "Start", "Title" })
            {
#pragma warning disable EF1002, EF1003 // Назва колонки задана в коді.
                var plan = await db.Database.SqlQueryRaw<PlanRow>(
                    $"EXPLAIN QUERY PLAN SELECT * FROM ClassSessions WHERE \"{column}\" >= 0").ToListAsync();
#pragma warning restore EF1002, EF1003
                console.WriteLine($"WHERE {column}: {plan[0].Detail}");
            }
        }

        console.WriteLine("\n== Замок, який лишився після аварії");
        using (var file = new TempDatabase())
        {
            console.WriteLine(await StuckLockAsync(file));
        }
    }

    public static string UpgradeWithEnsureCreated(TempDatabase file)
    {
        ArgumentNullException.ThrowIfNull(file);
        using (var old = new FirstContext(file.Options<FirstContext>()))
        {
            old.Database.EnsureCreated();
        }

        using var next = new SecondVersionContext(file.Options<SecondVersionContext>());
        var created = next.Database.EnsureCreated();
        try
        {
            _ = next.Rooms.ToList();
            return "працює";
        }
        catch (Microsoft.Data.Sqlite.SqliteException ex)
        {
            return $"EnsureCreated повернув {created}; {ex.Message}";
        }
    }

    public static async Task<string> StuckLockAsync(TempDatabase file)
    {
        await using var db = Open(file);
        await db.GetService<IMigrator>().MigrateAsync(FirstMigration);
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO \"__EFMigrationsLock\" (\"Id\", \"Timestamp\") VALUES (1, '2027-01-18 08:00:00+00:00')");
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        string first;
        try
        {
            await db.Database.MigrateAsync(patience.Token);
            first = "міграція пройшла";
        }
        catch (OperationCanceledException)
        {
            first = "за 3 секунди міграція не почалася";
        }

        await db.Database.ExecuteSqlRawAsync("DELETE FROM \"__EFMigrationsLock\"");
        await db.Database.MigrateAsync();
        var left = (await db.Database.GetPendingMigrationsAsync()).Count();
        return $"{first}; після видалення рядка замка чекають міграцій: {left}";
    }

    private static GymBookingDbContext Open(TempDatabase file) => new(file.Options<GymBookingDbContext>());

    private static string Kind(string sql)
    {
        var words = sql.TrimStart().Split(' ', '\n', '(');
        return words[0] switch
        {
            "CREATE" => string.Join(' ', words.TakeWhile(w => !w.StartsWith('"')).Take(3)).Replace(" IF", "", StringComparison.Ordinal),
            "PRAGMA" => sql.Trim(),
            _ => words[0],
        };
    }

    public sealed record PlanRow(string Detail);
}
