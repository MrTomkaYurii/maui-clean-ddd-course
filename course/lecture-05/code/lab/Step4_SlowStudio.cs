using Microsoft.Data.Sqlite;

namespace GymBooking.Screens.Lab.Step4;

/// <summary>Важкий запит до SQLite. Метод асинхронний, а робота всередині ні.</summary>
public static class SlowStudio
{
    private const string Heavy = """
        WITH RECURSIVE n(x) AS (SELECT 1 UNION ALL SELECT x + 1 FROM n WHERE x < 1500000)
        SELECT COUNT(*) FROM n;
        """;

    public static async Task<(long Rows, int ThreadId)> CountAsync()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = Heavy;

        var rows = (long)(await command.ExecuteScalarAsync())!;
        return (rows, Environment.CurrentManagedThreadId);
    }
}
