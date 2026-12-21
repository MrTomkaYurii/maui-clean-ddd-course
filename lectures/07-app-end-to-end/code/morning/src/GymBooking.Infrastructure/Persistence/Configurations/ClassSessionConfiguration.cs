using GymBooking.Domain.Scheduling;
using GymBooking.Infrastructure.Persistence.Conversions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymBooking.Infrastructure.Persistence.Configurations;

/// <summary>
/// Відображення агрегата «Заняття» на три таблиці: ClassSessions, Bookings, WaitlistEntries.
/// Агрегат у пам'яті і агрегат у базі — одне ціле: дочірні рядки існують лише разом із заняттям
/// і видаляються каскадно, а завантажує їх репозиторій разом із коренем (лекція 5, розділ 1.6).
/// </summary>
internal sealed class ClassSessionConfiguration : IEntityTypeConfiguration<ClassSession>
{
    /// <summary>Тіньова колонка з порядком у листі очікування (BR-05: першим переводять того, хто став раніше).</summary>
    public const string WaitlistPosition = "Position";

    /// <summary>Тіньовий зовнішній ключ дочірніх рядків на заняття.</summary>
    public const string SessionForeignKey = "ClassSessionId";

    public const int CancellationReasonMaxLength = 200;

    public void Configure(EntityTypeBuilder<ClassSession> builder)
    {
        builder.ToTable("ClassSessions");
        builder.HasAggregateKey<ClassSession, ClassSessionId>();

        builder.Property(s => s.Title).IsRequired();
        builder.Property(s => s.Capacity).IsRequired();
        builder.Property(s => s.CancellationReason).HasMaxLength(CancellationReasonMaxLength);

        // TimeSlot має два значення, тож це складний тип (complex type): дві колонки в рядку заняття,
        // без власного ключа і без окремої таблиці.
        builder.ComplexProperty(s => s.Slot, slot =>
        {
            // Початок повертається за часом студії: від нього модель рахує дату й годину (BR-15, версія 1.1).
            slot.Property(t => t.Start).HasColumnName("Start").HasConversion<StudioTicksConverter>();
            slot.Property(t => t.Duration).HasColumnName("Duration");
        });

        // Розклад шукає заняття за часом початку, тож колонці Start потрібен індекс. EF Core 10 не вміє
        // оголосити індекс на властивість складного типу (HasIndex(s => s.Slot.Start) кидає виняток),
        // тому індекс IX_ClassSessions_Start додано вручну в міграції InitialCreate (лекція 5, розділ 2.6).

        // Посилання на інші агрегати — лише ідентифікатори (правило 3 Вернона). Навігацій немає,
        // але зовнішні ключі є: база не дасть зберегти заняття з неіснуючим тренером чи залом.
        builder.HasOne<Trainer>().WithMany().HasForeignKey(s => s.TrainerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Hall>().WithMany().HasForeignKey(s => s.HallId).OnDelete(DeleteBehavior.Restrict);

        // Записи: колекція доступна назовні лише для читання, тож EF Core працює з полем _bookings.
        builder.HasMany(s => s.Bookings).WithOne()
            .HasForeignKey(SessionForeignKey)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Bookings)
            .HasField("_bookings")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(s => s.Waitlist).WithOne()
            .HasForeignKey(SessionForeignKey)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(s => s.Waitlist)
            .HasField("_waitlist")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");
        builder.HasEntityKey<Booking, BookingId>();

        // Клієнт належить іншому обмеженому контексту (Абонементи), тому зовнішнього ключа
        // на таблицю Members немає навмисно: контексти можна розвести по різних базах (ADR-0005).
        builder.Property(b => b.MemberId).IsRequired();
        builder.HasIndex(b => b.MemberId);

        // Властивості лише з get (без set) EF Core за угодою не відображає. Якщо їх не вказати явно,
        // колонки просто не буде, і дані мовчки загубляться (типова проблема 4 лекції 5).
        builder.Property(b => b.BookedAt);

        // Рядок замість числа: база читається без довідника, а новий стан у середині enum
        // не зсуне значення вже збережених записів.
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
    }
}

internal sealed class WaitlistEntryConfiguration : IEntityTypeConfiguration<WaitlistEntry>
{
    public void Configure(EntityTypeBuilder<WaitlistEntry> builder)
    {
        builder.ToTable("WaitlistEntries");
        builder.HasEntityKey<WaitlistEntry, WaitlistEntryId>();
        builder.Property(w => w.MemberId).IsRequired();
        builder.Property(w => w.JoinedAt);

        // Порядок елементів списку в пам'яті сам по собі в реляційну таблицю не потрапляє.
        // Позицію записує одиниця роботи перед збереженням, а репозиторій сортує за нею.
        builder.Property<int>(ClassSessionConfiguration.WaitlistPosition);
    }
}
