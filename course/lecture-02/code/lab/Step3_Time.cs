using GymBooking.Infrastructure.Time;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StorageLab;

/// <summary>Навчальний рядок розкладу: сам слот, без решти заняття.</summary>
public sealed class SlotRow
{
    private SlotRow()
    {
        Title = "";
        Slot = null!;
    }

    public SlotRow(string title, TimeSlot slot)
    {
        Title = title;
        Slot = slot;
    }

    public int Id { get; private set; }

    public string Title { get; private set; }

    public TimeSlot Slot { get; private set; }
}

/// <summary>Тики UTC: порядок правильний, але зміщення після читання завжди нуль.</summary>
public sealed class UtcTicksConverter()
    : ValueConverter<DateTimeOffset, long>(
        value => value.UtcTicks,
        ticks => new DateTimeOffset(ticks, TimeSpan.Zero));

/// <summary>Тики UTC у базі, година студії в моделі: той самий момент, показаний годинником студії.</summary>
public sealed class StudioTicksConverter()
    : ValueConverter<DateTimeOffset, long>(
        value => value.UtcTicks,
        ticks => ToStudio(ticks))
{
    private static readonly TimeZoneInfo Studio = StudioTimeZone.Resolve();

    public static DateTimeOffset ToStudio(long ticks) =>
        TimeZoneInfo.ConvertTime(new DateTimeOffset(ticks, TimeSpan.Zero), Studio);
}

/// <summary>Один контекст на всі досліди; перетворювач часу задає похідний клас.</summary>
public abstract class SlotContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<SlotRow> Slots => Set<SlotRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<SlotRow>().ComplexProperty(r => r.Slot, slot =>
        {
            slot.Property(t => t.Start).HasColumnName("Start");
            slot.Property(t => t.Duration).HasColumnName("Duration");
        });
    }
}

public sealed class TextTimeContext(DbContextOptions<TextTimeContext> options) : SlotContext(options);

public sealed class BinaryTimeContext(DbContextOptions<BinaryTimeContext> options) : SlotContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }
}

public sealed class UtcTimeContext(DbContextOptions<UtcTimeContext> options) : SlotContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>();
    }
}

public sealed class StudioTimeContext(DbContextOptions<StudioTimeContext> options) : SlotContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<StudioTicksConverter>();
    }
}

public static class Step3
{
    // 31 жовтня 2027 року о 04:00 годинник у Києві повертають на 03:00, тож година між ними минає двічі.
    public static readonly DateTimeOffset BeforeClockChange = new(2027, 10, 31, 3, 40, 0, TimeSpan.FromHours(3));
    public static readonly DateTimeOffset AfterClockChange = new(2027, 10, 31, 3, 20, 0, TimeSpan.FromHours(2));
    public static readonly DateTimeOffset NewYearYoga = new(2027, 1, 1, 0, 30, 0, TimeSpan.FromHours(2));

    public static void Run(TextWriter console)
    {
        Try<TextTimeContext>(console, "Текст (за замовчуванням)", o => new TextTimeContext(o));
        Try<BinaryTimeContext>(console, "DateTimeOffsetToBinaryConverter", o => new BinaryTimeContext(o));
        Try<UtcTimeContext>(console, "Тики UTC", o => new UtcTimeContext(o));
        Try<StudioTimeContext>(console, "Тики UTC, читання в часі студії", o => new StudioTimeContext(o));
    }

    public static (string Order, string Midnight) Try<T>(
        TextWriter console, string title, Func<DbContextOptions<T>, T> open) where T : SlotContext
    {
        using var file = new TempDatabase();
        var options = file.Options<T>();
        using (var db = open(options))
        {
            db.Database.EnsureCreated();
            db.Slots.Add(new SlotRow("раніше", TimeSlot.Create(BeforeClockChange, TimeSpan.FromHours(1)).Value));
            db.Slots.Add(new SlotRow("пізніше", TimeSlot.Create(AfterClockChange, TimeSpan.FromHours(1)).Value));
            db.Slots.Add(new SlotRow("новорічна йога", TimeSlot.Create(NewYearYoga, TimeSpan.FromHours(1)).Value));
            db.SaveChanges();
        }

        using var read = open(options);
        console.WriteLine(title);
        var column = read.Database.SqlQueryRaw<string>(
            "SELECT typeof(Start) || ': ' || Start AS Value FROM Slots WHERE Title = 'новорічна йога'").Single();
        console.WriteLine($"  у колонці      {column}");

        string order;
        try
        {
            order = string.Join(", ", read.Slots
                .Where(r => r.Slot.Start >= BeforeClockChange.AddDays(-1))
                .OrderBy(r => r.Slot.Start).Select(r => r.Title));
        }
        catch (InvalidOperationException ex)
        {
            order = $"{ex.GetType().Name}: LINQ не перекладено в SQL";
        }

        console.WriteLine($"  порядок у SQL  {order}");
        var yoga = read.Slots.Single(r => r.Title == "новорічна йога").Slot;
        var midnight = $"{yoga.Start:yyyy-MM-dd HH:mm zzz}, Date = {yoga.Date:yyyy-MM-dd}";
        console.WriteLine($"  після читання  {midnight}\n");
        return (order, midnight);
    }
}
