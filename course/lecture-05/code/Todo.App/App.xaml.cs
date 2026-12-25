namespace Todo.App;

public partial class App : Application
{
    private readonly IServiceProvider _services;

    public App(IServiceProvider services)
    {
        InitializeComponent();
        _services = services;
        UserAppTheme = AppTheme.Light;
    }

    /// <summary>Окремий приклад замість застосунку: ім'я сторінки з лекції.</summary>
    public static string? StartPage { get; set; }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        StartPage ??= Environment.GetEnvironmentVariable("TODO_PAGE");
        if (StartPage is null) return new Window(new AppShell());

        var page = Type.GetType($"Todo.App.Pages.{StartPage}", throwOnError: true)!;
        return new Window((Page)ActivatorUtilities.CreateInstance(_services, page));
    }
}
