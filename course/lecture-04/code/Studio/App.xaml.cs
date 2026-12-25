namespace Studio;

public partial class App : Application
{
    /// <summary>Який крок показати; null означає перший.</summary>
    public static string? StartPage { get; set; }

    public App()
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Light;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        StartPage ??= Environment.GetEnvironmentVariable("STUDIO_PAGE") ?? "Step1Page";
        var page = Type.GetType($"Studio.Steps.{StartPage}", throwOnError: true)!;
        return new Window((Page)Activator.CreateInstance(page)!);
    }
}
