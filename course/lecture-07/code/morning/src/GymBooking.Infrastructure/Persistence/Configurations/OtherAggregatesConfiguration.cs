using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;
using GymBooking.Infrastructure.Persistence.Conversions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Infrastructure.Persistence.Configurations;

internal sealed class TrainerConfiguration : IEntityTypeConfiguration<Trainer>
{
    public void Configure(EntityTypeBuilder<Trainer> builder)
    {
        builder.ToTable("Trainers");
        builder.HasAggregateKey<Trainer, TrainerId>();
        builder.Property(t => t.Name).IsRequired();
    }
}

internal sealed class HallConfiguration : IEntityTypeConfiguration<Hall>
{
    public void Configure(EntityTypeBuilder<Hall> builder)
    {
        builder.ToTable("Halls");
        builder.HasAggregateKey<Hall, HallId>();
        builder.Property(h => h.Name).IsRequired();
        builder.Property(h => h.MaxCapacity).IsRequired();

        // Сценарій AddHall перевіряє унікальність назви, а індекс страхує від двох одночасних додавань.
        builder.HasIndex(h => h.Name).IsUnique();
    }
}

internal sealed class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable("Members");
        builder.HasAggregateKey<Member, MemberId>();
        builder.Property(m => m.Name).IsRequired();
        builder.Property(m => m.Phone).IsRequired();

        // Властивість лише з get: за угодою EF Core такі властивості не відображає, тож указуємо явно.
        builder.Property(m => m.RegisteredAt);

        // BR-13 «один телефон — один клієнт». Сценарій RegisterMember перевіряє правило заздалегідь,
        // унікальний індекс закриває вікно між перевіркою і збереженням.
        builder.HasIndex(m => m.Phone).IsUnique();

        // Версія 1.1: ключ пошуку. Індекс не допоміг би: пошук «містить» (instr) переглядає всі рядки,
        // а для студії з тисячею клієнтів це частки мілісекунди.
        builder.Property<string>(MemberSearchKey.PropertyName).HasMaxLength(MemberSearchKey.MaxLength).IsRequired();

        // Сортування за абеткою в SQL: BINARY-порядок цього ключа збігається з українською абеткою.
        // Індекс тут корисний: перша сторінка списку (порожній пошук) читається з нього вже впорядкованою.
        builder.Property<string>(MemberSearchKey.SortPropertyName).HasMaxLength(MemberSearchKey.MaxLength).IsRequired();
        builder.HasIndex(MemberSearchKey.SortPropertyName);
    }
}

internal sealed class MembershipConfiguration : IEntityTypeConfiguration<MembershipAggregate>
{
    public void Configure(EntityTypeBuilder<MembershipAggregate> builder)
    {
        builder.ToTable("Memberships");
        builder.HasAggregateKey<MembershipAggregate, MembershipId>();

        // Клієнт і абонемент живуть в одному контексті, тож зовнішній ключ доречний.
        builder.HasOne<Member>().WithMany().HasForeignKey(m => m.MemberId).OnDelete(DeleteBehavior.Restrict);

        builder.ComplexProperty(m => m.Plan, plan =>
        {
            plan.Property(p => p.Name).HasColumnName("PlanName").HasMaxLength(60);
            plan.Property(p => p.Visits).HasColumnName("PlanVisits");
            plan.Property(p => p.DurationDays).HasColumnName("PlanDurationDays");

            // Версія 1.1: порожня колонка означає «без обмеження годин», як і було до оновлення.
            plan.Property(p => p.StartsBefore).HasColumnName("PlanStartsBefore");
        });
        builder.ComplexProperty(m => m.Validity, period =>
        {
            period.Property(p => p.Start).HasColumnName("ValidFrom");
            period.Property(p => p.End).HasColumnName("ValidTo");
        });

        // Необов'язковий складний тип: обидві колонки порожні, доки абонемент не заморожували.
        builder.ComplexProperty(m => m.FreezePeriod, period =>
        {
            period.Property(p => p.Start).HasColumnName("FrozenFrom");
            period.Property(p => p.End).HasColumnName("FrozenTo");
        });

        // Записи, за які списано візит (I3, ідемпотентність P2). Назовні — обгортка лише для читання,
        // тож відображаємо закрите поле, а властивість пропускаємо.
        builder.Ignore(m => m.ConsumedBookings);
        builder.Property<HashSet<Guid>>("_consumedBookings")
            .HasColumnName("ConsumedBookings")
            .HasConversion(GuidSetConversion.Converter, GuidSetConversion.Comparer)
            .IsRequired();
    }
}
