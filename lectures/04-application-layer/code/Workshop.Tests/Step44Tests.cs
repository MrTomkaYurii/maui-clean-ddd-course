using GymBooking.Application;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Workshop.Step43_Question;
using GymBooking.Workshop.Step44_Door;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Workshop.Tests;

public sealed class Step44Tests
{
    [Fact]
    public async Task Message_type_finds_its_handler()
    {
        var dispatcher = new TinyDispatcher();
        dispatcher.Register<GetDay, string>(q => Task.FromResult($"розклад на {q.Day:dd.MM}"));

        (await dispatcher.SendAsync<string>(new GetDay(new DateOnly(2027, 1, 18)))).ShouldBe("розклад на 18.01");
    }

    [Fact]
    public async Task Forgotten_registration_fails_only_when_the_button_is_pressed()
    {
        var error = await Should.ThrowAsync<InvalidOperationException>(
            () => new TinyDispatcher().SendAsync<string>(new GetDay(new DateOnly(2027, 1, 18))));

        error.Message.ShouldBe("Немає обробника для GetDay.");
    }

    [Fact]
    public void Container_reports_a_missing_handler_by_its_interface()
    {
        // MediatR підключено, але шукає обробники не в тій збірці.
        using var empty = new ServiceCollection()
            .AddScoped<IDispatcher, Dispatcher>()
            .AddMediatR(c => c.RegisterServicesFromAssembly(typeof(TinyDispatcher).Assembly))
            .BuildServiceProvider();
        using var scope = empty.CreateScope();

        var error = Should.Throw<InvalidOperationException>(() =>
        {
            _ = scope.ServiceProvider.GetRequiredService<IDispatcher>()
                .SendAsync(new GymBooking.Application.Scheduling.CancelBooking.CancelBooking(Guid.NewGuid(), Guid.NewGuid()));
        });

        error.Message.ShouldStartWith("No service for type 'MediatR.IRequestHandler`2");
    }
}
