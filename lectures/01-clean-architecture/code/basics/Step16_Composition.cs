// Крок 1.6. Збирання об'єктів: спершу руками, потім контейнером.
using Basics.Step15;
using Microsoft.Extensions.DependencyInjection;

namespace Basics.Step16;

public class ScheduleScreen(DaySchedule schedule)
{
    public string Text => schedule.Describe(new DateOnly(2027, 1, 18));
}

public static class Demo
{
    public static void Run()
    {
        // Руками: порядок створення пишемо самі.
        IScheduleSource source = new InMemoryScheduleSource();
        var schedule = new DaySchedule(source);
        var byHand = new ScheduleScreen(schedule);

        // Контейнером: описуємо, що чим реалізовано, а порядок він знаходить за конструкторами.
        var services = new ServiceCollection();
        services.AddSingleton<IScheduleSource, InMemoryScheduleSource>();
        services.AddTransient<DaySchedule>();
        services.AddTransient<ScheduleScreen>();
        using var provider = services.BuildServiceProvider();
        var byContainer = provider.GetRequiredService<ScheduleScreen>();

        Check.That(byHand.Text == byContainer.Text, "ручне збирання і контейнер дають той самий екран");

        Check.That(ReferenceEquals(provider.GetRequiredService<IScheduleSource>(),
            provider.GetRequiredService<IScheduleSource>()), "singleton: джерело одне");
        Check.That(!ReferenceEquals(byContainer, provider.GetRequiredService<ScheduleScreen>()),
            "transient: екран щоразу новий");

        // Забута реєстрація: помилка з'являється під час роботи, а не компіляції.
        var incomplete = new ServiceCollection().AddTransient<DaySchedule>().BuildServiceProvider();
        try
        {
            incomplete.GetRequiredService<DaySchedule>();
            Check.That(false, "мала бути помилка");
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"     {ex.Message}");
        }
    }
}
