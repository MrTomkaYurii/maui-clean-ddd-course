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
    public void Handler_is_resolved_wrapped_in_the_validation_decorator()
    {
        using var app = new TestApp();

        var handler = app.Services.GetRequiredService<ICommandHandler<BookSession, BookingOutcome>>();

        handler.ShouldBeOfType<ValidatingCommandHandler<BookSession, BookingOutcome>>();
    }

    [Fact]
    public void Every_handler_in_the_application_assembly_is_registered()
    {
        using var app = new TestApp();
        var handlerInterfaces = ApplicationAssembly.Reference.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && !t.IsGenericTypeDefinition)
            .SelectMany(t => t.GetInterfaces())
            .Where(i => i.IsGenericType && IsHandlerInterface(i.GetGenericTypeDefinition()))
            .Distinct()
            .ToList();

        handlerInterfaces.ShouldNotBeEmpty();
        foreach (var handlerInterface in handlerInterfaces)
        {
            app.Services.GetService(handlerInterface).ShouldNotBeNull($"Не зареєстровано {handlerInterface}.");
        }
    }

    private static bool IsHandlerInterface(Type definition) =>
        definition == typeof(ICommandHandler<>)
        || definition == typeof(ICommandHandler<,>)
        || definition == typeof(IQueryHandler<,>);
}
