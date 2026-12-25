namespace StorageLab;

/// <summary>Повний журнал двох запусків: що саме робить з файлом MigrateAsync.</summary>
public static class Step5b
{
    public static async Task RunAsync(TextWriter console)
    {
        using var file = new TempDatabase();
        for (var start = 1; start <= 2; start++)
        {
            await using var app = new LabApp(file);
            await app.StartAsync();
            console.WriteLine($"===== Запуск {start}");
            var skipped = 0;
            foreach (var sql in app.TakeSql())
            {
                var line = string.Join(' ', sql.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                if (Own(line))
                {
                    skipped++;
                    continue;
                }

                if (skipped > 0)
                {
                    console.WriteLine($"… команд над таблицями GymBooking: {skipped} …");
                    skipped = 0;
                }

                console.WriteLine(line.Length > 150 ? line[..150] + " …" : line);
            }
        }
    }

    private static bool Own(string sql) =>
        (sql.StartsWith("CREATE", StringComparison.Ordinal) && !sql.Contains("__EF", StringComparison.Ordinal))
        || sql.StartsWith("ALTER", StringComparison.Ordinal);
}
