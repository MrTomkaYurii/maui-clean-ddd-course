using GymBooking.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GymBooking.Infrastructure.Persistence.Configurations;

/// <summary>Налаштування, однакові для всіх сутностей і коренів агрегатів.</summary>
internal static class AggregateConfiguration
{
    /// <summary>
    /// Ключ сутності. Ідентифікатор створює домен (<c>Guid.CreateVersion7</c>), а не база.
    /// Без <c>ValueGeneratedNever</c> EF Core вважав би сутність з уже заданим ключем
    /// наявною і замість INSERT виконав би UPDATE (типова проблема 3 лекції 5).
    /// </summary>
    public static void HasEntityKey<TEntity, TId>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : Entity<TId>
        where TId : struct, IEquatable<TId>
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
    }

    /// <summary>Ключ кореня агрегата. Список подій живе лише в пам'яті і в таблицю не потрапляє.</summary>
    public static void HasAggregateKey<TAggregate, TId>(this EntityTypeBuilder<TAggregate> builder)
        where TAggregate : AggregateRoot<TId>
        where TId : struct, IEquatable<TId>
    {
        builder.HasEntityKey<TAggregate, TId>();
        builder.Ignore(a => a.DomainEvents);
    }
}
