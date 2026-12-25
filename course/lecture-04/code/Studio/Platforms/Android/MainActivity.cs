using Android.App;
using Android.Content.PM;
using Android.OS;

namespace Studio;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true, Name = "ua.chnu.studio.MainActivity",
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        // adb shell am start -n ua.chnu.studio/.MainActivity --es page Step1Page
        App.StartPage = Intent?.GetStringExtra("page");
        base.OnCreate(savedInstanceState);
    }
}
