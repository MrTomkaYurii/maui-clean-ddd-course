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
/// Реєстрація явна, рядок за рядком: без сканування збірок і без рефлексії,
/// тож її легко читати і вона не ламається під час trimming (лекція 7).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IDispatcher, Dispatcher>();
        services.AddScoped<IDomainEventPublisher, DomainEventPublisher>();

        // Розклад: команди.
        services.AddCommandHandler<AddTrainer, TrainerId, AddTrainerHandler>();
        services.AddCommandHandler<AddHall, HallId, AddHallHandler>();
        services.AddCommandHandler<DeactivateTrainer, DeactivateTrainerHandler>()
            .AddValidator<DeactivateTrainer, DeactivateTrainerValidator>();
        services.AddCommandHandler<ScheduleSession, ClassSessionId, ScheduleSessionHandler>()
            .AddValidator<ScheduleSession, ScheduleSessionValidator>();
        services.AddCommandHandler<BookSession, BookingOutcome, BookSessionHandler>()
            .AddValidator<BookSession, BookSessionValidator>();
        services.AddCommandHandler<CancelBooking, CancelBookingHandler>()
            .AddValidator<CancelBooking, CancelBookingValidator>();
        services.AddCommandHandler<MarkAttendance, MarkAttendanceHandler>()
            .AddValidator<MarkAttendance, MarkAttendanceValidator>();
        services.AddCommandHandler<CancelSession, CancelSessionHandler>()
            .AddValidator<CancelSession, CancelSessionValidator>();
        services.AddCommandHandler<RecordNoShow, RecordNoShowHandler>()
            .AddValidator<RecordNoShow, RecordNoShowValidator>();
        services.AddCommandHandler<LeaveWaitlist, LeaveWaitlistHandler>()
            .AddValidator<LeaveWaitlist, LeaveWaitlistValidator>();

        // Розклад: запити.
        services.AddQueryHandler<GetSchedule, IReadOnlyList<SessionSummaryDto>, GetScheduleHandler>()
            .AddValidator<GetSchedule, GetScheduleValidator>();
        services.AddQueryHandler<GetSessionDetails, SessionDetailsDto, GetSessionDetailsHandler>()
            .AddValidator<GetSessionDetails, GetSessionDetailsValidator>();
        services.AddQueryHandler<GetStudioResources, StudioResourcesDto, GetStudioResourcesHandler>();
        services.AddQueryHandler<GetStudio, StudioDto, GetStudioHandler>();

        // Абонементи.
        services.AddCommandHandler<RegisterMember, MemberId, RegisterMemberHandler>();
        services.AddCommandHandler<PurchaseMembership, MembershipId, PurchaseMembershipHandler>()
            .AddValidator<PurchaseMembership, PurchaseMembershipValidator>();
        services.AddCommandHandler<FreezeMembership, FreezeMembershipHandler>()
            .AddValidator<FreezeMembership, FreezeMembershipValidator>();
        services.AddQueryHandler<GetMemberMemberships, IReadOnlyList<MembershipDto>, GetMemberMembershipsHandler>()
            .AddValidator<GetMemberMemberships, GetMemberMembershipsValidator>();
        services.AddQueryHandler<SearchMembers, IReadOnlyList<MemberSummaryDto>, SearchMembersHandler>()
            .AddValidator<SearchMembers, SearchMembersValidator>();
        services.AddQueryHandler<GetMemberProfile, MemberProfileDto, GetMemberProfileHandler>()
            .AddValidator<GetMemberProfile, GetMemberProfileValidator>();

        // Опубліковані запити Абонементів для інших контекстів (ADR-0006).
        services.AddQueryHandler<CheckVisitAllowance, VisitAllowance, CheckVisitAllowanceHandler>();
        services.AddQueryHandler<GetMemberNames, IReadOnlyDictionary<MemberId, string>, GetMemberNamesHandler>();

        // Політики між контекстами (P2).
        services.AddScoped<ConsumeVisitPolicy>();
        services.AddEventHandler<AttendanceMarked, ConsumeVisitPolicy>();
        services.AddEventHandler<NoShowRecorded, ConsumeVisitPolicy>();
        services.AddEventHandler<LateCancellationRecorded, ConsumeVisitPolicy>();

        return services;
    }

    // Атрибут DynamicallyAccessedMembers на параметрах типу каже інструменту trimming, що конструктори
    // обробника потрібні контейнеру під час виконання (лекція 7, розділ 2.4). Без нього збирання Release
    // попереджає IL2091. Зараз наші збірки trimming не обрізає, але в режимі full, де обрізається все,
    // контейнер міг би не знайти конструктора обробника.

    /// <summary>
    /// Реєструє обробник команди без результату, загорнутий у декоратор валідації.
    /// Контейнер видає за інтерфейсом уже декорований обробник; сам клас обробника
    /// доступний лише за власним типом.
    /// </summary>
    public static IServiceCollection AddCommandHandler<TCommand, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(this IServiceCollection services)
        where TCommand : ICommand
        where THandler : class, ICommandHandler<TCommand>
    {
        services.AddScoped<THandler>();
        services.AddScoped<ICommandHandler<TCommand>>(sp => new ValidatingCommandHandler<TCommand>(
            sp.GetRequiredService<THandler>(), sp.GetServices<IValidator<TCommand>>()));
        return services;
    }

    /// <summary>Те саме для команди з результатом.</summary>
    public static IServiceCollection AddCommandHandler<TCommand, TResult, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(this IServiceCollection services)
        where TCommand : ICommand<TResult>
        where THandler : class, ICommandHandler<TCommand, TResult>
    {
        services.AddScoped<THandler>();
        services.AddScoped<ICommandHandler<TCommand, TResult>>(sp => new ValidatingCommandHandler<TCommand, TResult>(
            sp.GetRequiredService<THandler>(), sp.GetServices<IValidator<TCommand>>()));
        return services;
    }

    /// <summary>Те саме для запиту.</summary>
    public static IServiceCollection AddQueryHandler<TQuery, TResult, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>(this IServiceCollection services)
        where TQuery : IQuery<TResult>
        where THandler : class, IQueryHandler<TQuery, TResult>
    {
        services.AddScoped<THandler>();
        services.AddScoped<IQueryHandler<TQuery, TResult>>(sp => new ValidatingQueryHandler<TQuery, TResult>(
            sp.GetRequiredService<THandler>(), sp.GetServices<IValidator<TQuery>>()));
        return services;
    }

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
