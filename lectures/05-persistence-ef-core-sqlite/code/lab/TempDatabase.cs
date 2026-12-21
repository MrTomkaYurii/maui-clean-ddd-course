using Microsoft.Data.Sqlite;

namespace StorageLab;

/// <summary>Файл бази для одного досліду. Після досліду файл зникає разом із супутниками -wal і -shm.</summary>
public sealed class TempDatabase : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(), $"lab-{Guid.NewGuid():N}.db3");

    public string ConnectionString => $"Data Source={Path}";

    public DbContextOptions<T> Options<T>(Action<string>? log = null) where T : DbContext
    {
        var builder = new DbContextOptionsBuilder<T>().UseSqlite(ConnectionString);
        if (log is not null)
        {
            // Лише тексти виконаних команд, без часу і рівня.
            builder.LogTo(
                message => log(Tidy(message)),
                [Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.CommandExecuted],
                Microsoft.Extensions.Logging.LogLevel.Information,
                Microsoft.EntityFrameworkCore.Diagnostics.DbContextLoggerOptions.None);
        }

        return builder.Options;
    }

    /// <summary>Прибирає з повідомлення EF Core перший рядок «Executed DbCommand (1ms) …».</summary>
    public static string Tidy(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var lines = message.ReplaceLineEndings("\n").Split('\n');
        return string.Join('\n', lines.SkipWhile(l => l.Contains("Executed DbCommand", StringComparison.Ordinal)));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { Path, Path + "-wal", Path + "-shm" })
        {
            File.Delete(file);
        }
    }
}
