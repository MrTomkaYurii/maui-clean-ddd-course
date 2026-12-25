using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Library;

public static class EfTour
{
    private static readonly DateOnly Today = new(2027, 2, 1);

    /// <summary>Схема, яку EF Core вивів із класів.</summary>
    public static void Schema(TextWriter output)
    {
        using var connection = Open();
        using var db = new LibraryContext(Options(connection, _ => { }));
        output.WriteLine(db.Database.GenerateCreateScript().ReplaceLineEndings("\n").Trim());
    }

    public static void Tracking(TextWriter output)
    {
        using var connection = Prepare();
        using var db = new LibraryContext(Options(connection, s => output.WriteLine(s + "\n")));

        output.WriteLine("-- 1. Читаємо читачку разом з її видачами\n");
        var reader = db.Readers.Include(r => r.Loans).Single(r => r.Name == "Ганна Лисенко");

        output.WriteLine("-- 2. Змінюємо об'єкти, бази не торкаємося\n");
        reader.Rename("Ганна Мельник");
        reader.Take(bookId: 2, Today);
        db.ChangeTracker.DetectChanges();
        foreach (var entry in db.ChangeTracker.Entries())
        {
            output.WriteLine($"{entry.Entity.GetType().Name,-7} {entry.State}");
        }

        output.WriteLine("\n-- 3. SaveChanges\n");
        db.SaveChanges();
    }

    public static void Queries(TextWriter output)
    {
        using var connection = Prepare();
        using var db = new LibraryContext(Options(connection, _ => { }));

        var query = db.Books
            .Where(b => b.Year >= 1900)
            .OrderBy(b => b.Title)
            .Select(b => new { b.Title, Authors = b.Authors.Count });

        output.WriteLine(query.ToQueryString().ReplaceLineEndings("\n"));
        output.WriteLine();
        foreach (var row in query)
        {
            output.WriteLine($"{row.Title}, авторів {row.Authors}");
        }
    }

    public static void NPlusOne(TextWriter output)
    {
        using var connection = Prepare();
        var commands = 0;
        using var db = new LibraryContext(Options(connection, _ => commands++));

        foreach (var book in db.Books.AsNoTracking().ToList())
        {
            _ = db.Books.Where(b => b.Id == book.Id).Select(b => b.Authors.Count).Single();
        }

        output.WriteLine($"запит у циклі:  команд {commands}");
        commands = 0;
        _ = db.Books.Select(b => new { b.Title, Authors = b.Authors.Count }).ToList();
        output.WriteLine($"одна проєкція:  команд {commands}");
    }

    private static SqliteConnection Open()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        return connection;
    }

    private static SqliteConnection Prepare()
    {
        var connection = Open();
        using var db = new LibraryContext(Options(connection, _ => { }));
        db.Database.EnsureCreated();
        var twelve = new Book("Дванадцять стільців", 1928);
        twelve.AddAuthor(new Author("Ілля Ільф"));
        twelve.AddAuthor(new Author("Євген Петров"));
        var song = new Book("Лісова пісня", 1911);
        song.AddAuthor(new Author("Леся Українка"));
        var kobzar = new Book("Кобзар", 1840);
        kobzar.AddAuthor(new Author("Тарас Шевченко"));
        db.AddRange(twelve, song, kobzar, new Reader("Ганна Лисенко", new Phone("0501112233")));
        db.SaveChanges();
        return connection;
    }

    private static DbContextOptions<LibraryContext> Options(SqliteConnection connection, Action<string> log) =>
        new DbContextOptionsBuilder<LibraryContext>()
            .UseSqlite(connection)
            .LogTo(m => log(m.ReplaceLineEndings("\n")[(m.ReplaceLineEndings("\n").IndexOf('\n') + 1)..]),
                [RelationalEventId.CommandExecuted], LogLevel.Information, DbContextLoggerOptions.None)
            .Options;
}
