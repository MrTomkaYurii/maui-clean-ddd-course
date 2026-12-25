using Android.App;
using Android.Runtime;

namespace Forecast.App;

// Адреси http:// дозволено лише в Debug: там сервер стоїть на комп'ютері розробника.
#if DEBUG
[Application(UsesCleartextTraffic = true)]
#else
[Application]
#endif
public class MainApplication(IntPtr handle, JniHandleOwnership ownership)
    : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
