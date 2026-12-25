namespace Library;

public readonly record struct Phone(string Digits);

public sealed record Period(DateOnly TakenOn, DateOnly DueOn);

public sealed class Author(string name)
{
    public int Id { get; private set; }

    public string Name { get; private set; } = name;
}

public sealed class Book(string title, int year)
{
    private readonly List<Author> _authors = [];

    public int Id { get; private set; }

    public string Title { get; private set; } = title;

    public int Year { get; private set; } = year;

    /// <summary>Полиця, на якій стоїть книжка. З'явилася у другій версії програми.</summary>
    public string? Shelf { get; private set; }

    public IReadOnlyList<Author> Authors => _authors.AsReadOnly();

    public void AddAuthor(Author author) => _authors.Add(author);
}

public sealed class Reader(string name, Phone? phone)
{
    private readonly List<Loan> _loans = [];

    public int Id { get; private set; }

    public string Name { get; private set; } = name;

    public Phone? Phone { get; private set; } = phone;

    public IReadOnlyList<Loan> Loans => _loans.AsReadOnly();

    /// <summary>Правило бібліотеки: на руках не більше двох книжок.</summary>
    public bool Take(int bookId, DateOnly today)
    {
        if (_loans.Count(l => l.ReturnedOn is null) >= 2)
        {
            return false;
        }

        _loans.Add(new Loan(bookId, new Period(today, today.AddDays(14))));
        return true;
    }

    public void Rename(string name) => Name = name;
}

public sealed class Loan
{
    private Loan()
    {
        Period = null!;                              // заповнить EF Core
    }

    internal Loan(int bookId, Period period) => (BookId, Period) = (bookId, period);

    public int Id { get; private set; }

    public int BookId { get; private set; }

    public Period Period { get; private set; }

    public DateOnly? ReturnedOn { get; private set; }
}
