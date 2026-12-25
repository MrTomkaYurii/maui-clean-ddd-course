using System.Diagnostics;

namespace Library;

public static class Indexes
{
    private const string Query = "SELECT COUNT(*) FROM Loans WHERE ReaderId = 777";

    public static void Run(TextWriter output)
    {
        using var db = new Db(withData: false);
        db.Execute("PRAGMA foreign_keys = OFF");
        db.Execute("""
            WITH RECURSIVE n(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM n WHERE i < 500000)
            INSERT INTO Loans SELECT i, i % 9000 + 1, i % 5000 + 1, '2027-01-01', NULL FROM n
            """);

        Measure(db, "без індексу", output);
        db.Execute("CREATE INDEX IX_Loans_ReaderId ON Loans (ReaderId)");
        output.WriteLine();
        Measure(db, "з індексом", output);
    }

    private static void Measure(Db db, string title, TextWriter output)
    {
        using var plan = db.Connection.CreateCommand();
        plan.CommandText = "EXPLAIN QUERY PLAN " + Query;
        using var reader = plan.ExecuteReader();
        reader.Read();
        output.WriteLine($"{title}: {reader.GetString(3)}");

        using var command = db.Connection.CreateCommand();
        command.CommandText = Query;
        command.ExecuteScalar();                     // перший виклик лише прогріває
        var watch = Stopwatch.StartNew();
        for (var i = 0; i < 20; i++)
        {
            command.ExecuteScalar();
        }

        output.WriteLine($"  середній час {watch.Elapsed.TotalMilliseconds / 20:0.000} мс");
    }
}
