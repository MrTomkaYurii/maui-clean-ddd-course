using Microsoft.Data.Sqlite;

namespace GymBooking.Quick.V2;

public record SessionRow(long Id, string Title, string Details);

/// <summary>Створює файл бази і три заняття на сьогодні.</summary>
public static class QuickDatabase
{
    public static string Path { get; } =
        System.IO.Path.Combine(FileSystem.AppDataDirectory, "quick-v2.db3");

    public static async Task<SqliteConnection> OpenAsync()
    {
        var connection = new SqliteConnection($"Data Source={Path}");
        await connection.OpenAsync();
        var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Sessions (Id INTEGER PRIMARY KEY, Title TEXT NOT NULL, StartsAt TEXT NOT NULL, Capacity INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS Bookings (SessionId INTEGER NOT NULL, Member TEXT NOT NULL);
            INSERT OR IGNORE INTO Sessions VALUES
                (1, 'Йога', date('now','localtime') || ' 09:00', 20),
                (2, 'Пілатес', date('now','localtime') || ' 12:00', 12),
                (3, 'Стретчинг', date('now','localtime') || ' 19:00', 12);
            """;
        await command.ExecuteNonQueryAsync();
        return connection;
    }
}
