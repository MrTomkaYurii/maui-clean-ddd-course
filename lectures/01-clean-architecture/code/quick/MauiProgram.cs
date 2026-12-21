namespace GymBooking.Quick;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        return builder.Build();
    }
}

public class App : Application
{
    // Дві версії поруч: до двох змін від власниці і після них.
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var tabs = new TabbedPage();
        tabs.Children.Add(new V1.SchedulePage { Title = "Розклад 1" });
        tabs.Children.Add(new V1.MemberPage { Title = "Клієнт 1" });
        tabs.Children.Add(new V2.SchedulePage { Title = "Розклад 2" });
        tabs.Children.Add(new V2.MemberPage { Title = "Клієнт 2" });
        return new Window(tabs);
    }
}
