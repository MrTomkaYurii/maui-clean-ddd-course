using Android.App;
using Android.Content.PM;
using Android.OS;

namespace Todo.App;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true, Name = "ua.chnu.todo.MainActivity",
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        // adb shell am start -n ua.chnu.todo/.MainActivity --es page CounterPage
        App.StartPage = Intent?.GetStringExtra("page");
        base.OnCreate(savedInstanceState);
    }
}
