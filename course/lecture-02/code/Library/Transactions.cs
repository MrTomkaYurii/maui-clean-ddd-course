using Microsoft.Data.Sqlite;

namespace Library;

public static class Transactions
{
    /// <summary>Обмін: Петро повертає «Кобзар», і його одразу бере Ганна.</summary>
    public static void HandOver(Db db, int newReaderId)
    {
        using var transaction = db.Connection.BeginTransaction();
        db.Execute("UPDATE Loans SET ReturnedOn = '2027-02-01' WHERE Id = 3");
        db.Execute($"INSERT INTO Loans VALUES (5, 1, {newReaderId}, '2027-02-01', NULL)");
        transaction.Commit();
    }

    public static void Run(TextWriter output)
    {
        using var db = new Db();
        try
        {
            HandOver(db, newReaderId: 77);          // такого читача немає
        }
        catch (SqliteException e)
        {
            output.WriteLine($"друга команда: {e.Message}");
        }

        output.WriteLine("після невдалого обміну:");
        db.Print("SELECT Id, ReaderId, ReturnedOn FROM Loans WHERE BookId = 1", output);

        HandOver(db, newReaderId: 1);
        output.WriteLine();
        output.WriteLine("після вдалого обміну:");
        db.Print("SELECT Id, ReaderId, ReturnedOn FROM Loans WHERE BookId = 1", output);
    }
}
