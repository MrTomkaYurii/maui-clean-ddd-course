using Microsoft.Data.Sqlite;

namespace GymBooking.Quick;

/// <summary>Файл бази на пристрої: таблиці і три заняття на сьогодні.</summary>
public static class QuickDatabase
{
    private static readonly string DatabasePath =
        Path.Combine(FileSystem.AppDataDirectory, "quick.db3");

    public static async Task<SqliteConnection> OpenAsync()
    {
        var connection = new SqliteConnection($"Data Source={DatabasePath}");
        await connection.OpenAsync();

        var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Sessions (
                Id INTEGER PRIMARY KEY,
                Title TEXT NOT NULL,
                StartsAt TEXT NOT NULL,
                Capacity INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS Bookings (
                SessionId INTEGER NOT NULL,
                Member TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS MorningMembers (
                Member TEXT PRIMARY KEY);
            INSERT OR IGNORE INTO Sessions (Id, Title, StartsAt, Capacity) VALUES
                (1, 'Йога', date('now', 'localtime') || ' 09:00', 20),
                (2, 'Пілатес', date('now', 'localtime') || ' 12:00', 12),
                (3, 'Стретчинг', date('now', 'localtime') || ' 19:00', 12);
            """;
        await command.ExecuteNonQueryAsync();
        return connection;
    }
}
