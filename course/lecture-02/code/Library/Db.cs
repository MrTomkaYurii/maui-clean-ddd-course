using Microsoft.Data.Sqlite;

namespace Library;

/// <summary>База в пам'яті, схема й дані з файлів sql/, друк відповіді таблицею.</summary>
public sealed class Db : IDisposable
{
    public SqliteConnection Connection { get; } = new("Data Source=:memory:");

    public Db(bool withData = true)
    {
        Connection.Open();
        Execute(File.ReadAllText(Script("01-schema")));
        if (withData)
        {
            Execute(File.ReadAllText(Script("02-data")));
        }
    }

    public static string Script(string name) => Path.Combine(AppContext.BaseDirectory, "sql", name + ".sql");

    public int Execute(string sql)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteNonQuery();
    }

    /// <summary>Виконує команду й повертає «виконано» або текст відмови бази.</summary>
    public string Try(string sql)
    {
        try
        {
            Execute(sql);
            return "виконано";
        }
        catch (SqliteException e)
        {
            return e.Message;
        }
    }

    public void Print(string sql, TextWriter output)
    {
        using var command = Connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        var rows = new List<string[]> { Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToArray() };
        while (reader.Read())
        {
            rows.Add([.. Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? "NULL" : reader.GetString(i))]);
        }

        var widths = Enumerable.Range(0, reader.FieldCount).Select(i => rows.Max(r => r[i].Length)).ToArray();
        foreach (var (index, row) in rows.Index())
        {
            output.WriteLine(string.Join("  ", row.Select((cell, i) => cell.PadRight(widths[i]))).TrimEnd());
            if (index == 0)
            {
                output.WriteLine(string.Join("  ", widths.Select(w => new string('-', w))));
            }
        }
    }

    public void Dispose() => Connection.Dispose();
}
