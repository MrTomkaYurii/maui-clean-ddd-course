namespace Forecast.App;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
        UserAppTheme = AppTheme.Light;
    }

    // Сторінку створюємо тут, а не просимо в конструкторі: її розмітка шукає кольори,
    // які з'являються лише після InitializeComponent.
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(_services.GetRequiredService<ForecastPage>());
}
