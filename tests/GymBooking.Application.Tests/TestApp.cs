using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Tests.Fakes;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Application.Tests;

/// <summary>
/// Застосунок у мініатюрі: справжня реєстрація AddApplication(), фейкові порти
/// і зупинений годинник. Тест працює так само, як працюватиме ViewModel: через диспетчер.
/// </summary>
public sealed class TestApp : IDisposable
{
    /// <summary>Понеділок, 1 лютого 2027 року, 09:00 за часом студії.</summary>
    public static readonly DateTimeOffset Monday9 = new(2027, 2, 1, 9, 0, 0, TimeSpan.FromHours(2));

    private readonly ServiceProvider _root;
    private readonly IServiceScope _scope;

    public TestApp()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Store);
        services.AddSingleton<TimeProvider>(Clock);
        services.AddLogging(); // журнал дає хост: у застосунку це MAUI, тут — тест
        services.AddApplication();
        services.AddContextIntegration();
        services.AddScoped<IClassSessionRepository, InMemoryClassSessionRepository>();
        services.AddScoped<ITrainerRepository, InMemoryTrainerRepository>();
        services.AddScoped<IHallRepository, InMemoryHallRepository>();
        services.AddScoped<IMemberRepository, InMemoryMemberRepository>();
        services.AddScoped<IMembershipRepository, InMemoryMembershipRepository>();
        services.AddScoped<InMemoryUnitOfWork>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<InMemoryUnitOfWork>());

        _root = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        _scope = _root.CreateScope();
    }

    public InMemoryStore Store { get; } = new();

    public FixedTimeProvider Clock { get; } = new(Monday9);

    public IServiceProvider Services => _scope.ServiceProvider;

    public IDispatcher Dispatcher => Services.GetRequiredService<IDispatcher>();

    public InMemoryUnitOfWork UnitOfWork => Services.GetRequiredService<InMemoryUnitOfWork>();

    public Trainer AddTrainer(string name = "Олена Коваль")
    {
        var trainer = Trainer.Add(TrainerName.Create(name).Value);
        trainer.ClearDomainEvents();
        Store.Trainers.Add(trainer);
        return trainer;
    }

    public Hall AddHall(string name = "Зал 1", int maxCapacity = 20)
    {
        var hall = Hall.Add(HallName.Create(name).Value, Capacity.Create(maxCapacity).Value);
        hall.ClearDomainEvents();
        Store.Halls.Add(hall);
        return hall;
    }

    public ClassSession AddSession(Trainer trainer, Hall hall, DateTimeOffset start, int capacity = 10)
    {
        var session = ClassSession.Schedule(
            SessionTitle.Create("Йога").Value,
            trainer,
            hall,
            TimeSlot.Create(start, TimeSpan.FromHours(1)).Value,
            Capacity.Create(capacity).Value,
            Clock.GetUtcNow()).Value;
        session.ClearDomainEvents();
        Store.Sessions.Add(session);
        return session;
    }

    public Member AddMember(string name = "Ігор Мельник", string phone = "+380671234567")
    {
        var member = Member.Register(PersonName.Create(name).Value, PhoneNumber.Create(phone).Value, Clock.GetUtcNow());
        member.ClearDomainEvents();
        Store.Members.Add(member);
        return member;
    }

    public MembershipAggregate AddMembership(Member member, int? visits = 10, int days = 30, DateOnly? start = null)
    {
        var plan = visits is int v
            ? MembershipPlan.Limited("Стандарт", v, days).Value
            : MembershipPlan.Unlimited("Безліміт", days).Value;
        var membership = MembershipAggregate.Purchase(member.Id, plan, start ?? new DateOnly(2027, 2, 1));
        membership.ClearDomainEvents();
        Store.Memberships.Add(membership);
        return membership;
    }

    public void Dispose()
    {
        _scope.Dispose();
        _root.Dispose();
    }
}
