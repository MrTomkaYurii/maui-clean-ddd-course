using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;
using GymBooking.Infrastructure.Persistence.Conversions;
using GymBooking.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Infrastructure.Persistence;

/// <summary>
/// Контекст бази даних GymBooking. Один контекст на обидва обмежені контексти, бо застосунок
/// працює з однією локальною базою SQLite; межу між ними тримають модель і конфігурації,
/// а не окремі файли (лекція 2, розділ 2.11).
/// </summary>
/// <remarks>
/// Набори <see cref="DbSet{TEntity}"/> є лише для коренів агрегатів і таблиці outbox.
/// Записи (<see cref="Booking"/>) і лист очікування не мають власних наборів:
/// дістатися до них можна тільки через <see cref="ClassSession"/>, як і в домені.
/// </remarks>
public sealed class GymBookingDbContext(DbContextOptions<GymBookingDbContext> options) : DbContext(options)
{
    /// <summary>Назва тіньової властивості з версією агрегата (токен паралельного доступу).</summary>
    public const string VersionProperty = "Version";

    public DbSet<ClassSession> ClassSessions => Set<ClassSession>();

    public DbSet<Trainer> Trainers => Set<Trainer>();

    public DbSet<Hall> Halls => Set<Hall>();

    public DbSet<Member> Members => Set<Member>();

    public DbSet<MembershipAggregate> Memberships => Set<MembershipAggregate>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampSearchKeys();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampSearchKeys();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Версія 1.1: ключі пошуку й сортування обчислюються з імені й телефону перед кожним збереженням клієнта.
    /// Так колонка не може розійтися з даними, хоч би який сценарій змінив клієнта.
    /// </summary>
    private void StampSearchKeys()
    {
        foreach (var entry in ChangeTracker.Entries<Member>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Property<string>(MemberSearchKey.PropertyName).CurrentValue = MemberSearchKey.For(entry.Entity);
                entry.Property<string>(MemberSearchKey.SortPropertyName).CurrentValue = MemberSearch.SortKey(entry.Entity.Name.Value);
            }
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        // Ідентифікатори: один перетворювач на тип, а не на кожну властивість.
        configurationBuilder.Properties<ClassSessionId>().HaveConversion<ClassSessionIdConverter>();
        configurationBuilder.Properties<BookingId>().HaveConversion<BookingIdConverter>();
        configurationBuilder.Properties<WaitlistEntryId>().HaveConversion<WaitlistEntryIdConverter>();
        configurationBuilder.Properties<TrainerId>().HaveConversion<TrainerIdConverter>();
        configurationBuilder.Properties<HallId>().HaveConversion<HallIdConverter>();
        configurationBuilder.Properties<MemberId>().HaveConversion<MemberIdConverter>();
        configurationBuilder.Properties<MembershipId>().HaveConversion<MembershipIdConverter>();

        // Value objects з одним значенням; довжини беруться з констант домену.
        configurationBuilder.Properties<SessionTitle>().HaveConversion<SessionTitleConverter>()
            .HaveMaxLength(SessionTitle.MaxLength);
        configurationBuilder.Properties<TrainerName>().HaveConversion<TrainerNameConverter>()
            .HaveMaxLength(TrainerName.MaxLength);
        configurationBuilder.Properties<HallName>().HaveConversion<HallNameConverter>()
            .HaveMaxLength(HallName.MaxLength);
        configurationBuilder.Properties<Capacity>().HaveConversion<CapacityConverter>();
        configurationBuilder.Properties<PersonName>().HaveConversion<PersonNameConverter>()
            .HaveMaxLength(PersonName.MaxLength);
        configurationBuilder.Properties<PhoneNumber>().HaveConversion<PhoneNumberConverter>()
            .HaveMaxLength(13);

        // Час: тики UTC, щоб SQLite міг порівнювати і впорядковувати значення.
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcTicksConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GymBookingDbContext).Assembly);

        // Кожен корінь агрегата отримує тіньову версію. EF Core додає її до WHERE в UPDATE і DELETE:
        // якщо рядок тим часом змінили, оновлено 0 рядків, і збереження завершиться конфліктом.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(t => typeof(IHasDomainEvents).IsAssignableFrom(t.ClrType)))
        {
            modelBuilder.Entity(entityType.ClrType)
                .Property<int>(VersionProperty)
                .IsConcurrencyToken();
        }
    }
}
