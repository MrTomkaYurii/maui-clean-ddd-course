using GymBooking.Application.Abstractions.Behaviors;
using GymBooking.Application.Diagnostics.GetFailedEvents;
using GymBooking.Application.Scheduling.CancelBooking;
using GymBooking.Domain.SharedKernel;
using MediatR;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.Scheduling;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Application.Tests.Messaging;

public sealed class DispatcherAndValidationTests
{
    [Fact]
    public async Task Invalid_command_is_rejected_before_the_handler_runs()
    {
        using var app = new TestApp();

        var result = await app.Dispatcher.SendAsync<BookSession, BookingOutcome>(new BookSession(Guid.Empty, Guid.Empty));

        result.ShouldFailWith(ValidationErrors.Code);
        app.UnitOfWork.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task All_validation_errors_are_reported_together()
    {
        using var app = new TestApp();
        var command = new ScheduleSession("Йога", Guid.Empty, Guid.Empty, TestApp.Monday9.AddDays(1), TimeSpan.FromHours(1), 10);

        var result = await app.Dispatcher.SendAsync<ScheduleSession, ClassSessionId>(command);

        result.ShouldFailWith(ValidationErrors.Code);
        result.Error.Message.ShouldContain("тренера");
        result.Error.Message.ShouldContain("зал");
    }

    [Fact]
    public void Validation_is_the_innermost_behavior_and_logging_the_outermost()
    {
        using var app = new TestApp();

        var behaviors = app.Services
            .GetServices<IPipelineBehavior<BookSession, Result<BookingOutcome>>>()
            .Select(b => b.GetType().GetGenericTypeDefinition());

        behaviors.ShouldBe([typeof(LoggingBehavior<,>), typeof(ValidationBehavior<,>)]);
    }

    [Fact]
    public async Task Command_without_a_result_goes_through_the_same_validation()
    {
        using var app = new TestApp();

        var result = await app.Dispatcher.SendAsync(new CancelBooking(Guid.Empty, Guid.Empty));

        result.ShouldFailWith(ValidationErrors.Code);
        app.UnitOfWork.SaveCount.ShouldBe(0);
    }

    [Fact]
    public void Every_message_has_exactly_one_handler()
    {
        using var app = new TestApp();
        var messages = ConcreteTypes()
            .SelectMany(t => t.GetInterfaces(), (type, contract) => (type, contract))
            .Where(x => x.contract.IsGenericType && x.contract.GetGenericTypeDefinition() == typeof(IRequest<>))
            // Невдалі події читає лише інфраструктура: обробник реєструє AddInfrastructure, його стереже FailedEventsTests.
            .Where(x => x.type != typeof(GetFailedEvents))
            .ToList();

        messages.ShouldNotBeEmpty();
        foreach (var (type, contract) in messages)
        {
            var handler = typeof(IRequestHandler<,>).MakeGenericType(type, contract.GetGenericArguments()[0]);
            app.Services.GetServices(handler).Count().ShouldBe(1, $"Обробників для {type.Name} має бути рівно один.");
        }
    }

    [Fact]
    public void Every_validator_is_registered()
    {
        using var app = new TestApp();
        var validators = ConcreteTypes()
            .SelectMany(t => t.GetInterfaces(), (type, contract) => (type, contract))
            .Where(x => x.contract.IsGenericType && x.contract.GetGenericTypeDefinition() == typeof(IValidator<>))
            .ToList();

        validators.ShouldNotBeEmpty();
        foreach (var (type, contract) in validators)
        {
            app.Services.GetServices(contract).ShouldContain(v => v!.GetType() == type, $"Не зареєстровано {type.Name}.");
        }
    }

    private static IEnumerable<Type> ConcreteTypes() => ApplicationAssembly.Reference.GetTypes()
        .Where(t => t is { IsClass: true, IsAbstract: false } && !t.IsGenericTypeDefinition);
}
