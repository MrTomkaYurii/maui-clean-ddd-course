using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StorageLab;

/// <summary>Спроба перша: віддати EF Core доменний клас як є.</summary>
public sealed class NaiveHallContext(DbContextOptions<NaiveHallContext> options) : DbContext(options)
{
    public DbSet<Hall> Halls => Set<Hall>();
}

public sealed class HallIdConverter()
    : ValueConverter<HallId, Guid>(id => id.Value, value => new HallId(value));

public sealed class HallNameConverter()
    : ValueConverter<HallName, string>(name => name.Value, text => HallName.Create(text).Value);

public sealed class CapacityConverter()
    : ValueConverter<Capacity, int>(capacity => capacity.Value, number => Capacity.Create(number).Value);

public sealed class HallConfiguration : IEntityTypeConfiguration<Hall>
{
    public void Configure(EntityTypeBuilder<Hall> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("Halls");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedNever();
        builder.Property(h => h.Name).IsRequired();
        builder.HasIndex(h => h.Name).IsUnique();
        builder.Ignore(h => h.DomainEvents);
    }
}

/// <summary>Спроба друга: домен не змінився, контекст навчили його типів.</summary>
public sealed class HallContext(DbContextOptions<HallContext> options) : DbContext(options)
{
    public DbSet<Hall> Halls => Set<Hall>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        configurationBuilder.Properties<HallId>().HaveConversion<HallIdConverter>();
        configurationBuilder.Properties<HallName>().HaveConversion<HallNameConverter>()
            .HaveMaxLength(HallName.MaxLength);
        configurationBuilder.Properties<Capacity>().HaveConversion<CapacityConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfiguration(new HallConfiguration());
    }
}

public static class Step2
{
    public static Hall SmallHall() =>
        Hall.Add(HallName.Create("Мала зала").Value, Capacity.Create(12).Value);

    public static void Run(TextWriter console)
    {
        using var file = new TempDatabase();
        try
        {
            using var naive = new NaiveHallContext(file.Options<NaiveHallContext>());
            naive.Database.EnsureCreated();
        }
        catch (InvalidOperationException ex)
        {
            console.WriteLine($"Спроба 1: {ex.GetType().Name}\n{ex.Message}\n");
        }

        console.WriteLine("Спроба 2:");
        var options = file.Options<HallContext>(sql => console.WriteLine(sql + "\n"));
        using (var db = new HallContext(options))
        {
            db.Database.EnsureCreated();
            db.Halls.Add(SmallHall());
            db.SaveChanges();
        }

        using (var db = new HallContext(options))
        {
            var name = HallName.Create("Мала зала").Value;
            var hall = db.Halls.Single(h => h.Name == name);
            console.WriteLine($"Прочитано: {hall.Name}, місткість {hall.MaxCapacity}, подій {hall.DomainEvents.Count}");
        }
    }
}
