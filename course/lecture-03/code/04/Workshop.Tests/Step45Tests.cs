using GymBooking.Application;
using GymBooking.Application.Abstractions.Behaviors;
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
    private readonly List<string> _log = [];
    private readonly BookSession _empty = new(Guid.Empty, Guid.Empty);

    private TextLogBehavior<BookSession, Result<BookingOutcome>> Log => new(_log.Add);

    private static ValidationBehavior<BookSession, Result<BookingOutcome>> Validation => new([new BookSessionValidator()]);

    private static Task<Result<BookingOutcome>> Handler(CancellationToken cancellationToken) =>
        throw new InvalidOperationException("До обробника команда не мала дійти.");

    [Fact]
    public async Task Outer_log_sees_commands_rejected_by_validation()
    {
        // Журнал -> валідація -> обробник: саме такий ланцюг складає MediatR.
        await Log.Handle(_empty, ct => Validation.Handle(_empty, Handler, ct), CancellationToken.None);

        _log.ShouldBe(["BookSession: початок", "BookSession: відмова Validation"]);
    }

    [Fact]
    public async Task Inner_log_does_not_see_them()
    {
        // Валідація -> журнал -> обробник: відхилена команда до журналу не доходить.
        await Validation.Handle(_empty, ct => Log.Handle(_empty, Handler, ct), CancellationToken.None);

        _log.ShouldBeEmpty();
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
