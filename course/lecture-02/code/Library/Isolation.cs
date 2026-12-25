using Npgsql;

namespace Library;

/// <summary>Два сеанси PostgreSQL. Сервер у контейнері: див. README.</summary>
public static class Isolation
{
    public const string ConnectionString =
        "Host=localhost;Port=55432;Username=postgres;Password=library;Database=postgres";

    public static async Task RunAsync(TextWriter output)
    {
        await using var admin = await OpenAsync();
        await ExecuteAsync(admin, "DROP TABLE IF EXISTS Shelf; CREATE TABLE Shelf (Id INT PRIMARY KEY, Copies INT NOT NULL)");

        foreach (var level in new[] { "READ COMMITTED", "REPEATABLE READ" })
        {
            await ExecuteAsync(admin, "DELETE FROM Shelf; INSERT INTO Shelf VALUES (1, 1)");
            output.WriteLine($"== {level}");
            await using var anna = await OpenAsync();
            await using var petro = await OpenAsync();

            await ExecuteAsync(anna, $"BEGIN ISOLATION LEVEL {level}");
            output.WriteLine($"Ганна бачить примірників: {await CopiesAsync(anna)}");
            await ExecuteAsync(petro, "UPDATE Shelf SET Copies = Copies - 1 WHERE Id = 1");
            output.WriteLine("Петро забрав примірник і зафіксував зміну");
            output.WriteLine($"Ганна читає вдруге:       {await CopiesAsync(anna)}");
            try
            {
                await ExecuteAsync(anna, "UPDATE Shelf SET Copies = Copies - 1 WHERE Id = 1");
                await ExecuteAsync(anna, "COMMIT");
                output.WriteLine("Ганна забирає примірник:  виконано");
            }
            catch (PostgresException e)
            {
                await ExecuteAsync(anna, "ROLLBACK");
                output.WriteLine($"Ганна забирає примірник:  {e.SqlState} {e.MessageText}");
            }

            output.WriteLine($"у базі примірників:       {await CopiesAsync(admin)}");
        }
    }

    private static async Task<NpgsqlConnection> OpenAsync()
    {
        var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<int> CopiesAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand("SELECT Copies FROM Shelf WHERE Id = 1", connection);
        return (int)(await command.ExecuteScalarAsync())!;
    }
}
