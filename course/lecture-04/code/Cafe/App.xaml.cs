namespace Cafe;

public partial class App : Application
{
    /// <summary>Ім'я сторінки, яку треба показати одразу; null показує зміст.</summary>
    public static string? StartPage { get; set; }

    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        StartPage ??= Environment.GetEnvironmentVariable("CAFE_PAGE");
        return new Window(StartPage is null ? new NavigationPage(new ContentsPage()) : Create(StartPage));
    }

    public static Page Create(string name) =>
        (Page)Activator.CreateInstance(Type.GetType($"Cafe.Pages.{name}", throwOnError: true)!)!;
}
