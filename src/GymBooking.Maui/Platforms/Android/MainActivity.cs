using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;

namespace GymBooking.Maui;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // MAUI обирає колір значків за темою системи щоразу, коли змінює сторінку. Тому кажемо своє слово після нього.
        Window?.DecorView.ViewTreeObserver?.GlobalLayout += (_, _) => KeepStatusIconsLight();
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        Window?.DecorView.Post(KeepStatusIconsLight);
    }

    /// <summary>Смуга стану лежить на темно-зеленій шапці в обох темах, тож годинник і значки мають бути світлі.</summary>
    private void KeepStatusIconsLight()
    {
        if (Window is { } window && WindowCompat.GetInsetsController(window, window.DecorView) is { } bars)
        {
            bars.AppearanceLightStatusBars = false;
        }
    }
}
