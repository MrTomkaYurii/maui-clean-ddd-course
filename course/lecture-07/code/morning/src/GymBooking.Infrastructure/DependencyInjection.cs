using GymBooking.Application;
using GymBooking.Application.Diagnostics.GetFailedEvents;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.Ports;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Infrastructure.Persistence;
using GymBooking.Infrastructure.Persistence.Outbox;
using GymBooking.Infrastructure.Persistence.Queries;
using GymBooking.Infrastructure.Persistence.Repositories;
using GymBooking.Infrastructure.Scheduling;
using GymBooking.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GymBooking.Infrastructure;

/// <summary>
/// Реєстрація адаптерів інфраструктури: база SQLite через EF Core і шари захисту між контекстами.
/// Викликати після <c>AddApplication()</c>: обробники розкладу і пошуку клієнтів з SQL
/// заміняють обробники шару застосунку, а заміна працює, лише якщо реєстрація йде пізніше.
/// </summary>
public static class DependencyInjection
{
    /// <param name="connectionString">Рядок підключення SQLite, наприклад «Data Source=/шлях/gymbooking.db3».</param>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        // Годинник студії замінює системний, який зареєстрував AddApplication (лекція 5, розділ 5.11).
        services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new StudioTimeProvider(StudioTimeZone.Resolve())));

        return services
            .AddPersistence(options => options.UseSqlite(connectionString))
            .AddContextIntegration();
    }

    /// <summary>
    /// DbContext, репозиторії, одиниця роботи, outbox і моделі читання. Параметр дає тестам
    /// підставити власне підключення (наприклад, базу SQLite в оперативній пам'яті).
    /// Усе зареєстровано як scoped: одна операція — один DbContext і одна транзакція (лекція 3, розділ 3.15).
    /// </summary>
    public static IServiceCollection AddPersistence(
        this IServiceCollection services, Action<DbContextOptionsBuilder> configureDatabase)
    {
        services.AddDbContext<GymBookingDbContext>(configureDatabase);

        services.AddScoped<IClassSessionRepository, EfClassSessionRepository>();
        services.AddScoped<ITrainerRepository, EfTrainerRepository>();
        services.AddScoped<IHallRepository, EfHallRepository>();
        services.AddScoped<IMemberRepository, EfMemberRepository>();
        services.AddScoped<IMembershipRepository, EfMembershipRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        services.AddScoped<OutboxDispatcher>();
        services.AddScoped<OutboxProcessor>(sp => new OutboxProcessor(
            sp.GetRequiredService<GymBookingDbContext>(), sp.GetRequiredService<OutboxDispatcher>()));
        services.AddScoped<DatabaseInitializer>(sp => new DatabaseInitializer(
            sp.GetRequiredService<GymBookingDbContext>(),
            sp.GetRequiredService<OutboxProcessor>(),
            sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<DatabaseInitializer>>()));

        // CQRS рівня 1: запит розкладу читає проєкцію просто з бази (лекція 2, розділ 2.16).
        services.ReplaceQueryHandler<GetSchedule, IReadOnlyList<SessionSummaryDto>, EfGetScheduleHandler>();

        // Версія 1.1: пошук клієнтів теж читає базу напряму (лекція 7, розділ 7.13).
        services.ReplaceQueryHandler<SearchMembers, IReadOnlyList<MemberSummaryDto>, EfSearchMembersHandler>();

        // Невдалі події бачить людина, а не лише журнал (лекція 7, розділ 7.8).
        services.ReplaceQueryHandler<GetFailedEvents, IReadOnlyList<FailedEventDto>, EfGetFailedEventsHandler>();
        return services;
    }

    /// <summary>Адаптери між контекстами окремо: тести шару застосунку підключають лише їх.</summary>
    public static IServiceCollection AddContextIntegration(this IServiceCollection services)
    {
        services.AddScoped<IMembershipGateway, MembershipGateway>();
        services.AddScoped<IMemberDirectory, MemberDirectory>();
        return services;
    }
}
