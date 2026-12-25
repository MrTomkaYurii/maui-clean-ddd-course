using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Library;

public sealed class LibraryContext(DbContextOptions<LibraryContext> options) : DbContext(options)
{
    public DbSet<Book> Books => Set<Book>();

    public DbSet<Reader> Readers => Set<Reader>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Phone>().HaveConversion<PhoneConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Book>(book =>
        {
            book.Property(b => b.Title).HasMaxLength(200);
            book.HasMany(b => b.Authors).WithMany();
        });

        modelBuilder.Entity<Reader>(reader =>
        {
            reader.HasIndex(r => r.Phone).IsUnique();
            reader.HasMany(r => r.Loans).WithOne().HasForeignKey("ReaderId").IsRequired();
        });

        modelBuilder.Entity<Loan>(loan =>
        {
            loan.HasOne<Book>().WithMany().HasForeignKey(l => l.BookId);
            loan.ComplexProperty(l => l.Period, period =>
            {
                period.Property(p => p.TakenOn).HasColumnName("TakenOn");
                period.Property(p => p.DueOn).HasColumnName("DueOn");
            });
        });
    }
}

public sealed class PhoneConverter()
    : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<Phone, string>(
        phone => phone.Digits, text => new Phone(text));

/// <summary>Потрібна лише командам dotnet ef.</summary>
public sealed class LibraryContextFactory : IDesignTimeDbContextFactory<LibraryContext>
{
    public LibraryContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<LibraryContext>().UseSqlite("Data Source=library.db").Options);
}
