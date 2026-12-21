using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Lab;

/// <summary>Стан одного екрана: мав би жити, доки екран відкрито.</summary>
public class ScreenState
{
    public string SelectedMember { get; set; } = "";
}

/// <summary>Об'єкт на весь час роботи застосунку.</summary>
public class NotificationCenter(ScreenState state)
{
    public ScreenState State => state;
}

public class CaptiveDependencyTests
{
    [Fact]
    public void Transient_inside_a_singleton_lives_forever()
    {
        var services = new ServiceCollection();
        services.AddTransient<ScreenState>();
        services.AddSingleton<NotificationCenter>();
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<NotificationCenter>().State.SelectedMember = "Олена";

        // Інший екран, інший час, а стан той самий.
        provider.GetRequiredService<NotificationCenter>().State.SelectedMember.ShouldBe("Олена");
    }

    [Fact]
    public void Container_can_catch_the_scoped_variant_itself()
    {
        var services = new ServiceCollection();
        services.AddScoped<ScreenState>();
        services.AddSingleton<NotificationCenter>();

        var error = Should.Throw<AggregateException>(() => services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }));

        error.ToString().ShouldContain("Cannot consume scoped service");
    }
}
