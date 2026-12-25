using GymBooking.Application.Abstractions.Behaviors;
using MediatR;
using GymBooking.Application.Abstractions.Events;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Membership.EventHandlers;
using GymBooking.Application.Membership.FreezeMembership;
using GymBooking.Application.Membership.GetMemberMemberships;
using GymBooking.Application.Membership.CheckVisitAllowance;
using GymBooking.Application.Membership.GetMemberNames;
using GymBooking.Application.Membership.GetMemberProfile;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.AddTrainer;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.CancelBooking;
using GymBooking.Application.Scheduling.CancelSession;
using GymBooking.Application.Scheduling.DeactivateTrainer;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.GetSessionDetails;
using GymBooking.Application.Scheduling.GetStudio;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Application.Scheduling.LeaveWaitlist;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Application.Scheduling.RecordNoShow;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.Scheduling.Events;
using GymBooking.Domain.SharedKernel;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GymBooking.Application;

/// <summary>
/// Реєстрація сервісів шару застосунку в контейнері залежностей.
/// Кожен шар сам знає, що в ньому є, і сам себе реєструє:
/// composition root (MauiProgram) лише викликає AddApplication().
/// Обробники знаходить MediatR, поведінки й валідатори перелічено явно.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddScoped<IDomainEventPublisher, DomainEventPublisher>();

        // Обробники команд і запитів MediatR знаходить сам: скануванням збірки Application.
        // Порядок поведінок має значення: перша зареєстрована стоїть зовні (лекція 3, розділ 3.15).
        services.AddMediatR(configuration =>
        {
            configuration.Lifetime = ServiceLifetime.Scoped;
            configuration.RegisterServicesFromAssembly(ApplicationAssembly.Reference);
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        // Валідатори. Їх викликає ValidationBehavior; забутий рядок виявляє тест.
        services
            .AddValidator<DeactivateTrainer, DeactivateTrainerValidator>()
            .AddValidator<ScheduleSession, ScheduleSessionValidator>()
            .AddValidator<BookSession, BookSessionValidator>()
            .AddValidator<CancelBooking, CancelBookingValidator>()
            .AddValidator<MarkAttendance, MarkAttendanceValidator>()
            .AddValidator<CancelSession, CancelSessionValidator>()
            .AddValidator<RecordNoShow, RecordNoShowValidator>()
            .AddValidator<LeaveWaitlist, LeaveWaitlistValidator>()
            .AddValidator<GetSchedule, GetScheduleValidator>()
            .AddValidator<GetSessionDetails, GetSessionDetailsValidator>()
            .AddValidator<PurchaseMembership, PurchaseMembershipValidator>()
            .AddValidator<FreezeMembership, FreezeMembershipValidator>()
            .AddValidator<GetMemberMemberships, GetMemberMembershipsValidator>()
            .AddValidator<SearchMembers, SearchMembersValidator>()
            .AddValidator<GetMemberProfile, GetMemberProfileValidator>();

        // Політики між контекстами (P2).
        services.AddScoped<ConsumeVisitPolicy>();
        services.AddEventHandler<AttendanceMarked, ConsumeVisitPolicy>();
        services.AddEventHandler<NoShowRecorded, ConsumeVisitPolicy>();
        services.AddEventHandler<LateCancellationRecorded, ConsumeVisitPolicy>();

        return services;
    }

    // Атрибут DynamicallyAccessedMembers на параметрах типу каже інструменту trimming, що конструктори
    // обробника потрібні контейнеру під час виконання (лекція 7, розділ 7.8). Без нього збирання Release
    // попереджає IL2091. Зараз наші збірки trimming не обрізає, але в режимі full, де обрізається все,
    // контейнер міг би не знайти конструктора обробника.

    /// <summary>
    /// Замінює обробник запиту іншим: так Infrastructure підставляє читання просто з бази.
    /// Контейнер видає останню реєстрацію, а поведінки конвеєра лишаються тими самими.
    /// </summary>
    public static IServiceCollection ReplaceQueryHandler<TQuery, TResult, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(this IServiceCollection services)
        where TQuery : IQuery<TResult>
        where THandler : class, IQueryHandler<TQuery, TResult> =>
        services.Replace(ServiceDescriptor.Scoped<IRequestHandler<TQuery, Result<TResult>>, THandler>());

    /// <summary>Додає валідатор до команди або запиту. Валідаторів може бути кілька.</summary>
    public static IServiceCollection AddValidator<T, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TValidator>(this IServiceCollection services)
        where TValidator : class, IValidator<T>
    {
        services.AddSingleton<IValidator<T>, TValidator>();
        return services;
    }

    /// <summary>
    /// Підписує обробник на тип події. Обробник реєструється окремо за власним типом,
    /// щоб один клас міг підписатися на кілька подій і отримати той самий екземпляр.
    /// </summary>
    public static IServiceCollection AddEventHandler<TEvent, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(this IServiceCollection services)
        where TEvent : IDomainEvent
        where THandler : class, IDomainEventHandler<TEvent>
    {
        services.TryAddScoped<THandler>();
        services.AddScoped<IDomainEventSubscription>(sp =>
            new DomainEventSubscription<TEvent>(sp.GetRequiredService<THandler>()));
        return services;
    }
}
