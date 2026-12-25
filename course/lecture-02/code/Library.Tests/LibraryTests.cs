using Library;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Library.Tests;

public sealed class SqlTests
{
    [Fact]
    public void Foreign_key_rejects_an_unknown_book()
    {
        using var db = new Db();
        db.Try("INSERT INTO Loans VALUES (9, 77, 1, '2027-02-01', NULL)").ShouldContain("FOREIGN KEY");
    }

    [Fact]
    public void Glued_text_becomes_a_command_and_a_parameter_does_not()
    {
        using var db = new Db();
        const string evil = "' OR '1'='1";
        Injection.CountGlued(db.Connection, evil).ShouldBe(3);
        Injection.CountWithParameter(db.Connection, evil).ShouldBe(0);
    }

    [Fact]
    public void Failed_transaction_leaves_nothing_behind()
    {
        using var db = new Db();
        Should.Throw<SqliteException>(() => Transactions.HandOver(db, newReaderId: 77));
        Returned(db).ShouldBe("");
        Transactions.HandOver(db, newReaderId: 1);
        Returned(db).ShouldBe("2027-02-01");
    }

    private static string? Returned(Db db)
    {
        using var command = db.Connection.CreateCommand();
        command.CommandText = "SELECT ReturnedOn FROM Loans WHERE Id = 3";
        return Convert.ToString(command.ExecuteScalar(), null);
    }
}

public sealed class EfTests : IDisposable
{
    private static readonly DateOnly Today = new(2027, 2, 1);
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public EfTests()
    {
        _connection.Open();
        using var db = Context();
        db.Database.Migrate();
        db.AddRange(new Book("Кобзар", 1840), new Book("Тигролови", 1944), new Book("Лісова пісня", 1911));
        db.SaveChanges();
    }

    [Fact]
    public void Reader_with_loans_survives_a_round_trip()
    {
        using (var db = Context())
        {
            var reader = new Reader("Ганна Лисенко", new Phone("0501112233"));
            reader.Take(bookId: 1, Today).ShouldBeTrue();
            db.Add(reader);
            db.SaveChanges();
        }

        using var fresh = Context();                 // новий контекст: читаємо базу, а не пам'ять
        var loaded = fresh.Readers.Include(r => r.Loans).Single();
        loaded.Phone.ShouldBe(new Phone("0501112233"));
        loaded.Loans.Single().Period.ShouldBe(new Period(Today, new DateOnly(2027, 2, 15)));
    }

    [Fact]
    public void Third_book_is_refused_when_loans_are_loaded()
    {
        using (var db = Context())
        {
            var reader = new Reader("Ганна Лисенко", null);
            reader.Take(1, Today);
            reader.Take(2, Today);
            db.Add(reader);
            db.SaveChanges();
        }

        using var whole = Context();
        whole.Readers.Include(r => r.Loans).Single().Take(3, Today).ShouldBeFalse();
        using var half = Context();
        half.Readers.Single().Take(3, Today).ShouldBeTrue();     // забутий Include: список порожній
    }

    [Fact]
    public void Migrations_match_the_model()
    {
        using var db = Context();
        db.Database.HasPendingModelChanges().ShouldBeFalse();
    }

    public void Dispose() => _connection.Dispose();

    private LibraryContext Context() =>
        new(new DbContextOptionsBuilder<LibraryContext>().UseSqlite(_connection).Options);
}
