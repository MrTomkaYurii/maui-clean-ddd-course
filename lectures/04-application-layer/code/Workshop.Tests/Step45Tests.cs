using GymBooking.Application;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Tests.Fakes;
using GymBooking.Domain.Membership;
using GymBooking.Workshop.Step45_Checks;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Workshop.Tests;

public sealed class Step45Tests
{
    [Fact]
    public async Task Outer_log_sees_commands_rejected_by_validation()
    {
        using var app = new TestApp();
        var log = new List<string>();
        var validated = app.Services.GetRequiredService<ICommandHandler<BookSession, BookingOutcome>>();
        var logged = new LoggingCommandHandler<BookSession, BookingOutcome>(validated, log.Add);

        await logged.HandleAsync(new BookSession(Guid.Empty, Guid.Empty));

        log.ShouldBe(["BookSession: початок", "BookSession: відмова Validation"]);
    }

    [Fact]
    public async Task Inner_log_does_not_see_them()
    {
        using var app = new TestApp();
        var log = new List<string>();
        var logged = new LoggingCommandHandler<BookSession, BookingOutcome>(
            app.Services.GetRequiredService<BookSessionHandler>(), log.Add);
        var validated = new ValidatingCommandHandler<BookSession, BookingOutcome>(logged, [new BookSessionValidator()]);

        await validated.HandleAsync(new BookSession(Guid.Empty, Guid.Empty));

        log.ShouldBeEmpty();
    }

    [Fact]
    public void Validator_with_a_repository_does_not_pass_the_container_check()
    {
        var services = new ServiceCollection();
        services.AddSingleton<InMemoryStore>();
        services.AddScoped<IMemberRepository, InMemoryMemberRepository>();
        services.AddValidator<RegisterMember, GreedyValidator>();

        var error = Should.Throw<AggregateException>(() => services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }));

        error.Message.ShouldContain("Cannot consume scoped service 'GymBooking.Domain.Membership.IMemberRepository' from singleton");
    }
}
