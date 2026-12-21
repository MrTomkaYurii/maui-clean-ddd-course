using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Lab;

/// <summary>Верхівка графа: екран, якому потрібен розклад.</summary>
public class ScheduleScreen(DaySchedule schedule)
{
    public string Text => schedule.DescribeFreeSessions(new DateOnly(2027, 1, 18));
}

public class CompositionTests
{
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IScheduleSource, InMemoryScheduleSource>();
        services.AddTransient<DaySchedule>();
        services.AddTransient<ScheduleScreen>();
        return services.BuildServiceProvider();
    }

    [Fact]
    public void Container_builds_the_same_graph_as_we_do_by_hand()
    {
        // Руками: порядок створення пишемо самі, від глибини до поверхні.
        IScheduleSource source = new InMemoryScheduleSource();
        var schedule = new DaySchedule(source);
        var byHand = new ScheduleScreen(schedule);

        // Контейнером: описали, що чим реалізовано, порядок він знайшов сам.
        using var provider = BuildProvider();
        var byContainer = provider.GetRequiredService<ScheduleScreen>();

        byContainer.Text.ShouldBe(byHand.Text);
    }

    [Fact]
    public void Singleton_is_shared_and_transient_is_new()
    {
        using var provider = BuildProvider();

        provider.GetRequiredService<IScheduleSource>()
            .ShouldBeSameAs(provider.GetRequiredService<IScheduleSource>());
        provider.GetRequiredService<ScheduleScreen>()
            .ShouldNotBeSameAs(provider.GetRequiredService<ScheduleScreen>());
    }

    [Fact]
    public void Forgotten_registration_is_found_only_at_run_time()
    {
        var services = new ServiceCollection();
        services.AddTransient<DaySchedule>();   // а IScheduleSource забули
        using var provider = services.BuildServiceProvider();

        var error = Should.Throw<InvalidOperationException>(() => provider.GetRequiredService<DaySchedule>());

        error.Message.ShouldContain("Unable to resolve service for type 'GymBooking.Lab.IScheduleSource'");
    }
}
