namespace Studio;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp() =>
        MauiApp.CreateBuilder()
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("SofiaSans-Regular.ttf", "SofiaSans");
                fonts.AddFont("SofiaSans-Bold.ttf", "SofiaSansBold");
                fonts.AddFont("SofiaSansExtraCondensed-ExtraBold.ttf", "SofiaSansScore");
            })
            .Build();
}
