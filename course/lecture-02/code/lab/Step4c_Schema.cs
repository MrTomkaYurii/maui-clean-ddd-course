namespace StorageLab;

/// <summary>Що про агрегат «Заняття» знає сама база: таблиці, ключі й те, як вона поводиться з порушеннями.</summary>
public static class Step4c
{
    public static async Task RunAsync(TextWriter console)
    {
        using var file = new TempDatabase();
        await using var app = new LabApp(file);
        await app.StartAsync();

        console.WriteLine("== Таблиці агрегата");
        foreach (var sql in await app.ReadAsync(db => db.Database.SqlQueryRaw<string>(
            """
            SELECT sql AS Value FROM sqlite_master
            WHERE name IN ('ClassSessions', 'Bookings', 'WaitlistEntries', 'IX_ClassSessions_Start') ORDER BY rootpage
            """).ToListAsync()))
        {
            console.WriteLine(sql + ";\n");
        }

        var id = await app.SessionAsync(capacity: 1);
        console.WriteLine("== Що база не дозволить");
        console.WriteLine("видалити тренера, у якого є заняття: " + await TryAsync(app,
            "DELETE FROM Trainers WHERE Id = (SELECT TrainerId FROM ClassSessions LIMIT 1)"));
        console.WriteLine("дати заняттю неіснуючий зал:         " + await TryAsync(app,
            "UPDATE ClassSessions SET HallId = '00000000-0000-0000-0000-000000000000'"));
        console.WriteLine("записати невідомого клієнта:         " + await TryAsync(app,
            $"INSERT INTO Bookings (Id, MemberId, BookedAt, Status, ClassSessionId) VALUES ('B', 'НЕВІДОМИЙ', 0, 'Active', '{id.Value.ToString().ToUpperInvariant()}')"));
        console.WriteLine("видалити заняття разом із записом:   " + await TryAsync(app, "DELETE FROM ClassSessions"));
        console.WriteLine("записів після видалення заняття:     " +
            (await app.ReadAsync(db => db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM Bookings").ToListAsync()))[0]);
    }

    public static async Task<string> TryAsync(LabApp app, string sql)
    {
        ArgumentNullException.ThrowIfNull(app);
        try
        {
#pragma warning disable EF1002 // Команди задано в цьому файлі.
            await app.ReadAsync(db => db.Database.ExecuteSqlRawAsync(sql));
#pragma warning restore EF1002
            return "виконано";
        }
        catch (Microsoft.Data.Sqlite.SqliteException ex)
        {
            return ex.Message;
        }
    }
}
