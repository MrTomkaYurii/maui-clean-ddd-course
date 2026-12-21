namespace StorageLab;

// Навмисно спрощені класи: ключ типу Guid, як у більшості навчальних прикладів.
public sealed class PlainSession
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public List<PlainBooking> Bookings { get; } = [];
}

public sealed class PlainBooking
{
    public Guid Id { get; init; } = Guid.CreateVersion7();   // ключ створив домен

    public string Member { get; init; } = "";
}

public sealed class PlainKeyContext(DbContextOptions<PlainKeyContext> options) : DbContext(options)
{
    public DbSet<PlainSession> Sessions => Set<PlainSession>();
}

public sealed class DomainKeyContext(DbContextOptions<DomainKeyContext> options) : DbContext(options)
{
    public DbSet<PlainSession> Sessions => Set<PlainSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<PlainSession>().Property(s => s.Id).ValueGeneratedNever();
        modelBuilder.Entity<PlainBooking>().Property(b => b.Id).ValueGeneratedNever();
    }
}

public static class Step2b
{
    public static void Run(TextWriter console)
    {
        using (var file = new TempDatabase())
        {
            Add(console, "За угодою", () => new PlainKeyContext(file.Options<PlainKeyContext>()), db => db.Sessions);
        }

        using (var file = new TempDatabase())
        {
            Add(console, "ValueGeneratedNever", () => new DomainKeyContext(file.Options<DomainKeyContext>()), db => db.Sessions);
        }
    }

    private static void Add<T>(TextWriter console, string title, Func<T> open, Func<T, DbSet<PlainSession>> set)
        where T : DbContext
    {
        using (var db = open())
        {
            db.Database.EnsureCreated();
            set(db).Add(new PlainSession());
            db.SaveChanges();
        }

        using (var db = open())
        {
            var session = set(db).Include(s => s.Bookings).Single();
            var booking = new PlainBooking { Member = "Олена" };
            session.Bookings.Add(booking);               // заняття вже в базі, запис новий
            db.ChangeTracker.DetectChanges();
            console.WriteLine($"{title}: стан нового запису {db.Entry(booking).State}");
            try
            {
                db.SaveChanges();
                console.WriteLine("  збережено");
            }
            catch (DbUpdateConcurrencyException ex)
            {
                console.WriteLine($"  {ex.GetType().Name}: {ex.Message.Split('.')[0]}.");
            }
        }
    }
}
