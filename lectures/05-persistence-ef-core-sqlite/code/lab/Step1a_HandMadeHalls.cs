using Microsoft.Data.Sqlite;

namespace StorageLab;

/// <summary>Репозиторій залів без жодної бібліотеки відображення: SQL і перекладання значень руками.</summary>
public sealed class HandMadeHalls(string connectionString)
{
    public void CreateTable()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE Halls (
                Id          TEXT    NOT NULL PRIMARY KEY,
                Name        TEXT    NOT NULL,
                MaxCapacity INTEGER NOT NULL
            )
            """;
        command.ExecuteNonQuery();
    }

    public void Add(Hall hall)
    {
        ArgumentNullException.ThrowIfNull(hall);
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Halls (Id, Name, MaxCapacity) VALUES ($id, $name, $max)";
        command.Parameters.AddWithValue("$id", hall.Id.Value.ToString());
        command.Parameters.AddWithValue("$name", hall.Name.Value);
        command.Parameters.AddWithValue("$max", hall.MaxCapacity.Value);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<(Guid Id, string Name, int MaxCapacity)> List()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, MaxCapacity FROM Halls ORDER BY Name";
        using var reader = command.ExecuteReader();
        var result = new List<(Guid, string, int)>();
        while (reader.Read())
        {
            result.Add((Guid.Parse(reader.GetString(0)), reader.GetString(1), reader.GetInt32(2)));
        }

        return result;
    }
}
