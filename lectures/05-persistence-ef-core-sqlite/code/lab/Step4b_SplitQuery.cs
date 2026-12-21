namespace StorageLab;

public static class Step4b
{
    public static async Task RunAsync(TextWriter console)
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();
        var session = await app.SessionAsync(capacity: 20);
        for (var i = 1; i <= 25; i++)
        {
            await app.BookAsync(session, await app.MemberAsync($"Клієнт {i:D2}", i));
        }

        app.TakeSql();
        foreach (var split in new[] { false, true })
        {
            await app.ReadAsync(async db =>
            {
                var query = db.ClassSessions.Include(s => s.Bookings).Include(s => s.Waitlist);
                return await (split ? query.AsSplitQuery() : query.AsSingleQuery()).SingleAsync();
            });
            var sql = app.TakeSql();
            var rows = 0;
            foreach (var command in sql)
            {
                rows += await CountAsync(file, command);
            }

            console.WriteLine($"{(split ? "AsSplitQuery " : "AsSingleQuery")}: команд {sql.Count}, рядків від бази {rows}");
            if (split)
            {
                console.WriteLine("\n" + string.Join(";\n\n", sql));
            }
        }
    }

    /// <summary>Виконує ту саму команду ще раз напряму і рахує рядки.</summary>
    public static async Task<int> CountAsync(TempDatabase file, string sql)
    {
        ArgumentNullException.ThrowIfNull(file);
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection(file.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Текст щойно створив EF Core, він не містить даних користувача.
        command.CommandText = sql;
#pragma warning restore CA2100
        await using var reader = await command.ExecuteReaderAsync();
        var rows = 0;
        while (await reader.ReadAsync())
        {
            rows++;
        }

        return rows;
    }
}
