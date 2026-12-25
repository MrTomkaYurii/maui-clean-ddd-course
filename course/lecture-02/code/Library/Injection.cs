using Microsoft.Data.Sqlite;

namespace Library;

public static class Injection
{
    // Так не можна: введений текст стає частиною команди.
    public static long CountGlued(SqliteConnection connection, string name)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM Readers WHERE Name = '{name}'";
        return (long)command.ExecuteScalar()!;
    }

    // Так треба: введений текст їде окремо від команди.
    public static long CountWithParameter(SqliteConnection connection, string name)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Readers WHERE Name = $name";
        command.Parameters.AddWithValue("$name", name);
        return (long)command.ExecuteScalar()!;
    }

    public static void Run(TextWriter output)
    {
        using var db = new Db();
        const string evil = "' OR '1'='1";
        output.WriteLine($"склеєний рядок:  знайдено читачів {CountGlued(db.Connection, evil)}");
        output.WriteLine($"параметр:        знайдено читачів {CountWithParameter(db.Connection, evil)}");
    }
}
