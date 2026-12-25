using Android.App;
using Android.Content.PM;

namespace Forecast.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true,
    Name = "ua.chnu.forecast.MainActivity",
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity;
